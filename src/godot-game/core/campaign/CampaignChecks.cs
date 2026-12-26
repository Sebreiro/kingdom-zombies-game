using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign;

/// <summary>
/// Refuses a restored run whose campaign cannot have come from play. The limits are fixed and do not follow the
/// tables, so changed values of a table never refuse a snapshot. Only the six portals must be those of the tables,
/// because every wave needs the place of its source. Two states are accepted on purpose: a zombie row without a
/// record, which never moves, and a record whose wave is already gone. A warrior or a squad member may also be dead,
/// because the rules remove it in the next moment.
/// </summary>
internal static class CampaignChecks
{
    internal const int PortalCount = 6;
    internal const decimal MaximumPortalHealth = 1_000_000;
    internal const long MaximumWaveMilliseconds = 600_000;
    internal const int MaximumSpans = 64;

    /// <summary>
    /// The number of hexadecimal digits of the secret, all with capital letters. It is the one form that
    /// <see cref="RunCampaign.Initial"/> gives. A shorter secret could be found by trying.
    /// </summary>
    internal const int SecretLength = 64;

    /// <summary>
    /// The highest number of a wave or an order. A run gives out no higher one, so each of its saves loads again. No
    /// honest run comes near it.
    /// </summary>
    internal const long MaximumIssued = 1_000_000_000;

    /// <summary>
    /// The highest number of a zombie: the last one with six digits. With a seventh digit the ordinal order of the IDs
    /// would no longer be the order of the numbers. A run that has given it out gets no more zombies.
    /// </summary>
    internal const long MaximumZombies = 999_999;

    internal static void Validate(RunPublication root)
    {
        ValidateCounters(root: root);
        if (root.Campaign.IsEmpty)
        {
            return;
        }

        ValidatePortals(root: root);
        ValidateWaves(root: root);
        ValidateZombies(root: root);
        ValidateWarriors(root: root);
        ValidateOrders(root: root);
        ValidateExplored(spans: root.Campaign.Explored);
        ValidateOutcome(root: root);
    }

    /// <summary>
    /// Checks an ID with a number from 1 to the maximum. The number is written again and compared, so every number has
    /// one form only.
    /// </summary>
    internal static bool Numbered(string id, string prefix, long maximum, string suffix = "", string format = "D")
    {
        int length = id.Length - prefix.Length - suffix.Length;
        return length > 0 && long.TryParse(s: id.AsSpan(start: prefix.Length, length: length),
                style: NumberStyles.None, provider: CultureInfo.InvariantCulture, result: out long number)
                && number >= 1 && number <= maximum && StringComparer.Ordinal.Equals(x: id, y: prefix
                        + number.ToString(format: format, provider: CultureInfo.InvariantCulture) + suffix);
    }

    /// <summary>Is true for each ID that the campaign can give to a zombie at some time.</summary>
    internal static bool ZombieId(string id)
    {
        return Numbered(id: id, prefix: "zombie-", maximum: MaximumZombies, format: "D6");
    }

    /// <summary>
    /// Refuses another random contract, a counter below its first value or above the limit, a day marker after the
    /// present day, a mark after the present time and a secret in another form. An empty campaign has no entry, no
    /// secret and only zeros.
    /// </summary>
    private static void ValidateCounters(RunPublication root)
    {
        RunCampaign campaign = root.Campaign;
        int day = root.Camp.Clock.Day;
        long[] issued = [campaign.NextTrigger, campaign.LastOrder];
        Require(valid: StringComparer.Ordinal.Equals(x: campaign.RuntimeContract, y: ReplayRandom.PinnedRuntimeContract)
                && campaign.NextTrigger >= (campaign.IsEmpty ? 0 : 1)
                && issued.All(predicate: number => number is >= 0 and <= MaximumIssued)
                && campaign.LastZombie is >= 0 and <= MaximumZombies
                && campaign.LastNightDay >= 0 && campaign.LastNightDay <= day
                && campaign.LastDawnDay >= 0 && campaign.LastDawnDay <= day
                && Past(time: campaign.LastMark, now: root.ElapsedMilliseconds), problem: "COUNTERS");
        Require(valid: !campaign.IsEmpty || (campaign.NextTrigger == 0 && campaign.LastZombie == 0
                && campaign.LastOrder == 0 && campaign.LastNightDay == 0 && campaign.LastDawnDay == 0
                && campaign.LastMark == 0 && campaign.Waves.IsEmpty
                && campaign.Zombies.IsEmpty && campaign.Warriors.IsEmpty && campaign.Orders.IsEmpty
                && campaign.Explored.IsEmpty && campaign.Outcome == CampaignOutcome.Open), problem: "COUNTERS");
        Require(valid: campaign.Secret is { } secret && (campaign.IsEmpty ? secret.Length == 0
                : secret.Length == SecretLength && secret.All(predicate: char.IsAsciiHexDigitUpper)),
                problem: "SECRET");
    }

    /// <summary>
    /// Accepts the six portals of the territory in ordinal order, when the tables know them too. A destroyed portal
    /// needs a territory row that is not active. The reverse is no rule: a territory row can be inactive while the
    /// campaign portal lives. Each defense uses up one trigger number, so a portal has fewer defenses than the next
    /// number.
    /// </summary>
    private static void ValidatePortals(RunPublication root)
    {
        RunCampaign campaign = root.Campaign;
        CampTerritoryState territory = root.Camp.Territory;
        Require(valid: campaign.Portals.Length == PortalCount && campaign.Portals.Select(selector: portal => portal.Id)
                .SequenceEqual(second: territory.Portals.Select(selector: portal => portal.Id)
                        .Order(comparer: StringComparer.Ordinal), comparer: StringComparer.Ordinal)
                && campaign.Portals.All(predicate: portal => root.Definitions.Campaign.Portals.Profiles.ContainsKey(
                        key: portal.Id)), problem: "PORTALS");
        foreach (CampaignPortal portal in campaign.Portals)
        {
            bool destroyed = portal.DestroyedAt is not null;
            Require(valid: portal.Health is >= 0 and <= MaximumPortalHealth && (portal.Health == 0) == destroyed
                    && !(destroyed && territory.Portals.Any(predicate: row => row.Active
                            && StringComparer.Ordinal.Equals(x: row.Id, y: portal.Id)))
                    && Past(time: portal.DestroyedAt, now: root.ElapsedMilliseconds)
                    && Past(time: portal.LastDefenseAt, now: root.ElapsedMilliseconds)
                    && portal.Defenses >= 0 && portal.Defenses < campaign.NextTrigger,
                    problem: "PORTALS");
        }
    }

    /// <summary>
    /// Accepts waves in ordinal order with their own trigger numbers. A source releases one wave at a time, so it has
    /// at most one that has started. All waves together hold back no more zombies than the limit.
    /// </summary>
    private static void ValidateWaves(RunPublication root)
    {
        RunCampaign campaign = root.Campaign;
        CampaignWave[] started = [.. campaign.Waves.Where(predicate: wave => wave.StartedAt is not null)];
        Require(valid: campaign.Waves.Length <= WaveLimits.MaximumWaves
                && Ascending(ids: campaign.Waves.Select(selector: wave => wave.Id))
                && campaign.Waves.DistinctBy(keySelector: wave => wave.Trigger).Count() == campaign.Waves.Length
                && started.DistinctBy(keySelector: wave => wave.SourceId, comparer: StringComparer.Ordinal).Count()
                        == started.Length,
                problem: "WAVES");
        foreach (CampaignWave wave in campaign.Waves)
        {
            Require(valid: ValidSource(campaign: campaign, wave: wave) && wave.Trigger >= 1
                    && wave.Trigger < campaign.NextTrigger && ValidTimes(wave: wave, now: root.ElapsedMilliseconds)
                    && ValidInputs(inputs: wave.Inputs) && wave.Released >= 0 && wave.Released <= wave.Inputs.Count
                    && (wave.Released == 0 || wave.StartedAt is not null), problem: "WAVES");
        }

        Require(valid: WaveLimits.Waiting(waves: campaign.Waves) <= WaveLimits.MaximumWaiting, problem: "WAVES");
    }

    /// <summary>
    /// Checks that the source lives and that the ID is the one for this kind and source. A source has counted each of
    /// its defenses: with a higher number the next defense could get the same ID.
    /// </summary>
    private static bool ValidSource(RunCampaign campaign, CampaignWave wave)
    {
        string source = wave.SourceId;
        return campaign.Portals.FirstOrDefault(predicate: portal => portal.DestroyedAt is null
                && StringComparer.Ordinal.Equals(x: portal.Id, y: source)) is { } living && wave.Kind switch
                {
                    WaveKind.Regular => Numbered(id: wave.Id, prefix: "wave.regular.", suffix: "." + source,
                            maximum: int.MaxValue),
                    WaveKind.Defense => Numbered(id: wave.Id, prefix: PortalDefenders.WavePrefix + source + ".",
                            maximum: living.Defenses),
                    WaveKind.Retaliation => campaign.Portals.Any(predicate: portal =>
                            !StringComparer.Ordinal.Equals(x: portal.Id, y: source) && StringComparer.Ordinal.Equals(
                                    x: wave.Id, y: "wave.retaliation." + portal.Id + "." + source)),
                    _ => false,
                };
    }

    /// <summary>A wave is triggered, then ready, then started. Only the ready time may lie after now.</summary>
    private static bool ValidTimes(CampaignWave wave, long now)
    {
        return Past(time: wave.TriggeredAt, now: now) && wave.ReadyAt >= wave.TriggeredAt
                && wave.ReadyAt - MaximumWaveMilliseconds <= now && Past(time: wave.StartedAt, now: now)
                && !(wave.StartedAt < wave.ReadyAt);
    }

    /// <summary>The weights are integers in archetype order that add up to 100.</summary>
    private static bool ValidInputs(WaveInputs inputs)
    {
        return inputs.Stage is >= 0 and <= ProgressionReader.MaximumStages
                && inputs.Count is >= 1 and <= ProgressionReader.MaximumWaveCount
                && inputs.WindowMs is >= 1 and <= MaximumWaveMilliseconds && RunCamp.ValidId(id: inputs.Quality)
                && inputs.Weights.Length == ProgressionReader.ArchetypeIds.Length
                && inputs.Weights.All(predicate: weight => weight is >= 0 and <= 100) && inputs.Weights.Sum() == 100;
    }

    /// <summary>
    /// Accepts records in ordinal order, each with its body. In the world only the contact of a body has the ID of a
    /// zombie. A zombie that comes later would get the same ID, and every step from then on would fail.
    /// </summary>
    private static void ValidateZombies(RunPublication root)
    {
        RunCampaign campaign = root.Campaign;
        Require(valid: Ascending(ids: campaign.Zombies.Select(selector: record => record.Id)), problem: "ZOMBIES");
        HashSet<string> bodies = Ids(rows: root.Population.Survivors.Where(predicate: row => row.Hostile
                && ProgressionReader.ArchetypeIds.Contains(value: row.Role, comparer: StringComparer.Ordinal)));
        HashSet<string> people = Ids(rows: root.Population.Survivors);
        Require(valid: root.World.Hostiles.All(predicate: row => !ZombieId(id: row.Id) || people.Contains(item: row.Id))
                && !root.World.Defenses.Select(selector: row => row.Id)
                        .Concat(second: root.World.Blockers.Select(selector: row => row.Id))
                        .Concat(second: root.World.Anchors.Select(selector: row => row.Id))
                        .Concat(second: root.World.SurvivorBarriers.Select(selector: row => row.Id))
                        .Any(predicate: ZombieId),
                problem: "ZOMBIES");
        foreach (ZombieRecord record in campaign.Zombies)
        {
            Require(valid: Numbered(id: record.Id, prefix: "zombie-", maximum: campaign.LastZombie, format: "D6")
                    && bodies.Contains(item: record.Id) && RunCamp.ValidId(id: record.WaveId)
                    && Known(campaign: campaign, portalId: record.SourceId) && Enum.IsDefined(value: record.Mode)
                    && (record.DestinationId is null || Known(campaign: campaign, portalId: record.DestinationId))
                    && (record.TargetId is null || RunCamp.ValidId(id: record.TargetId))
                    && record.Direction is >= -1 and <= 1
                    && record.StopX is null or >= -RunWorld.TravelLimitSubunits and <= RunWorld.TravelLimitSubunits,
                    problem: "ZOMBIES");
        }
    }

    private static void ValidateWarriors(RunPublication root)
    {
        HashSet<string> people = Ids(rows: root.Population.Survivors.Where(predicate: row => !row.Hostile));
        ImmutableArray<WarriorSide> warriors = root.Campaign.Warriors;
        Require(valid: Ascending(ids: warriors.Select(selector: row => row.SurvivorId))
                && warriors.All(predicate: row => people.Contains(item: row.SurvivorId)
                        && row.Side is SiteSide.Left or SiteSide.Right), problem: "WARRIORS");
    }

    /// <summary>
    /// Accepts at most one order for each side, with the left one first and the members of each in ordinal order.
    /// </summary>
    private static void ValidateOrders(RunPublication root)
    {
        RunCampaign campaign = root.Campaign;
        HashSet<string> people = Ids(rows: root.Population.Survivors.Where(predicate: row => !row.Hostile));
        Require(valid: Ascending(ids: campaign.Orders.Select(selector: order => order.Id))
                && campaign.Orders.DistinctBy(keySelector: order => order.Side).Count() == campaign.Orders.Length,
                problem: "ORDERS");
        var members = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (AssaultOrder order in campaign.Orders)
        {
            string side = order.Side is SiteSide.Left ? "left" : "right";
            Require(valid: order.Side is SiteSide.Left or SiteSide.Right
                    && Numbered(id: order.Id, prefix: "assault." + side + ".", maximum: campaign.LastOrder)
                    && root.Camp.Territory.Portals.Any(predicate: portal => portal.Side == order.Side
                            && StringComparer.Ordinal.Equals(x: portal.Id, y: order.PortalId))
                    && Enum.IsDefined(value: order.Phase) && !order.Members.IsEmpty && Ascending(ids: order.Members)
                    && order.Members.All(predicate: id => people.Contains(item: id) && members.Add(item: id))
                    && RunCamp.ValidId(id: order.Payer)
                    && Past(time: order.StartedAt, now: root.ElapsedMilliseconds), problem: "ORDERS");
        }
    }

    /// <summary>
    /// Accepts spans on the map from left to right with a gap between them. Spans that touch are always one.
    /// </summary>
    private static void ValidateExplored(ImmutableArray<ExploredSpan> spans)
    {
        Require(valid: spans.Length <= MaximumSpans, problem: "EXPLORED");
        long before = -RunWorld.TravelLimitSubunits - 2;
        foreach (ExploredSpan span in spans)
        {
            Require(valid: span.From > before + 1 && span.To >= span.From
                    && span.To <= RunWorld.TravelLimitSubunits, problem: "EXPLORED");
            before = span.To;
        }
    }

    /// <summary>
    /// A victory needs six destroyed portals, and only a victory can be dismissed. A defeat has at least one cause, and
    /// a cause has a defeat.
    /// </summary>
    private static void ValidateOutcome(RunPublication root)
    {
        CampaignOutcome outcome = root.Campaign.Outcome;
        bool won = outcome.VictoryAt is not null;
        Require(valid: ValidEnd(root: root, at: outcome.VictoryAt, day: outcome.VictoryDay)
                && ValidEnd(root: root, at: outcome.DefeatAt, day: outcome.DefeatDay)
                && (won || !outcome.Dismissed)
                && !(won && root.Campaign.Portals.Any(predicate: portal => portal.DestroyedAt is null))
                && (outcome.DefeatAt is not null) == (outcome.MainDestroyed || outcome.NoSurvivors),
                problem: "OUTCOME");
    }

    private static bool ValidEnd(RunPublication root, long? at, int? day)
    {
        return (at is null) == (day is null) && Past(time: at, now: root.ElapsedMilliseconds)
                && (day is null || (day >= 1 && day <= root.Camp.Clock.Day));
    }

    private static bool Known(RunCampaign campaign, string portalId)
    {
        return campaign.Portals.Any(predicate: portal => StringComparer.Ordinal.Equals(x: portal.Id, y: portalId));
    }

    private static HashSet<string> Ids(IEnumerable<RunSurvivor> rows)
    {
        return rows.Select(selector: row => row.Id).ToHashSet(comparer: StringComparer.Ordinal);
    }

    private static bool Past(long? time, long now)
    {
        return time is null || (time >= 0 && time <= now);
    }

    /// <summary>Accepts only ordinal order without a duplicate.</summary>
    private static bool Ascending(IEnumerable<string> ids)
    {
        string? previous = null;
        foreach (string id in ids)
        {
            if (previous is not null && StringComparer.Ordinal.Compare(x: previous, y: id) >= 0)
            {
                return false;
            }

            previous = id;
        }

        return true;
    }

    private static void Require(bool valid, string problem)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_CAMPAIGN_" + problem);
        }
    }
}

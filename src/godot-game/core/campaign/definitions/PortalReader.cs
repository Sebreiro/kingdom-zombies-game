using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;
using static KingdomZombies.Core.Campaign.Definitions.CampaignRules;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Reads the DT-15 portals and assaults. A profile row belongs to the portals of its rank on both sides of the DT-09
/// map, and every assault number that DT-07 repeats must be the same there.
/// </summary>
internal static class PortalReader
{
    internal static (PortalSettings portals, AssaultSettings assault) ReadPortals(JsonElement root, JsonElement army,
            SiteMap sites, ProgressionSettings progression, ProjectileDefinition arrow)
    {
        Words(parent: root, rules: [("worldRef", "content/world/portal-assemblies.json"),
            ("mapRef", "content/config/map-sites.json"), ("progressionRef", StagesPath)]);
        ImmutableDictionary<string, PortalProfile> profiles = ReadProfiles(root: root, sites: sites,
                stageCount: progression.Stages.Length);
        _ = Section(parent: root, field: "regular", read: regular => CheckRegular(regular: regular,
                release: progression.RegularRelease));
        _ = Section(parent: root, field: "blocking", read: CheckBlocking);
        decimal retaliation = Section(parent: root, field: "retaliation", read: ReadRetaliation);
        PortalSettings portals = Section(parent: root, field: "defense", read: defense => ReadDefense(
                defense: defense, profiles: profiles, retaliationRelease: retaliation,
                revealRange: sites.RevealSubunits, progression: progression));
        AssaultSettings assault = Section(parent: root, field: "rally", read: rally => ReadRally(rally: rally,
                army: army, sites: sites));
        _ = Section(parent: root, field: "rally", read: rally => CheckShot(rally: rally,
                range: assault.ArcherFiring, arrow: arrow));
        return (portals, assault);
    }

    private const string ArmyPath = "content/config/jobs.json army.";
    private const string Shortage = "fill-with-other-warriors-who-can-fight";
    private const string StagesPath = "content/config/zombie-progression.json";
    private const string Stages = "zombie-progression.json: stages";
    private static readonly ImmutableArray<string> _positions = ["nearest", "middle", "farthest"];

    private static readonly ImmutableArray<(string field, string army)> _shared =
    [
        ("price", "assaultPrice"), ("squadSize", "squadSize"), ("preferredMelee", "preferredMelee"),
        ("preferredArchers", "preferredArchers"), ("locationInsideWallUnits", "rallyInsideWallUnits"),
        ("threatEngagementUnits", "threatEngagementUnits"), ("archerFiringUnits", "archerFiringUnits"),
        ("rebalanceSeconds", "rebalanceIntervalSeconds"), ("simultaneousPerSide", "simultaneousPerSide"),
        ("recallPrice", "recallPrice"),
    ];

    private static ImmutableDictionary<string, PortalProfile> ReadProfiles(JsonElement root, SiteMap sites,
            int stageCount)
    {
        ImmutableArray<JsonElement> rows = Rows(parent: root, field: "profiles");
        if (rows.Length != _positions.Length)
        {
            throw Refuse(field: "profiles", value: rows.Length.ToString(provider: CultureInfo.InvariantCulture)
                    + " rows", reason: "must be the rows nearest, middle and farthest",
                    place: root.GetProperty(propertyName: "profiles"), cause: FaultCause.Entries);
        }

        foreach (MapSide side in new[] { MapSide.Left, MapSide.Right })
        {
            int count = sites.Portals.Count(predicate: portal => portal.Side == side);
            if (count != rows.Length)
            {
                throw Refuse(field: "profiles", value: rows.Length.ToString(provider: CultureInfo.InvariantCulture)
                        + " rows", reason: FormattableString.Invariant(formattable:
                                $"must fit content/config/map-sites.json, which has {count} portals on side {side}"),
                        place: root.GetProperty(propertyName: "profiles"),
                        cause: FaultCause.Relation(other: "map-sites.json: portals"));
            }
        }

        ImmutableArray<(decimal health, int defenders, int minimumStage)> ranks = [.. rows.Select(
                selector: (row, index) => Within(prefix: "profiles." + index.ToString(
                        provider: CultureInfo.InvariantCulture), read: () => ReadRank(row: row,
                                position: _positions[index], stageCount: stageCount)))];
        return sites.Portals.ToImmutableDictionary(keySelector: portal => portal.Id, elementSelector: portal =>
        {
            (decimal health, int defenders, int minimumStage) = ranks[portal.Ordinal - 1];
            return new PortalProfile(id: portal.Id, side: portal.Side, ordinal: portal.Ordinal, x: portal.XSubunits,
                    health: health, defenders: defenders, minimumStage: minimumStage,
                    spawnX: portal.SpawnXSubunits, hitBox: portal.HitBox);
        }, keyComparer: StringComparer.Ordinal);
    }

    private static (decimal health, int defenders, int minimumStage) ReadRank(JsonElement row, string position,
            int stageCount)
    {
        Words(parent: row, rules: [("position", position)]);
        Retired(parent: row, field: "activeDefenderCap", reason: "living defenders have no limit");
        int stage = Whole(parent: row, field: "minimumStage", minimum: 0, maximum: ProgressionReader.MaximumStages);
        if (stage >= stageCount)
        {
            throw Refuse(parent: row, field: "minimumStage", reason: FormattableString.Invariant(formattable:
                    $"must be a stage of {StagesPath}, which ends at {stageCount - 1}"),
                    cause: FaultCause.Relation(other: Stages));
        }

        return (Exact(parent: row, field: "health", minimum: 0.001m, maximum: 1000000),
                ProgressionReader.ReadCount(parent: row, field: "defenders"), stage);
    }

    private static bool CheckRegular(JsonElement regular, decimal release)
    {
        ProgressionReader.CheckSource(parent: regular, field: "source");
        Words(parent: regular, rules: [("start", "eligible-nightfall")]);
        Same(parent: regular, field: "releaseSeconds", other: release / 1000,
                authority: "content/config/zombie-progression.json regular.releaseSeconds");
        return true;
    }

    private static bool CheckBlocking(JsonElement blocking)
    {
        Words(parent: blocking, rules: [("survivors", "blocked-at-all-jump-heights"), ("zombies", "pass"),
            ("destroyed", "permanent-open-route-no-revival")]);
        return true;
    }

    private static decimal ReadRetaliation(JsonElement retaliation)
    {
        Retired(parent: retaliation, field: "warningTo", reason: "a retaliation wave starts without a warning");
        Retired(parent: retaliation, field: "warningSeconds", reason: "a retaliation wave starts without a warning");
        ProgressionReader.CheckSource(parent: retaliation, field: "sources");
        Words(parent: retaliation, rules: [("trigger", "each-distinct-portal-destruction"),
            ("destroyedSource", "cancel-unspawned"), ("overlap", "queue-per-source-distinct-event-identities")]);
        Flags(parent: retaliation, expected: true, fields: ["daytime", "openingGrace"]);
        Flags(parent: retaliation, expected: false, fields: ["replacesRegular", "mergeEvents", "duplicateEvents"]);
        return Time(parent: retaliation, field: "releaseSeconds");
    }

    private static PortalSettings ReadDefense(JsonElement defense,
            ImmutableDictionary<string, PortalProfile> profiles, decimal retaliationRelease, long revealRange,
            ProgressionSettings progression)
    {
        Retired(parent: defense, field: "warningSeconds", reason: "the delay is silent, use delaySeconds");
        Words(parent: defense, rules: [("stage", "max-current-day-stage-and-portal-minimum"),
            ("trigger", "actual-damage-day-or-night-including-grace"),
            ("continuedDamage", "may-trigger-again-after-cooldown")]);
        Flags(parent: defense, expected: false, fields: ["proximityTriggers"]);
        var portals = new PortalSettings(profiles: profiles,
                defenseDelay: Time(parent: defense, field: "delaySeconds", minimum: 0),
                defenseRelease: Time(parent: defense, field: "releaseSeconds"),
                defenseCooldown: Time(parent: defense, field: "cooldownSeconds"),
                retaliationRelease: retaliationRelease,
                threatenedPortalRange: Distance(parent: defense, field: "threatenedPortalDistanceUnits"),
                threatenedDefenderRange: Distance(parent: defense, field: "threatenedDefenderDistanceUnits"),
                revealRange: revealRange);
        CheckCrowd(defense: defense, portals: portals, progression: progression);
        return portals;
    }

    /// <summary>
    /// Refuses defenses that follow each other so fast that they pile up, or that can fill the waves of a saved run. A
    /// wave without room never comes, so such a table would lose zombies without a word.
    /// </summary>
    private static void CheckCrowd(JsonElement defense, PortalSettings portals, ProgressionSettings progression)
    {
        if (portals.DefenseCooldown < portals.DefenseRelease)
        {
            throw Refuse(parent: defense, field: "cooldownSeconds", reason: FormattableString.Invariant(formattable:
                    $"must be at least releaseSeconds, which is {portals.DefenseRelease / 1000}, ")
                    + "because a portal lets out one wave at a time",
                    cause: FaultCause.Relation(other: defense.GetProperty(propertyName: "releaseSeconds")));
        }

        (long waves, long zombies) = WaveLimits.Highest(portals: portals, progression: progression);
        if (waves > WaveLimits.MaximumWaves || zombies > WaveLimits.MaximumWaiting)
        {
            throw Refuse(parent: defense, field: "cooldownSeconds", reason: FormattableString.Invariant(formattable:
                    $"lets {zombies} zombies in {waves} waves wait at one time, with the defenders and the times of ")
                    + "this table and the wave sizes of " + StagesPath + FormattableString.Invariant(formattable:
                            $", and a save holds {WaveLimits.MaximumWaiting} in {WaveLimits.MaximumWaves} waves"),
                    cause: FaultCause.Relation(other: Stages));
        }
    }

    private static bool CheckShot(JsonElement rally, long range, ProjectileDefinition arrow)
    {
        return ArrowLaunch.Carries(arrow: arrow, distance: range) ? true : throw Refuse(parent: rally,
                field: "archerFiringUnits", reason: ZombieReader.TooFar,
                cause: FaultCause.Relation(other: "combat.json: projectiles.arrow"));
    }

    private static AssaultSettings ReadRally(JsonElement rally, JsonElement army, SiteMap sites)
    {
        CheckRally(rally: rally);
        CheckShortage(rally: rally, army: army);
        int squad = Whole(parent: rally, field: "squadSize", minimum: 1, maximum: 100);
        int melee = Whole(parent: rally, field: "preferredMelee", minimum: 0, maximum: 100);
        int archers = Whole(parent: rally, field: "preferredArchers", minimum: 0, maximum: 100);
        if (melee + archers != squad)
        {
            throw Refuse(parent: rally, field: "squadSize", reason: FormattableString.Invariant(
                    formattable: $"must be preferredMelee plus preferredArchers, which is {melee + archers}"),
                    cause: FaultCause.Relation(other: rally.GetProperty(propertyName: "preferredMelee")));
        }

        var settings = new AssaultSettings(price: Whole(parent: rally, field: "price", minimum: 1,
                maximum: MaximumCount), squadSize: squad, preferredMelee: melee, preferredArchers: archers,
                insideWall: Distance(parent: rally, field: "locationInsideWallUnits"),
                interactionRange: Distance(parent: rally, field: "interactionDistanceUnits", minimum: 1),
                threatEngagement: Distance(parent: rally, field: "threatEngagementUnits"),
                archerFiring: Distance(parent: rally, field: "archerFiringUnits"),
                rebalanceInterval: Time(parent: rally, field: "rebalanceSeconds"));
        foreach ((string field, string copy) in _shared)
        {
            Same(parent: rally, field: field, other: army.ValueKind is JsonValueKind.Object
                    && army.TryGetProperty(propertyName: copy, value: out JsonElement value)
                    && value.ValueKind is JsonValueKind.Number && value.TryGetDecimal(value: out decimal number)
                    ? number : null, authority: ArmyPath + copy);
        }

        long nearest = sites.Walls.Min(selector: wall => Math.Abs(value: wall.XSubunits));
        return settings.InsideWall <= nearest ? settings : throw Refuse(parent: rally,
                field: "locationInsideWallUnits", reason: FormattableString.Invariant(formattable:
                        $"must be at most {nearest / (decimal)RunWorld.SubunitsPerUnit}, where the innermost wall ")
                        + "of content/config/map-sites.json stands, so that a rally stays on its side",
                cause: FaultCause.Relation(other: "map-sites.json: walls"));
    }

    /// <summary>
    /// Accepts only the squad rule that holds now, with the same word in both tables of the squad. An old word gives
    /// the one to use as the cause, because the text for a retired field tells a host to remove the field.
    /// </summary>
    private static void CheckShortage(JsonElement rally, JsonElement army)
    {
        var word = FaultCause.Fixed(expected: Shortage);
        if (Word(parent: rally, field: "shortage", cause: word) is "fill-with-other-ready-warriors"
                or "other-ready-warriors")
        {
            throw Refuse(parent: rally, field: "shortage", reason: "the rule is retired: injured and unarmed warriors "
                    + "fill the squad too, use \"" + Shortage + "\"", cause: word);
        }

        Words(parent: rally, rules: [("shortage", Shortage)]);
        JsonElement? copy = Find(parent: army, field: "shortageMix");
        if (copy is not { } value || Text(value: value) is not Shortage)
        {
            throw Refuse(parent: rally, field: "shortage", reason: "must equal " + ArmyPath + "shortageMix, which is "
                    + (copy is { } other ? other.GetRawText() : "missing"),
                    cause: FaultCause.Same(authority: ArmyPath + "shortageMix"));
        }
    }

    private static void CheckRally(JsonElement rally)
    {
        Words(parent: rally, rules: [("currencyItemRef", "IT-01"), ("payer", "acting-player-carried-inventory"),
            ("noWall", "beside-main-refuge"),
            ("rebalance", "not-in-immediate-combat-or-assault"), ("side", "fewer-stationed-then-shorter-travel"),
            ("station", "outermost-intact-wall-fall-back-on-breach"), ("noWallDefense", "main-refuge"),
            ("target", "next-surviving-portal-on-selected-side"), ("nightfall", "continue-combat-mission"),
            ("combat", "nearby-enemies-before-portal"),
            ("targetDestroyed", "return-original-side-never-advance-next-portal"),
            ("recall", "at-side-rally-no-teleport-no-refund"),
            ("returning", "resume-role-resupply-safely-rejoin-allocation")]);
        FixedList(parent: rally, field: "unavailable", expected: ["insufficient-ready-warriors",
            "existing-assault-on-side", "squad-returning", "no-surviving-portal", "insufficient-carried-money",
            "out-of-reach"]);
        _ = Whole(parent: rally, field: "simultaneousPerSide", minimum: 1, maximum: 1);
        _ = Whole(parent: rally, field: "recallPrice", minimum: 0, maximum: 0);
        _ = Whole(parent: rally, field: "failedCharge", minimum: 0, maximum: 0);
        Flags(parent: rally, expected: true, fields: ["directPlayerAttack"]);
    }
}

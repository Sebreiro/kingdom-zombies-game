using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Reads the DT-15 portals and assaults. A profile row belongs to the portals of its rank on both sides of the DT-09
/// map, and every assault number that DT-07 repeats must be the same there.
/// </summary>
internal static class PortalReader
{
    internal static (PortalSettings portals, AssaultSettings assault) ReadPortals(JsonElement root, JsonElement army,
            SiteMap sites, ProgressionSettings progression)
    {
        ImmutableDictionary<string, PortalProfile> profiles = ReadProfiles(root: root, sites: sites,
                stageCount: progression.Stages.Length);
        _ = Section(parent: root, field: "regular", read: regular => CheckRegular(regular: regular,
                release: progression.RegularRelease));
        _ = Section(parent: root, field: "blocking", read: CheckBlocking);
        decimal retaliation = Section(parent: root, field: "retaliation", read: ReadRetaliation);
        PortalSettings portals = Section(parent: root, field: "defense", read: defense => ReadDefense(
                defense: defense, profiles: profiles, retaliationRelease: retaliation,
                revealRange: sites.RevealSubunits));
        return (portals, Section(parent: root, field: "rally", read: rally => ReadRally(rally: rally, army: army)));
    }

    private const string ArmyPath = "content/config/jobs.json army.";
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
                    + " rows", reason: "must be the rows nearest, middle and farthest");
        }

        foreach (MapSide side in new[] { MapSide.Left, MapSide.Right })
        {
            int count = sites.Portals.Count(predicate: portal => portal.Side == side);
            if (count != rows.Length)
            {
                throw Refuse(field: "profiles", value: rows.Length.ToString(provider: CultureInfo.InvariantCulture)
                        + " rows", reason: FormattableString.Invariant(formattable:
                                $"must fit content/config/map-sites.json, which has {count} portals on side {side}"));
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
                    $"must be a stage of content/config/zombie-progression.json, which ends at {stageCount - 1}"));
        }

        return (Exact(parent: row, field: "health", minimum: 0.001m, maximum: 1000000),
                Whole(parent: row, field: "defenders", minimum: 1, maximum: MaximumCount), stage);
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
            ImmutableDictionary<string, PortalProfile> profiles, decimal retaliationRelease, long revealRange)
    {
        Retired(parent: defense, field: "warningSeconds", reason: "the delay is silent, use delaySeconds");
        Words(parent: defense, rules: [("stage", "max-current-day-stage-and-portal-minimum"),
            ("trigger", "actual-damage-day-or-night-including-grace"),
            ("continuedDamage", "may-trigger-again-after-cooldown")]);
        Flags(parent: defense, expected: false, fields: ["proximityTriggers"]);
        return new PortalSettings(profiles: profiles,
                defenseDelay: Time(parent: defense, field: "delaySeconds", minimum: 0),
                defenseRelease: Time(parent: defense, field: "releaseSeconds"),
                defenseCooldown: Time(parent: defense, field: "cooldownSeconds", minimum: 0),
                retaliationRelease: retaliationRelease,
                threatenedPortalRange: Distance(parent: defense, field: "threatenedPortalDistanceUnits"),
                threatenedDefenderRange: Distance(parent: defense, field: "threatenedDefenderDistanceUnits"),
                revealRange: revealRange);
    }

    private static AssaultSettings ReadRally(JsonElement rally, JsonElement army)
    {
        CheckRally(rally: rally);
        int squad = Whole(parent: rally, field: "squadSize", minimum: 1, maximum: 100);
        int melee = Whole(parent: rally, field: "preferredMelee", minimum: 0, maximum: 100);
        int archers = Whole(parent: rally, field: "preferredArchers", minimum: 0, maximum: 100);
        if (melee + archers != squad)
        {
            throw Refuse(parent: rally, field: "squadSize", reason: FormattableString.Invariant(
                    formattable: $"must be preferredMelee plus preferredArchers, which is {melee + archers}"));
        }

        var settings = new AssaultSettings(price: Whole(parent: rally, field: "price", minimum: 1,
                maximum: MaximumCount), squadSize: squad, preferredMelee: melee, preferredArchers: archers,
                insideWall: Distance(parent: rally, field: "locationInsideWallUnits"),
                interactionRange: Distance(parent: rally, field: "interactionDistanceUnits"),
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

        return settings;
    }

    private static void CheckRally(JsonElement rally)
    {
        Words(parent: rally, rules: [("currencyItemRef", "IT-01"), ("payer", "acting-player-carried-inventory"),
            ("shortage", "fill-with-other-ready-warriors"), ("noWall", "beside-main-refuge"),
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

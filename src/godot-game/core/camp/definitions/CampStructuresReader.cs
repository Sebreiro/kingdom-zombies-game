using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Content.FieldRules;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads DT-10 structure tiers, clearing prices, construction and repair rules, and DT-11 guard profiles, tower
/// sockets and main-building attachments. Fees, valuations, prerequisites, places, worker limits and
/// sockets are checked against their authorities at load.
/// </summary>
internal static class CampStructuresReader
{
    internal static StructureSettings ReadStructures(JsonElement root, OpeningSettings opening, JobSettings jobs,
            SiteMap sites)
    {
        JsonElement repair = Field(parent: root, field: "repair");
        decimal fraction = Fraction(parent: repair, field: "fraction");
        int minimumFee = Integer(parent: repair, field: "minimumFee", minimum: 1, maximum: 100000);
        int startingValuation = Integer(parent: repair, field: "startingMainValuation", minimum: 1, maximum: 100000);
        CheckRepair(repair: repair);
        decimal unfinished = ReadConstruction(value: Field(parent: root, field: "construction"), jobs: jobs);
        CheckSettings(value: Field(parent: root, field: "settings"));
        JsonElement rows = JsonFields.Array(parent: root, field: "tiers");
        Dictionary<string, JsonElement> indexed = IndexById(rows: rows, field: "structureId");
        Require(condition: indexed.Count == 9, field: "tiers", place: rows, cause: FaultCause.Entries);
        var typed = new Dictionary<string, StructureTier>(comparer: StringComparer.Ordinal);
        var rules = new TierRules(fraction: fraction, minimumFee: minimumFee, startingValuation: startingValuation,
                places: jobs.Recruitment.PlacesByMainTier, rows: indexed);
        foreach (StructureKind kind in (ReadOnlySpan<StructureKind>)
                [StructureKind.Main, StructureKind.Wall, StructureKind.Tower])
        {
            StructureTier? previous = null;
            for (int tier = 1; tier <= 3; tier++)
            {
                string id = TierId(kind: kind, tier: tier);
                previous = ReadTier(row: FieldFrom(rows: indexed, id: id, list: rows, field: "structureId",
                        known: _tierIds), id: id, kind: kind, tier: tier,
                        previous: previous, rules: rules);
                typed.Add(key: id, value: previous);
            }
        }

        Require(condition: typed.ContainsKey(key: TierId(kind: StructureKind.Main, tier: opening.InitialMainTier)),
                field: "initialMainTier", place: rows, cause: FaultCause.Entries);
        return new StructureSettings(tiers: [.. rows.EnumerateArray().Select(selector: row =>
                typed[Text(parent: row, field: "structureId")])],
                clearingPrices: ReadClearingPrices(rows: JsonFields.Array(parent: root, field: "clearingPrices"),
                        sites: sites),
                unfinishedHealthFraction: unfinished, repairFraction: fraction, minimumRepairFee: minimumFee,
                repairHealthPerWorkerSecond: Number(parent: repair, field: "healthPerWorkerSecond", minimum: 0.001m,
                        maximum: 100000), startingMainValuation: startingValuation);
    }

    internal static GuardSettings ReadGuards(JsonElement root, StructureSettings structures)
    {
        ImmutableArray<GuardProfile> profiles = ReadProfiles(rows: JsonFields.Array(parent: root,
                field: "profiles"), structures: structures);
        CheckIntrinsic(value: Field(parent: root, field: "intrinsic"));
        JsonElement targeting = Field(parent: root, field: "targeting");
        RequireFlag(parent: targeting, field: "independentArchers", expected: true);
        RequireText(parent: targeting, field: "selection", expected: "nearest-zombie-in-range");
        RequireText(parent: targeting, field: "equalDistancePriority", expected: "enemy-attacking-defended-structure");
        RequireFlag(parent: targeting, field: "wildlife", expected: false);
        RequireFlag(parent: targeting, field: "portals", expected: false);
        ImmutableDictionary<string, ImmutableArray<GuardSocket>> sockets = ReadSockets(rows: JsonFields.Array(
                parent: Field(parent: root, field: "resources"), field: "sockets"), structures: structures,
                profiles: profiles);
        return new GuardSettings(profiles: profiles, sockets: sockets,
                mainAttachments: ReadMainAttachments(value: Field(parent: root, field: "mainAttachments"),
                        structures: structures, profiles: profiles));
    }

    private static readonly ImmutableArray<string> _separateFlags =
    [
        "separateDestroyed", "separateDisabled", "separateRepaired", "separateRebuilt", "separateInventory",
        "separateCorpse", "separateLoot",
    ];
    private static readonly ImmutableArray<string> _towerIds = ["tower-1", "tower-2", "tower-3"];
    private static readonly ImmutableArray<string> _tierIds =
            ["main-1", "main-2", "main-3", "wall-1", "wall-2", "wall-3", .. _towerIds];

    private static string TierId(StructureKind kind, int tier)
    {
        string name = kind switch
        {
            StructureKind.Main => "main",
            StructureKind.Wall => "wall",
            _ => "tower",
        };
        return name + "-" + tier.ToString(provider: CultureInfo.InvariantCulture);
    }

    private static StructureTier ReadTier(JsonElement row, string id, StructureKind kind, int tier,
            StructureTier? previous, TierRules rules)
    {
        try
        {
            return ReadTierRow(row: row, id: id, kind: kind, tier: tier, previous: previous, rules: rules);
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException(message: id + "." + error.Message, innerException: error);
        }
    }

    private static StructureTier ReadTierRow(JsonElement row, string id, StructureKind kind, int tier,
            StructureTier? previous, TierRules rules)
    {
        bool main = kind is StructureKind.Main;
        RequireText(parent: row, field: "kind",
                expected: id[..id.IndexOf(value: '-', comparisonType: StringComparison.Ordinal)]);
        _ = Integer(parent: row, field: "tier", minimum: tier, maximum: tier);
        Expect(parent: row, field: "previousTier", ("previousTier", previous?.Id));
        int required = main ? tier - 1 : tier;
        _ = Integer(parent: row, field: "requiredCompletedMainTier", minimum: required, maximum: required);
        decimal health = Number(parent: row, field: "maximumHealth", minimum: 0.001m, maximum: 100000);
        if (previous is not null)
        {
            Require(condition: health > previous.MaximumHealth, field: "maximumHealth",
                    place: Field(parent: row, field: "maximumHealth"),
                    cause: FaultCause.Relation(other: Field(parent: rules.Rows[key: previous.Id],
                            field: "maximumHealth")));
        }

        bool free = main && tier == 1;
        int price = Integer(parent: row, field: "price", minimum: free ? 0 : 1, maximum: free ? 0 : 100000);
        RequireText(parent: row, field: "priceKind",
                expected: free ? "starting-free" : tier == 1 ? "new-build" : "incremental-upgrade");
        decimal work = free ? Number(parent: row, field: "workerSeconds", minimum: 0, maximum: 0)
                : Milliseconds(root: row, name: "workerSeconds", minimum: 0.001m);
        int valuation = Integer(parent: row, field: "fullValuation", minimum: 1, maximum: 1000000);
        Require(condition: valuation == (free ? rules.StartingValuation
                : checked((previous?.FullValuation ?? 0) + price)), field: "fullValuation",
                place: Field(parent: row, field: "fullValuation"),
                cause: free ? FaultCause.Relation(other: "repair.startingMainValuation")
                        : FaultCause.Relation(other: Field(parent: row, field: "price")));
        int fee = Integer(parent: row, field: "repairFee", minimum: 1, maximum: 1000000);
        Require(condition: fee == Math.Max(val1: rules.MinimumFee, val2: (int)Math.Ceiling(
                d: rules.Fraction * valuation)), field: "repairFee", place: Field(parent: row, field: "repairFee"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "fullValuation")));
        ReadRebuild(row: row, main: main, valuation: valuation, work: work, price: out int? rebuildPrice,
                rebuildWork: out decimal? rebuildWork);
        const string Places = "content/config/jobs.json recruitment.placesByMainTier";
        Require(condition: Integer(parent: row, field: "places", minimum: 0, maximum: 10000)
                == (main ? rules.Places[tier - 1] : 0), field: "places != " + Places,
                place: Field(parent: row, field: "places"),
                cause: main ? FaultCause.Same(authority: Places) : FaultCause.Fixed(expected: "0"));
        string guard = Text(parent: row, field: "guardProfileRef");
        return new StructureTier(id: id, kind: kind, tier: tier, maximumHealth: health, price: price,
                workerMilliseconds: work, rebuildPrice: rebuildPrice, rebuildWorkerMilliseconds: rebuildWork,
                fullValuation: valuation, repairFee: fee, requiredCompletedMainTier: required,
                previousTierId: previous?.Id, socketIds: ReadOutfit(parent: row, field: "socketRefs"),
                guardProfileId: guard is "none" ? null : guard, collisionPixels: ReadCollision(row: row, kind: kind));
    }

    /// <summary>
    /// Reads the DT-10 <c>collision.rect</c> of a wall or tower tier as four authored-pixel integers (X, Y, Width,
    /// Height); a main tier has no independent gameplay shape and must not carry one.
    /// </summary>
    private static PixelRect? ReadCollision(JsonElement row, StructureKind kind)
    {
        const string Name = "collision";
        JsonElement collision = Field(parent: row, field: Name);
        bool present = collision.ValueKind is JsonValueKind.Object
                && collision.TryGetProperty(propertyName: "rect", value: out _);
        if (kind is StructureKind.Main)
        {
            Require(condition: !present, field: Name, place: collision, cause: FaultCause.Entries);
            return null;
        }

        Require(condition: present, field: Name, place: collision, cause: FaultCause.Entries);
        JsonElement rect = collision.GetProperty(propertyName: "rect");
        Require(condition: rect.ValueKind is JsonValueKind.Array && rect.GetArrayLength() == 4, field: Name,
                place: rect, cause: FaultCause.Entries);
        return new PixelRect(x: ReadInteger(value: rect[0], field: Name, minimum: 0, maximum: 4096),
                y: ReadInteger(value: rect[1], field: Name, minimum: 0, maximum: 4096),
                width: ReadInteger(value: rect[2], field: Name, minimum: 1, maximum: 4096),
                height: ReadInteger(value: rect[3], field: Name, minimum: 1, maximum: 4096));
    }

    private static void ReadRebuild(JsonElement row, bool main, int valuation, decimal work, out int? price,
            out decimal? rebuildWork)
    {
        if (main)
        {
            foreach (string field in (ReadOnlySpan<string>)["rebuildPrice", "rebuildWorkerSeconds"])
            {
                JsonElement empty = Field(parent: row, field: field);
                Require(condition: empty.ValueKind is JsonValueKind.Null, field: field, place: empty,
                        cause: FaultCause.Fixed(expected: "null"));
            }

            price = null;
            rebuildWork = null;
            return;
        }

        price = Integer(parent: row, field: "rebuildPrice", minimum: 1, maximum: 1000000);
        Require(condition: price == valuation, field: "rebuildPrice",
                place: Field(parent: row, field: "rebuildPrice"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "fullValuation")));
        rebuildWork = Milliseconds(root: row, name: "rebuildWorkerSeconds", minimum: 0.001m);
        Require(condition: rebuildWork == work, field: "rebuildWorkerSeconds",
                place: Field(parent: row, field: "rebuildWorkerSeconds"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "workerSeconds")));
    }

    private static decimal ReadConstruction(JsonElement value, JobSettings jobs)
    {
        decimal unfinished = Fraction(parent: value, field: "unfinishedHealthFraction", one: false);
        RequireSame(condition: Integer(parent: value, field: "maximumWorkers", minimum: 1, maximum: 100)
                == jobs.Work.MaximumWorkers, field: "construction.maximumWorkers",
                authority: "content/config/jobs.json work.maximumWorkers",
                place: Field(parent: value, field: "maximumWorkers"));
        RequireSame(condition: StringComparer.Ordinal.Equals(x: Text(parent: value, field: "workerRole"),
                y: jobs.Work.WorkerRole), field: "construction.workerRole",
                authority: "content/config/jobs.json work.workerRole",
                place: Field(parent: value, field: "workerRole"));
        RequireFlag(parent: value, field: "oneOrderPerSite", expected: true);
        RequireText(parent: value, field: "concurrentPayment", expected: "atomic-single-order-single-charge");
        RequireText(parent: value, field: "unit", expected: "worker-seconds");
        RequireText(parent: value, field: "unlockTier", expected: "completed-main-only");
        RequireFlag(parent: value, field: "incompleteMainUnlocks", expected: false);
        RequireText(parent: value, field: "rebuild", expected: "previous-completed-tier-directly");
        RequireFlag(parent: value, field: "passiveRepair", expected: false);
        RequireFlag(parent: value, field: "demolitionRefund", expected: false);
        RequireFlag(parent: value, field: "unfinishedDestroyable", expected: true);
        return unfinished;
    }

    private static void CheckRepair(JsonElement repair)
    {
        RequireFlag(parent: repair, field: "missingHealthAffectsFee", expected: false);
        RequireFlag(parent: repair, field: "additionalDamageCoveredUntilFull", expected: true);
        RequireFlag(parent: repair, field: "automaticExtraCharges", expected: false);
        RequireFlag(parent: repair, field: "fundingTakeovers", expected: false);
        RequireFlag(parent: repair, field: "maintenanceSubscription", expected: false);
        RequireFlag(parent: repair, field: "fullHealthPurchase", expected: false);
        RequireFlag(parent: repair, field: "destroyedPurchase", expected: false);
        RequireFlag(parent: repair, field: "upgradeSimultaneous", expected: false);
        RequireText(parent: repair, field: "completion", expected: "close-at-full-health");
        RequireText(parent: repair, field: "laterDamage", expected: "new-explicit-purchase");
    }

    private static void CheckSettings(JsonElement value)
    {
        RequireText(parent: value, field: "futureWorkerSpeeds", expected: "current-config");
        RequireText(parent: value, field: "futurePrices", expected: "current-config");
        RequireText(parent: value, field: "purchasedWork", expected: "retain-remaining-quantity");
        RequireText(parent: value, field: "paidRepair",
                expected: "retain-full-health-target-even-after-maximum-health-change");
    }

    private static ImmutableArray<ClearingPrice> ReadClearingPrices(JsonElement rows, SiteMap sites)
    {
        ImmutableArray<ClearingPrice> prices = [.. rows.EnumerateArray().Select(selector: row => new ClearingPrice(
                ordinal: Integer(parent: row, field: "ordinal", minimum: 1, maximum: 100),
                price: Integer(parent: row, field: "price", minimum: 1, maximum: 100000),
                workerMilliseconds: Milliseconds(root: row, name: "workerSeconds", minimum: 0.001m)))];
        foreach ((int index, ClearingPrice price) in prices.Index())
        {
            Require(condition: price.Ordinal == index + 1, field: "clearingPrices",
                    place: Field(parent: rows[index], field: "ordinal"), cause: FaultCause.Fixed(
                            expected: (index + 1).ToString(provider: CultureInfo.InvariantCulture)));
        }

        var map = FaultCause.Relation(other: "map-sites.json: clearings");
        foreach (MapSide side in (ReadOnlySpan<MapSide>)[MapSide.Left, MapSide.Right])
        {
            Require(condition: sites.Clearings.Count(predicate: clearing => clearing.Side == side)
                    == prices.Length, field: "clearingPrices", place: rows, cause: map);
        }

        Require(condition: sites.Clearings.All(predicate: clearing => clearing.Ordinal <= prices.Length),
                field: "clearingPrices", place: rows, cause: map);
        return prices;
    }

    private static ImmutableArray<GuardProfile> ReadProfiles(JsonElement rows, StructureSettings structures)
    {
        ImmutableArray<GuardProfile> profiles = [.. rows.EnumerateArray().Select(selector: row => new GuardProfile(
                id: Text(parent: row, field: "profileId"),
                tier: Integer(parent: row, field: "tier", minimum: 1, maximum: 3),
                archers: Integer(parent: row, field: "archers", minimum: 1, maximum: 10),
                rangeSubunits: Subunits(parent: row, field: "rangeUnits", minimum: 1, maximum: 1000),
                damage: Number(parent: row, field: "damagePerArcher", minimum: 0, maximum: 10000),
                intervalMilliseconds: Milliseconds(root: row, name: "intervalSeconds", minimum: 0.001m)))];
        Require(condition: profiles.Select(selector: profile => profile.Tier).Order().SequenceEqual(
                second: [1, 2, 3]), field: "profiles.tier", place: rows, cause: FaultCause.Entries);
        foreach ((int index, GuardProfile profile) in profiles.Index())
        {
            RequireSame(condition: StringComparer.Ordinal.Equals(x: profile.Id, y: structures.Tier(
                    kind: StructureKind.Tower, tier: profile.Tier).GuardProfileId), field: "profiles.profileId",
                    authority: "content/config/structures.json " + TierId(kind: StructureKind.Tower,
                            tier: profile.Tier) + ".guardProfileRef",
                    place: Field(parent: rows[index], field: "profileId"));
        }

        return profiles;
    }

    private static void CheckIntrinsic(JsonElement value)
    {
        RequireFlag(parent: value, field: "inventory", expected: false);
        RequireFlag(parent: value, field: "corpse", expected: false);
        RequireFlag(parent: value, field: "loot", expected: false);
        RequireFlag(parent: value, field: "hauling", expected: false);
        RequireFlag(parent: value, field: "leaderEligible", expected: false);
        _ = Integer(parent: value, field: "population", minimum: 0, maximum: 0);
        _ = Integer(parent: value, field: "recruits", minimum: 0, maximum: 0);
        _ = Integer(parent: value, field: "stashGear", minimum: 0, maximum: 0);
        RequireFlag(parent: value, field: "unlimitedArrows", expected: true);
        RequireText(parent: value, field: "bowDurability", expected: "none");
    }

    private static ImmutableDictionary<string, ImmutableArray<GuardSocket>> ReadSockets(JsonElement rows,
            StructureSettings structures, ImmutableArray<GuardProfile> profiles)
    {
        Dictionary<string, JsonElement> indexed = IndexById(rows: rows, field: "structureId");
        Require(condition: indexed.Count == 3, field: "sockets", place: rows, cause: FaultCause.Entries);
        ImmutableDictionary<string, ImmutableArray<GuardSocket>>.Builder sockets =
                ImmutableDictionary.CreateBuilder<string, ImmutableArray<GuardSocket>>(
                        keyComparer: StringComparer.Ordinal);
        foreach ((int index, GuardProfile profile) in profiles.Index())
        {
            StructureTier tower = structures.Tier(kind: StructureKind.Tower, tier: profile.Tier);
            JsonElement list = JsonFields.Array(parent: FieldFrom(rows: indexed, id: tower.Id, list: rows,
                    field: "structureId", known: _towerIds), field: "sockets");
            ImmutableArray<GuardSocket> row = [.. list.EnumerateArray().Select(selector: ReadSocket)];
            string archers = string.Create(provider: CultureInfo.InvariantCulture,
                    handler: $"profiles.{index}.archers");
            Require(condition: row.Length == profile.Archers, field: tower.Id + ".sockets != profile archers",
                    place: list, cause: FaultCause.Relation(other: archers));
            Require(condition: row.Select(selector: socket => socket.Id).Distinct(comparer: StringComparer.Ordinal)
                    .Count() == row.Length, field: tower.Id + ".sockets.id",
                    place: Repeated(values: [.. list.EnumerateArray().Select(selector: socket => Field(parent: socket,
                            field: "id"))]), cause: FaultCause.Twice);
            RequireSame(condition: row.Select(selector: socket => socket.Id).SequenceEqual(second: tower.SocketIds,
                    comparer: StringComparer.Ordinal), field: "resources.sockets." + tower.Id,
                    authority: "content/config/structures.json " + tower.Id + ".socketRefs",
                    place: Mismatch(rows: list, field: "id", expected: tower.SocketIds));
            sockets.Add(key: tower.Id, value: row);
        }

        return sockets.ToImmutable();
    }

    private static MainAttachments ReadMainAttachments(JsonElement value, StructureSettings structures,
            ImmutableArray<GuardProfile> profiles)
    {
        StructureTier main = structures.Tier(kind: StructureKind.Main, tier: Integer(parent: value,
                field: "completedMainTier", minimum: 1, maximum: 3));
        ImmutableArray<GuardAttachment> attachments = [.. JsonFields.Array(parent: value, field: "attachments")
                .EnumerateArray().Select(selector: row => ReadAttachment(row: row, main: main))];
        RequireSame(condition: attachments.Select(selector: attachment => attachment.Id).SequenceEqual(
                second: main.SocketIds, comparer: StringComparer.Ordinal), field: "mainAttachments.attachments",
                authority: "content/config/structures.json " + main.Id + ".socketRefs",
                place: Mismatch(rows: Field(parent: value, field: "attachments"), field: "id",
                        expected: main.SocketIds));
        int profileTier = Integer(parent: value, field: "attackProfileTier", minimum: 1, maximum: 3);
        (int index, GuardProfile profile) = profiles.Index().Single(predicate: candidate =>
                candidate.Item.Tier == profileTier);
        const string Attack = "mainAttachments.attackProfileTier != profiles ";
        JsonElement chosen = Field(parent: value, field: "attackProfileTier");
        Require(condition: Subunits(parent: value, field: "rangeUnits", minimum: 1, maximum: 1000)
                == profile.RangeSubunits, field: Attack + profile.Id, place: chosen,
                cause: FaultCause.Relation(other: Field(parent: value, field: "rangeUnits")));
        Require(condition: Number(parent: value, field: "damagePerArcher", minimum: 0, maximum: 10000)
                == profile.Damage, field: Attack + profile.Id, place: chosen,
                cause: FaultCause.Relation(other: Field(parent: value, field: "damagePerArcher")));
        Require(condition: Milliseconds(root: value, name: "intervalSeconds", minimum: 0.001m)
                == profile.IntervalMilliseconds, field: Attack + profile.Id, place: chosen,
                cause: FaultCause.Relation(other: Field(parent: value, field: "intervalSeconds")));
        int archers = Integer(parent: value, field: "archersPerAttachment", minimum: 1, maximum: 10);
        JsonElement each = Field(parent: value, field: "archersPerAttachment");
        Require(condition: archers == profile.Archers, field: "mainAttachments.archersPerAttachment != profiles "
                + profile.Id + " archers", place: each, cause: FaultCause.Relation(other: string.Create(
                        provider: CultureInfo.InvariantCulture, handler: $"profiles.{index}.archers")));
        Require(condition: Integer(parent: value, field: "totalArchers", minimum: 1, maximum: 100)
                == checked(attachments.Length * archers), field: "totalArchers",
                place: Field(parent: value, field: "totalArchers"), cause: FaultCause.Relation(other: each));
        RequireFlag(parent: value, field: "shareMainHealth", expected: true);
        foreach (string separate in _separateFlags)
        {
            RequireFlag(parent: value, field: separate, expected: false);
        }

        return new MainAttachments(completedMainTier: main.Tier, profileTier: profileTier, attachments: attachments);
    }

    private static GuardAttachment ReadAttachment(JsonElement row, StructureTier main)
    {
        Require(condition: StringComparer.Ordinal.Equals(x: Text(parent: row, field: "guard"),
                y: main.GuardProfileId), field: "guard", place: Field(parent: row, field: "guard"),
                cause: FaultCause.Relation(other: "structures.json: " + main.Id + ".guardProfileRef"));
        return new GuardAttachment(id: Text(parent: row, field: "id"),
                positionPixels: ReadPoint(value: Field(parent: row, field: "position"), field: "position"),
                phase: ReadPhase(parent: row));
    }

    private static GuardSocket ReadSocket(JsonElement socket)
    {
        return new GuardSocket(id: Text(parent: socket, field: "id"),
                positionPixels: ReadPoint(value: Field(parent: socket, field: "position"), field: "position"),
                phase: ReadPhase(parent: socket), facing: ReadFacing(parent: socket),
                projectileOriginPixels: ReadPoint(value: Field(parent: socket, field: "projectileOrigin"),
                        field: "projectileOrigin"));
    }

    private static decimal ReadPhase(JsonElement parent)
    {
        return Fraction(parent: parent, field: "phase", zero: true, one: false);
    }

    private static int ReadFacing(JsonElement parent)
    {
        int facing = Integer(parent: parent, field: "facing", minimum: -1, maximum: 1);
        Require(condition: facing != 0, field: "facing", place: Field(parent: parent, field: "facing"),
                cause: FaultCause.Fixed(expected: "-1 or 1"));
        return facing;
    }

    private static PixelPoint ReadPoint(JsonElement value, string field)
    {
        Require(condition: value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 2, field: field,
                place: value, cause: FaultCause.Entries);
        return new PixelPoint(x: ReadInteger(value: value[0], field: field, minimum: -10000, maximum: 10000),
                y: ReadInteger(value: value[1], field: field, minimum: -10000, maximum: 10000));
    }

    [StructLayout(layoutKind: LayoutKind.Auto)]
    private readonly record struct TierRules
    {
        internal TierRules(decimal fraction, int minimumFee, int startingValuation, ImmutableArray<int> places,
                Dictionary<string, JsonElement> rows)
        {
            Fraction = fraction;
            MinimumFee = minimumFee;
            StartingValuation = startingValuation;
            Places = places;
            Rows = rows;
        }

        internal decimal Fraction { get; }
        internal int MinimumFee { get; }
        internal int StartingValuation { get; }
        internal ImmutableArray<int> Places { get; }
        internal Dictionary<string, JsonElement> Rows { get; }
    }
}

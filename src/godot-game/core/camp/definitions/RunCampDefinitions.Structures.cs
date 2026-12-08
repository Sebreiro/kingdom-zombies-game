using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Content.RunDefinitions;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads DT-10 structure tiers, clearing prices, construction and repair rules, and DT-11 guard profiles, tower
/// sockets and main-building attachments. Fees, valuations, prerequisites, fireside capacities, worker limits and
/// sockets are checked against their authorities at load.
/// </summary>
internal sealed partial class RunCampDefinitions
{
    internal static StructureSettings ReadStructures(JsonElement root, OpeningSettings opening, JobSettings jobs,
            SiteMap sites)
    {
        JsonElement repair = Field(parent: root, field: "repair");
        decimal fraction = Number(parent: repair, field: "fraction", minimum: 0, maximum: 1);
        Require(condition: fraction > 0, field: "fraction");
        int minimumFee = Integer(parent: repair, field: "minimumFee", minimum: 1, maximum: 100000);
        int startingValuation = Integer(parent: repair, field: "startingMainValuation", minimum: 1, maximum: 100000);
        CheckRepair(repair: repair);
        decimal unfinished = ReadConstruction(value: Field(parent: root, field: "construction"), jobs: jobs);
        CheckSettings(value: Field(parent: root, field: "settings"));
        JsonElement rows = RunDefinitions.Array(parent: root, field: "tiers");
        Dictionary<string, JsonElement> indexed = IndexById(rows: rows, field: "structureId");
        Require(condition: indexed.Count == 9, field: "tiers");
        var typed = new Dictionary<string, StructureTier>(comparer: StringComparer.Ordinal);
        var rules = new TierRules(fraction: fraction, minimumFee: minimumFee, startingValuation: startingValuation,
                fireside: jobs.Recruitment.FiresideCapByMainTier);
        foreach (StructureKind kind in (ReadOnlySpan<StructureKind>)
                [StructureKind.Main, StructureKind.Wall, StructureKind.Tower])
        {
            StructureTier? previous = null;
            for (int tier = 1; tier <= 3; tier++)
            {
                string id = TierId(kind: kind, tier: tier);
                previous = ReadTier(row: FieldFrom(rows: indexed, id: id), id: id, kind: kind, tier: tier,
                        previous: previous, rules: rules);
                typed.Add(key: id, value: previous);
            }
        }

        Require(condition: typed.ContainsKey(key: TierId(kind: StructureKind.Main, tier: opening.InitialMainTier)),
                field: "initialMainTier");
        return new StructureSettings(tiers: [.. rows.EnumerateArray().Select(selector: row =>
                typed[Text(parent: row, field: "structureId")])],
                clearingPrices: ReadClearingPrices(rows: RunDefinitions.Array(parent: root, field: "clearingPrices"),
                        sites: sites),
                unfinishedHealthFraction: unfinished, repairFraction: fraction, minimumRepairFee: minimumFee,
                repairHealthPerWorkerSecond: Number(parent: repair, field: "healthPerWorkerSecond", minimum: 0.001m,
                        maximum: 100000), startingMainValuation: startingValuation);
    }

    internal static GuardSettings ReadGuards(JsonElement root, StructureSettings structures)
    {
        ImmutableArray<GuardProfile> profiles = ReadProfiles(rows: RunDefinitions.Array(parent: root,
                field: "profiles"), structures: structures);
        CheckIntrinsic(value: Field(parent: root, field: "intrinsic"));
        JsonElement targeting = Field(parent: root, field: "targeting");
        RequireFlag(parent: targeting, field: "independentArchers", expected: true);
        RequireText(parent: targeting, field: "selection", expected: "nearest-zombie-in-range");
        RequireText(parent: targeting, field: "equalDistancePriority", expected: "enemy-attacking-defended-structure");
        RequireFlag(parent: targeting, field: "wildlife", expected: false);
        RequireFlag(parent: targeting, field: "portals", expected: false);
        ImmutableDictionary<string, ImmutableArray<Socket>> sockets = ReadSockets(rows: RunDefinitions.Array(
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
        Require(condition: StringComparer.Ordinal.Equals(x: Text(parent: row, field: "kind"),
                y: id[..id.IndexOf(value: '-', comparisonType: StringComparison.Ordinal)]), field: "kind");
        _ = Integer(parent: row, field: "tier", minimum: tier, maximum: tier);
        Require(condition: StringComparer.Ordinal.Equals(x: NullableText(parent: row, field: "previousTier"),
                y: previous?.Id), field: "previousTier");
        int required = Integer(parent: row, field: "requiredCompletedMainTier", minimum: 0, maximum: 3);
        Require(condition: required == (main ? tier - 1 : tier), field: "requiredCompletedMainTier");
        decimal health = Number(parent: row, field: "maximumHealth", minimum: 0.001m, maximum: 100000);
        Require(condition: previous is null || health > previous.MaximumHealth, field: "maximumHealth");
        bool free = main && tier == 1;
        int price = Integer(parent: row, field: "price", minimum: free ? 0 : 1, maximum: free ? 0 : 100000);
        RequireText(parent: row, field: "priceKind",
                expected: free ? "starting-free" : tier == 1 ? "new-build" : "incremental-upgrade");
        decimal work = Milliseconds(root: row, name: "workerSeconds", minimum: free ? 0 : 0.001m);
        Require(condition: !free || work == 0, field: "workerSeconds");
        int valuation = Integer(parent: row, field: "fullValuation", minimum: 1, maximum: 1000000);
        Require(condition: valuation == (free ? rules.StartingValuation
                : checked((previous?.FullValuation ?? 0) + price)), field: "fullValuation");
        int fee = Integer(parent: row, field: "repairFee", minimum: 1, maximum: 1000000);
        Require(condition: fee == Math.Max(val1: rules.MinimumFee, val2: (int)Math.Ceiling(
                d: rules.Fraction * valuation)), field: "repairFee");
        ReadRebuild(row: row, main: main, valuation: valuation, work: work, price: out int? rebuildPrice,
                rebuildWork: out decimal? rebuildWork);
        RequireSame(condition: Integer(parent: row, field: "firesideCapacity", minimum: 0, maximum: 10000)
                == (main ? rules.Fireside[tier - 1] : 0), field: "firesideCapacity",
                authority: "content/config/jobs.json recruitment.unassignedCapByMainTier");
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
            Require(condition: !present, field: Name);
            return null;
        }

        Require(condition: present, field: Name);
        JsonElement rect = collision.GetProperty(propertyName: "rect");
        Require(condition: rect.ValueKind is JsonValueKind.Array && rect.GetArrayLength() == 4, field: Name);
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
            Require(condition: Field(parent: row, field: "rebuildPrice").ValueKind is JsonValueKind.Null,
                    field: "rebuildPrice");
            Require(condition: Field(parent: row, field: "rebuildWorkerSeconds").ValueKind is JsonValueKind.Null,
                    field: "rebuildWorkerSeconds");
            price = null;
            rebuildWork = null;
            return;
        }

        price = Integer(parent: row, field: "rebuildPrice", minimum: 1, maximum: 1000000);
        Require(condition: price == valuation, field: "rebuildPrice");
        rebuildWork = Milliseconds(root: row, name: "rebuildWorkerSeconds", minimum: 0.001m);
        Require(condition: rebuildWork == work, field: "rebuildWorkerSeconds");
    }

    private static decimal ReadConstruction(JsonElement value, JobSettings jobs)
    {
        decimal unfinished = Number(parent: value, field: "unfinishedHealthFraction", minimum: 0, maximum: 1);
        Require(condition: unfinished is > 0 and < 1, field: "unfinishedHealthFraction");
        RequireSame(condition: Integer(parent: value, field: "maximumWorkers", minimum: 1, maximum: 100)
                == jobs.Work.MaximumWorkers, field: "construction.maximumWorkers",
                authority: "content/config/jobs.json work.maximumWorkers");
        RequireSame(condition: StringComparer.Ordinal.Equals(x: Text(parent: value, field: "workerRole"),
                y: jobs.Work.WorkerRole), field: "construction.workerRole",
                authority: "content/config/jobs.json work.workerRole");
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
        Require(condition: prices.Select(selector: price => price.Ordinal).SequenceEqual(
                second: Enumerable.Range(start: 1, count: prices.Length)), field: "clearingPrices");
        foreach (Side side in (ReadOnlySpan<Side>)[Side.Left, Side.Right])
        {
            Require(condition: sites.Clearings.Count(predicate: clearing => clearing.Side == side)
                    == prices.Length, field: "clearingPrices");
        }

        Require(condition: sites.Clearings.All(predicate: clearing => clearing.Ordinal <= prices.Length),
                field: "clearingPrices");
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
                second: [1, 2, 3]), field: "profiles.tier");
        foreach (GuardProfile profile in profiles)
        {
            RequireSame(condition: StringComparer.Ordinal.Equals(x: profile.Id, y: structures.Tier(
                    kind: StructureKind.Tower, tier: profile.Tier).GuardProfileId), field: "profiles.profileId",
                    authority: "content/config/structures.json " + TierId(kind: StructureKind.Tower,
                            tier: profile.Tier) + ".guardProfileRef");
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

    private static ImmutableDictionary<string, ImmutableArray<Socket>> ReadSockets(JsonElement rows,
            StructureSettings structures, ImmutableArray<GuardProfile> profiles)
    {
        Dictionary<string, JsonElement> indexed = IndexById(rows: rows, field: "structureId");
        Require(condition: indexed.Count == 3, field: "sockets");
        ImmutableDictionary<string, ImmutableArray<Socket>>.Builder sockets =
                ImmutableDictionary.CreateBuilder<string, ImmutableArray<Socket>>(keyComparer: StringComparer.Ordinal);
        foreach (GuardProfile profile in profiles)
        {
            StructureTier tower = structures.Tier(kind: StructureKind.Tower, tier: profile.Tier);
            ImmutableArray<Socket> row = [.. RunDefinitions.Array(parent: FieldFrom(rows: indexed, id: tower.Id),
                    field: "sockets").EnumerateArray().Select(selector: socket => new Socket(
                            id: Text(parent: socket, field: "id"),
                            positionPixels: ReadPoint(value: Field(parent: socket, field: "position"),
                                    field: "position"),
                            phase: ReadPhase(parent: socket),
                            facing: ReadFacing(parent: socket),
                            projectileOriginPixels: ReadPoint(value: Field(parent: socket,
                                    field: "projectileOrigin"), field: "projectileOrigin")))];
            Require(condition: row.Length == profile.Archers, field: tower.Id + ".sockets != profile archers");
            Require(condition: row.Select(selector: socket => socket.Id).Distinct(comparer: StringComparer.Ordinal)
                    .Count() == row.Length, field: tower.Id + ".sockets.id");
            RequireSame(condition: row.Select(selector: socket => socket.Id).SequenceEqual(second: tower.SocketIds,
                    comparer: StringComparer.Ordinal), field: "resources.sockets." + tower.Id,
                    authority: "content/config/structures.json " + tower.Id + ".socketRefs");
            sockets.Add(key: tower.Id, value: row);
        }

        return sockets.ToImmutable();
    }

    private static MainAttachments ReadMainAttachments(JsonElement value, StructureSettings structures,
            ImmutableArray<GuardProfile> profiles)
    {
        StructureTier main = structures.Tier(kind: StructureKind.Main, tier: Integer(parent: value,
                field: "completedMainTier", minimum: 1, maximum: 3));
        ImmutableArray<Attachment> attachments = [.. RunDefinitions.Array(parent: value, field: "attachments")
                .EnumerateArray().Select(selector: row => ReadAttachment(row: row, main: main))];
        RequireSame(condition: attachments.Select(selector: attachment => attachment.Id).SequenceEqual(
                second: main.SocketIds, comparer: StringComparer.Ordinal), field: "mainAttachments.attachments",
                authority: "content/config/structures.json " + main.Id + ".socketRefs");
        int profileTier = Integer(parent: value, field: "attackProfileTier", minimum: 1, maximum: 3);
        GuardProfile profile = profiles.Single(predicate: candidate => candidate.Tier == profileTier);
        RequireSame(condition: Subunits(parent: value, field: "rangeUnits", minimum: 1, maximum: 1000)
                == profile.RangeSubunits && Number(parent: value, field: "damagePerArcher", minimum: 0,
                        maximum: 10000) == profile.Damage
                && Milliseconds(root: value, name: "intervalSeconds", minimum: 0.001m) == profile.IntervalMilliseconds,
                field: "mainAttachments.attackProfileTier", authority: "profiles " + profile.Id);
        int archers = Integer(parent: value, field: "archersPerAttachment", minimum: 1, maximum: 10);
        RequireSame(condition: archers == profile.Archers, field: "mainAttachments.archersPerAttachment",
                authority: "profiles " + profile.Id + " archers");
        Require(condition: Integer(parent: value, field: "totalArchers", minimum: 1, maximum: 100)
                == checked(attachments.Length * archers), field: "totalArchers");
        RequireFlag(parent: value, field: "shareMainHealth", expected: true);
        foreach (string separate in _separateFlags)
        {
            RequireFlag(parent: value, field: separate, expected: false);
        }

        return new MainAttachments(completedMainTier: main.Tier, profileTier: profileTier, attachments: attachments);
    }

    private static Attachment ReadAttachment(JsonElement row, StructureTier main)
    {
        Require(condition: StringComparer.Ordinal.Equals(x: Text(parent: row, field: "guard"),
                y: main.GuardProfileId), field: "guard");
        return new Attachment(id: Text(parent: row, field: "id"),
                positionPixels: ReadPoint(value: Field(parent: row, field: "position"), field: "position"),
                phase: ReadPhase(parent: row));
    }

    private static decimal ReadPhase(JsonElement parent)
    {
        decimal phase = Number(parent: parent, field: "phase", minimum: 0, maximum: 1);
        Require(condition: phase < 1, field: "phase");
        return phase;
    }

    private static int ReadFacing(JsonElement parent)
    {
        int facing = Integer(parent: parent, field: "facing", minimum: -1, maximum: 1);
        Require(condition: facing != 0, field: "facing");
        return facing;
    }

    private static PixelPoint ReadPoint(JsonElement value, string field)
    {
        Require(condition: value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 2, field: field);
        return new PixelPoint(x: ReadInteger(value: value[0], field: field, minimum: -10000, maximum: 10000),
                y: ReadInteger(value: value[1], field: field, minimum: -10000, maximum: 10000));
    }

    /// <summary>The kind of a camp structure.</summary>
    internal enum StructureKind
    {
        /// <summary>The main building.</summary>
        Main,

        /// <summary>A wall site.</summary>
        Wall,

        /// <summary>A tower site.</summary>
        Tower,
    }

    /// <summary>An authored DT-11 assembly coordinate in pixels; 07-23 converts it to world space.</summary>
    [StructLayout(layoutKind: LayoutKind.Auto)]
    internal readonly record struct PixelPoint
    {
        internal PixelPoint(int x, int y)
        {
            X = x;
            Y = y;
        }

        internal int X { get; }
        internal int Y { get; }
    }

    /// <summary>An authored DT-10 rectangle in art-frame pixels: X and Y from the top-left, y grows downward.</summary>
    [StructLayout(layoutKind: LayoutKind.Auto)]
    internal readonly record struct PixelRect
    {
        internal PixelRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>Gets the left edge in authored pixels.</summary>
        internal int X { get; }

        /// <summary>Gets the top edge in authored pixels (y grows downward).</summary>
        internal int Y { get; }

        /// <summary>Gets the width in authored pixels.</summary>
        internal int Width { get; }

        /// <summary>Gets the height in authored pixels.</summary>
        internal int Height { get; }
    }

    /// <summary>DT-10 tiers, clearing prices and the construction and repair rules.</summary>
    internal sealed record StructureSettings
    {
        internal StructureSettings(ImmutableArray<StructureTier> tiers, ImmutableArray<ClearingPrice> clearingPrices,
                decimal unfinishedHealthFraction, decimal repairFraction, int minimumRepairFee,
                decimal repairHealthPerWorkerSecond, int startingMainValuation)
        {
            Tiers = tiers;
            ClearingPrices = clearingPrices;
            UnfinishedHealthFraction = unfinishedHealthFraction;
            RepairFraction = repairFraction;
            MinimumRepairFee = minimumRepairFee;
            RepairHealthPerWorkerSecond = repairHealthPerWorkerSecond;
            StartingMainValuation = startingMainValuation;
        }

        internal ImmutableArray<StructureTier> Tiers { get; }
        internal ImmutableArray<ClearingPrice> ClearingPrices { get; }
        internal decimal UnfinishedHealthFraction { get; }
        internal decimal RepairFraction { get; }
        internal int MinimumRepairFee { get; }
        internal decimal RepairHealthPerWorkerSecond { get; }
        internal int StartingMainValuation { get; }

        internal StructureTier Tier(StructureKind kind, int tier)
        {
            return Tiers.FirstOrDefault(predicate: candidate => candidate.Kind == kind && candidate.Tier == tier)
                    ?? throw new InvalidOperationException(message: kind + " tier " + tier);
        }
    }

    /// <summary>One structure tier with its prices, work, valuation, fee, prerequisites and guard sockets.</summary>
    internal sealed record StructureTier
    {
        internal StructureTier(string id, StructureKind kind, int tier, decimal maximumHealth, int price,
                decimal workerMilliseconds, int? rebuildPrice, decimal? rebuildWorkerMilliseconds, int fullValuation,
                int repairFee, int requiredCompletedMainTier, string? previousTierId, ImmutableArray<string> socketIds,
                string? guardProfileId, PixelRect? collisionPixels = null)
        {
            Id = id;
            Kind = kind;
            Tier = tier;
            MaximumHealth = maximumHealth;
            Price = price;
            WorkerMilliseconds = workerMilliseconds;
            RebuildPrice = rebuildPrice;
            RebuildWorkerMilliseconds = rebuildWorkerMilliseconds;
            FullValuation = fullValuation;
            RepairFee = repairFee;
            RequiredCompletedMainTier = requiredCompletedMainTier;
            PreviousTierId = previousTierId;
            SocketIds = socketIds;
            GuardProfileId = guardProfileId;
            CollisionPixels = collisionPixels;
        }

        internal string Id { get; }
        internal StructureKind Kind { get; }
        internal int Tier { get; }
        internal decimal MaximumHealth { get; }
        internal int Price { get; }
        internal decimal WorkerMilliseconds { get; }
        internal int? RebuildPrice { get; }
        internal decimal? RebuildWorkerMilliseconds { get; }
        internal int FullValuation { get; }
        internal int RepairFee { get; }
        internal int RequiredCompletedMainTier { get; }
        internal string? PreviousTierId { get; }
        internal ImmutableArray<string> SocketIds { get; }
        internal string? GuardProfileId { get; }

        /// <summary>
        /// Gets the gameplay body of the tier in its authored art frame (DT-10 <c>collision.rect</c>; walls and
        /// towers only). Its bottom-centre stands on the structure contact; RunCampGuards uses it for the C-07
        /// socket conversion.
        /// </summary>
        internal PixelRect? CollisionPixels { get; }
    }

    /// <summary>The price and worker time of the clearing at one ordinal from the main building.</summary>
    internal sealed record ClearingPrice
    {
        internal ClearingPrice(int ordinal, int price, decimal workerMilliseconds)
        {
            Ordinal = ordinal;
            Price = price;
            WorkerMilliseconds = workerMilliseconds;
        }

        internal int Ordinal { get; }
        internal int Price { get; }
        internal decimal WorkerMilliseconds { get; }
    }

    /// <summary>DT-11 guard profiles, tower sockets and the main-building attachments.</summary>
    internal sealed record GuardSettings
    {
        internal GuardSettings(ImmutableArray<GuardProfile> profiles,
                ImmutableDictionary<string, ImmutableArray<Socket>> sockets, MainAttachments mainAttachments)
        {
            Profiles = profiles;
            Sockets = sockets;
            MainAttachments = mainAttachments;
        }

        internal ImmutableArray<GuardProfile> Profiles { get; }
        internal ImmutableDictionary<string, ImmutableArray<Socket>> Sockets { get; }
        internal MainAttachments MainAttachments { get; }

        internal GuardProfile Profile(int tier)
        {
            return Profiles.FirstOrDefault(predicate: candidate => candidate.Tier == tier)
                    ?? throw new InvalidOperationException(message: "guard profile tier " + tier);
        }
    }

    /// <summary>The archers, range, damage and interval of one guard profile tier.</summary>
    internal sealed record GuardProfile
    {
        internal GuardProfile(string id, int tier, int archers, long rangeSubunits, decimal damage,
                decimal intervalMilliseconds)
        {
            Id = id;
            Tier = tier;
            Archers = archers;
            RangeSubunits = rangeSubunits;
            Damage = damage;
            IntervalMilliseconds = intervalMilliseconds;
        }

        internal string Id { get; }
        internal int Tier { get; }
        internal int Archers { get; }
        internal long RangeSubunits { get; }
        internal decimal Damage { get; }
        internal decimal IntervalMilliseconds { get; }
    }

    /// <summary>One tower guard socket in authored assembly pixels.</summary>
    internal sealed record Socket
    {
        internal Socket(string id, PixelPoint positionPixels, decimal phase, int facing,
                PixelPoint projectileOriginPixels)
        {
            Id = id;
            PositionPixels = positionPixels;
            Phase = phase;
            Facing = facing;
            ProjectileOriginPixels = projectileOriginPixels;
        }

        internal string Id { get; }
        internal PixelPoint PositionPixels { get; }
        internal decimal Phase { get; }
        internal int Facing { get; }
        internal PixelPoint ProjectileOriginPixels { get; }
    }

    /// <summary>The guards attached to the completed main building and the profile tier they attack with.</summary>
    internal sealed record MainAttachments
    {
        internal MainAttachments(int completedMainTier, int profileTier, ImmutableArray<Attachment> attachments)
        {
            CompletedMainTier = completedMainTier;
            ProfileTier = profileTier;
            Attachments = attachments;
        }

        internal int CompletedMainTier { get; }
        internal int ProfileTier { get; }
        internal ImmutableArray<Attachment> Attachments { get; }
    }

    /// <summary>One main-building guard attachment in authored assembly pixels.</summary>
    internal sealed record Attachment
    {
        internal Attachment(string id, PixelPoint positionPixels, decimal phase)
        {
            Id = id;
            PositionPixels = positionPixels;
            Phase = phase;
        }

        internal string Id { get; }
        internal PixelPoint PositionPixels { get; }
        internal decimal Phase { get; }
    }

    [StructLayout(layoutKind: LayoutKind.Auto)]
    private readonly record struct TierRules
    {
        internal TierRules(decimal fraction, int minimumFee, int startingValuation, ImmutableArray<int> fireside)
        {
            Fraction = fraction;
            MinimumFee = minimumFee;
            StartingValuation = startingValuation;
            Fireside = fireside;
        }

        internal decimal Fraction { get; }
        internal int MinimumFee { get; }
        internal int StartingValuation { get; }
        internal ImmutableArray<int> Fireside { get; }
    }
}

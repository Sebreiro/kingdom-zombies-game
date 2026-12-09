using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.RunDefinitions;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads every DT-08 section (food sale, NPC consumption, plants, gathering and wildlife) and the Phase 7 parts of
/// the DT-09 camp map. DT-08 is the authority for plant stock and the wildlife batch, which DT-09 must match.
/// </summary>
internal sealed partial class RunCampDefinitions
{
    internal static FoodSettings ReadFood(JsonElement root, ImmutableDictionary<string, ItemDefinition> items)
    {
        ImmutableDictionary<string, int>.Builder prices = ImmutableDictionary.CreateBuilder<string, int>(
                keyComparer: StringComparer.Ordinal);
        foreach ((string id, JsonElement row) in IndexById(rows: RunDefinitions.Array(parent: root, field: "food"),
                field: "itemRef"))
        {
            Require(condition: items.TryGetValue(key: id, value: out ItemDefinition? item) && item.IsFood,
                    field: "itemRef");
            prices.Add(key: id, value: Integer(parent: row, field: "salePrice", minimum: 1, maximum: 10000));
        }

        JsonElement consumption = Field(parent: root, field: "consumption");
        decimal health = Number(parent: consumption, field: "healthThresholdFraction", minimum: 0, maximum: 1);
        Require(condition: health > 0, field: "healthThresholdFraction");
        decimal stamina = Number(parent: consumption, field: "staminaThresholdFraction", minimum: 0, maximum: 1);
        Require(condition: stamina > 0, field: "staminaThresholdFraction");
        RequireText(parent: consumption, field: "thresholdComparison", expected: "at-or-below-either");
        RequireText(parent: consumption, field: "restock", expected: "safe-only");
        RequireFlag(parent: consumption, field: "hunger", expected: false);
        RequireFlag(parent: consumption, field: "cooking", expected: false);
        _ = Number(parent: consumption, field: "starvationDamage", minimum: 0, maximum: 0);
        RequireText(parent: consumption, field: "restores", expected: "health-and-stamina-clamped-to-maxima");
        CheckSale(sale: Field(parent: root, field: "sale"));
        JsonElement gathering = Field(parent: root, field: "gathering");
        RequireText(parent: gathering, field: "destination", expected: "gatherer-inventory");
        RequireText(parent: gathering, field: "refill", expected: "to-limit-not-additive-once-per-dawn");
        RequireFlag(parent: gathering, field: "constructionTreesRemovePlants", expected: false);
        return new FoodSettings(salePrices: prices.ToImmutable(),
                npcReserveItems: Integer(parent: consumption, field: "npcReserveItems", minimum: 1, maximum: 100),
                npcHealthThreshold: health, npcStaminaThreshold: stamina,
                npcCooldownMilliseconds: Milliseconds(root: consumption, name: "cooldownSeconds", minimum: 0.001m),
                plants: ReadPlants(rows: RunDefinitions.Array(parent: root, field: "plants"), items: items),
                gatherMillisecondsPerItem: Milliseconds(root: gathering, name: "secondsPerItem", minimum: 0.001m));
    }

    internal static WildlifeSettings ReadWildlife(JsonElement root, FoodSettings food, OpeningSettings opening)
    {
        JsonElement wildlife = Field(parent: root, field: "wildlife");
        RequireSame(condition: Integer(parent: wildlife, field: "livingCap", minimum: 0, maximum: 10000)
                == opening.LivingWildlifeCap, field: "wildlife.livingCap",
                authority: "content/config/run.json livingWildlifeCap");
        ImmutableDictionary<string, Prey> prey = ReadPrey(rows: RunDefinitions.Array(parent: wildlife,
                field: "prey"));
        string meat = Text(parent: wildlife, field: "meatItemRef");
        Require(condition: meat is "IT-10" && food.SalePrices.ContainsKey(key: meat), field: "meatItemRef");
        RequireFlag(parent: wildlife, field: "activePortalCrossing", expected: false);
        RequireFlag(parent: wildlife, field: "recruitable", expected: false);
        RequireFlag(parent: wildlife, field: "playerControlEligible", expected: false);
        RequireFlag(parent: wildlife, field: "attacks", expected: false);
        RequireFlag(parent: wildlife, field: "zombiesTarget", expected: false);
        RequireText(parent: wildlife, field: "excess", expected: "skip-additions-never-delete-existing");
        RequireFlag(parent: wildlife, field: "remainingPersist", expected: true);
        RequireText(parent: wildlife, field: "dawnBatch", expected: "once-only-no-load-or-join-replay");
        RequireFlag(parent: wildlife, field: "actualBowAmmunition", expected: true);
        RequireFlag(parent: wildlife, field: "reachableOnly", expected: true);
        return new WildlifeSettings(batch: ReadBatch(value: Field(parent: wildlife, field: "batchPerZone"),
                prey: prey), prey: prey,
                dangerDistanceSubunits: Subunits(parent: wildlife, field: "dangerDistanceUnits", minimum: 1,
                        maximum: 1000),
                hunterBeyondBorderSubunits: Subunits(parent: wildlife, field: "hunterBeyondBorderUnits", minimum: 0,
                        maximum: 1000), meatItemId: meat);
    }

    internal static SiteMap ReadSites(JsonElement root, FoodSettings food, WildlifeSettings wildlife,
            SurvivorSettings survivors)
    {
        JsonElement edges = RunDefinitions.Array(parent: root, field: "edges");
        Require(condition: edges.GetArrayLength() == 2, field: "edges");
        long left = checked(ReadInteger(value: edges[0], field: "edges", minimum: -10000, maximum: -1)
                * RunWorld.SubunitsPerUnit);
        long right = checked(ReadInteger(value: edges[1], field: "edges", minimum: 1, maximum: 10000)
                * RunWorld.SubunitsPerUnit);
        ImmutableArray<Placed> portals = Place(root: root, field: "portals", left: left, right: right);
        ImmutableArray<Placed> walls = Place(root: root, field: "walls", left: left, right: right);
        ImmutableArray<Placed> towers = Place(root: root, field: "towers", left: left, right: right);
        ImmutableArray<Placed> clearings = Place(root: root, field: "clearings", left: left, right: right);
        ImmutableArray<Placed> plants = Place(root: root, field: "plants", left: left, right: right);
        JsonElement zones = RunDefinitions.Array(parent: root, field: "wildlifeZones");
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (string id in portals.Concat(second: walls).Concat(second: towers).Concat(second: clearings)
                .Concat(second: plants).Select(selector: placed => placed.Id).Concat(second: zones.EnumerateArray()
                        .Select(selector: zone => Text(parent: zone, field: "id"))))
        {
            Require(condition: ids.Add(item: id), field: "id." + id);
        }

        ReadBoundaries(root: root, survivors: survivors);
        return new SiteMap(leftEdgeSubunits: left, rightEdgeSubunits: right,
                portals: [.. portals.Select(selector: portal => ReadPortal(placed: portal,
                        ordinal: Rank(group: portals, item: portal)))],
                walls: [.. walls.Select(selector: wall => ReadSite(placed: wall, ordinal: Rank(group: walls,
                        item: wall), portals: portals, clearings: clearings))],
                towers: [.. towers.Select(selector: tower => ReadSite(placed: tower, ordinal: Rank(group: towers,
                        item: tower), portals: portals, clearings: clearings))],
                clearings: [.. clearings.Select(selector: clearing => ReadClearing(placed: clearing,
                        ordinal: Rank(group: clearings, item: clearing), sites: [.. walls, .. towers]))],
                plants: [.. plants.Select(selector: plant => ReadPlantSite(placed: plant, food: food))],
                wildlifeZones: [.. zones.EnumerateArray().Select(selector: zone => ReadZone(row: zone, left: left,
                        right: right, portals: portals, wildlife: wildlife))]);
    }

    private static void CheckSale(JsonElement sale)
    {
        RequireText(parent: sale, field: "source", expected: "shared-stash-food-only");
        RequireText(parent: sale, field: "proceeds", expected: "physical-money-in-shared-stash");
        RequireText(parent: sale, field: "price", expected: "fixed-per-item");
        RequireText(parent: sale, field: "dailyQuota", expected: "unlimited");
        RequireFlag(parent: sale, field: "automaticExpensePayment", expected: false);
        RequireFlag(parent: sale, field: "sellerCashTransfer", expected: false);
    }

    private static ImmutableDictionary<string, Plant> ReadPlants(JsonElement rows,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        ImmutableDictionary<string, Plant>.Builder plants = ImmutableDictionary.CreateBuilder<string, Plant>(
                keyComparer: StringComparer.Ordinal);
        foreach ((string id, JsonElement row) in IndexById(rows: rows, field: "plantId"))
        {
            string item = Text(parent: row, field: "itemRef");
            Require(condition: items.TryGetValue(key: item, value: out ItemDefinition? definition) && definition.IsFood,
                    field: "itemRef");
            plants.Add(key: id, value: new Plant(id: id, itemId: item,
                    dawnStock: Integer(parent: row, field: "dawnStock", minimum: 1, maximum: 10000)));
        }

        return plants.ToImmutable();
    }

    private static ImmutableDictionary<string, Prey> ReadPrey(JsonElement rows)
    {
        ImmutableDictionary<string, Prey>.Builder prey = ImmutableDictionary.CreateBuilder<string, Prey>(
                keyComparer: StringComparer.Ordinal);
        foreach ((string id, JsonElement row) in IndexById(rows: rows, field: "preyId"))
        {
            prey.Add(key: id, value: new Prey(id: id,
                    health: Number(parent: row, field: "health", minimum: 0.001m, maximum: 10000),
                    fleeSpeedUnitsPerSecond: Number(parent: row, field: "fleeSpeedUnitsPerSecond", minimum: 0.001m,
                            maximum: 1000),
                    meat: Integer(parent: row, field: "meat", minimum: 1, maximum: 10000)));
        }

        return prey.ToImmutable();
    }

    private static ImmutableArray<SpeciesCount> ReadBatch(JsonElement value, ImmutableDictionary<string, Prey> prey)
    {
        Require(condition: value.ValueKind is JsonValueKind.Object, field: "batchPerZone");
        ImmutableArray<SpeciesCount> batch = [.. value.EnumerateObject().Select(selector: species =>
                new SpeciesCount(species: species.Name, count: ReadInteger(value: species.Value,
                        field: "batchPerZone", minimum: 0, maximum: 100)))];
        Require(condition: batch.All(predicate: entry => prey.ContainsKey(key: entry.Species)),
                field: "batchPerZone");
        return batch;
    }

    private static ImmutableArray<Placed> Place(JsonElement root, string field, long left, long right)
    {
        ImmutableArray<Placed> placed = [.. RunDefinitions.Array(parent: root, field: field).EnumerateArray()
                .Select(selector: row => PlaceRow(row: row, left: left, right: right))];
        Require(condition: placed.GroupBy(keySelector: item => (item.Side, Math.Abs(value: item.XSubunits)))
                .All(predicate: group => group.Count() == 1), field: field + ".x");
        return placed;
    }

    private static Placed PlaceRow(JsonElement row, long left, long right)
    {
        Side side = ReadSide(row: row);
        long x = Subunits(parent: row, field: "x", minimum: -10000, maximum: 10000);
        Require(condition: x > left && x < right, field: "x");
        Require(condition: side is Side.Left ? x < 0 : x > 0, field: "side");
        return new Placed(id: Text(parent: row, field: "id"), side: side, xSubunits: x, row: row);
    }

    private static Side ReadSide(JsonElement row)
    {
        return Text(parent: row, field: "side") switch
        {
            "left" => Side.Left,
            "right" => Side.Right,
            _ => throw Invalid(field: "side"),
        };
    }

    private static int Rank(ImmutableArray<Placed> group, Placed item)
    {
        return 1 + group.Count(predicate: other => other.Side == item.Side
                && Math.Abs(value: other.XSubunits) < Math.Abs(value: item.XSubunits));
    }

    private static Portal ReadPortal(Placed placed, int ordinal)
    {
        JsonElement row = placed.Row;
        Require(condition: Integer(parent: row, field: "sourceIndex", minimum: 1, maximum: 100) == ordinal,
                field: "sourceIndex");
        JsonElement blocker = Field(parent: row, field: "blocker");
        Require(condition: ReadOutfit(parent: blocker, field: "blocks").SequenceEqual(second: ["survivor"],
                comparer: StringComparer.Ordinal), field: "blocks");
        Require(condition: ReadOutfit(parent: blocker, field: "passes").SequenceEqual(second: ["zombie"],
                comparer: StringComparer.Ordinal), field: "passes");
        RequireFlag(parent: blocker, field: "extendsAllJumpHeights", expected: true);
        return new Portal(id: placed.Id, side: placed.Side, ordinal: ordinal, xSubunits: placed.XSubunits,
                blocker: ReadRect(value: Field(parent: blocker, field: "rect"), field: "rect"),
                interactionRadiusSubunits: Subunits(parent: row, field: "interactionRadius", minimum: 1,
                        maximum: 1000));
    }

    private static Site ReadSite(Placed placed, int ordinal, ImmutableArray<Placed> portals,
            ImmutableArray<Placed> clearings)
    {
        JsonElement row = placed.Row;
        string? clearing = NullableText(parent: row, field: "clearing");
        Require(condition: clearing is null ? ordinal == 1 : clearings.Any(predicate: candidate =>
                candidate.Side == placed.Side && StringComparer.Ordinal.Equals(x: candidate.Id, y: clearing)),
                field: "clearing");
        ImmutableArray<string> between = [.. portals.Where(predicate: portal => portal.Side == placed.Side
                && Math.Abs(value: portal.XSubunits) < Math.Abs(value: placed.XSubunits))
                .OrderBy(keySelector: portal => Math.Abs(value: portal.XSubunits))
                .Select(selector: portal => portal.Id)];
        ImmutableArray<string> required = ReadOutfit(parent: row, field: "requiresDestroyedPortals");
        Require(condition: required.SequenceEqual(second: between, comparer: StringComparer.Ordinal),
                field: "requiresDestroyedPortals");
        string? faction = NullableText(parent: row, field: "factionBlocker");
        Require(condition: faction is null or "zombie", field: "factionBlocker");
        return new Site(id: placed.Id, side: placed.Side, ordinal: ordinal, xSubunits: placed.XSubunits,
                clearingId: clearing, requiredDestroyedPortals: required,
                collision: ReadRect(value: Field(parent: row, field: "collisionRect"), field: "collisionRect"),
                blocksZombies: faction is not null,
                interactionRadiusSubunits: Subunits(parent: row, field: "interactionRadius", minimum: 1,
                        maximum: 1000));
    }

    private static Clearing ReadClearing(Placed placed, int ordinal, ImmutableArray<Placed> sites)
    {
        JsonElement row = placed.Row;
        long extent = Subunits(parent: row, field: "extent", minimum: 1, maximum: 1000);
        ImmutableArray<string> unlocks = ReadOutfit(parent: row, field: "unlocks");
        Require(condition: unlocks.Order(comparer: StringComparer.Ordinal).SequenceEqual(second: sites
                .Where(predicate: site => StringComparer.Ordinal.Equals(x: NullableText(parent: site.Row,
                        field: "clearing"), y: placed.Id)).Select(selector: site => site.Id)
                .Order(comparer: StringComparer.Ordinal), comparer: StringComparer.Ordinal), field: "unlocks");
        ImmutableArray<Tree> trees = [.. RunDefinitions.Array(parent: row, field: "trees").EnumerateArray()
                .Select(selector: tree => ReadTree(row: tree, extent: extent))];
        RequireFlag(parent: row, field: "blocksWalking", expected: false);
        RequireFlag(parent: row, field: "foodIndependent", expected: true);
        return new Clearing(id: placed.Id, side: placed.Side, ordinal: ordinal, xSubunits: placed.XSubunits,
                extentSubunits: extent, unlocks: unlocks, trees: trees);
    }

    private static Tree ReadTree(JsonElement row, long extent)
    {
        JsonElement offset = RunDefinitions.Array(parent: row, field: "offset");
        Require(condition: offset.GetArrayLength() == 2, field: "offset");
        long x = checked(ReadInteger(value: offset[0], field: "offset", minimum: -1000, maximum: 1000)
                * RunWorld.SubunitsPerUnit);
        _ = ReadInteger(value: offset[1], field: "offset", minimum: -1000, maximum: 1000);
        Require(condition: Math.Abs(value: x) <= extent, field: "offset");
        return new Tree(offsetSubunits: x, species: Text(parent: row, field: "species"));
    }

    private static PlantSite ReadPlantSite(Placed placed, FoodSettings food)
    {
        JsonElement row = placed.Row;
        string kind = Text(parent: row, field: "kind");
        Plant plant = food.Plants.TryGetValue(key: kind, value: out Plant? found) ? found : throw Invalid(
                field: "kind");
        RequireSame(condition: Integer(parent: row, field: "dawnStock", minimum: 0, maximum: 10000)
                == plant.DawnStock, field: "plants.dawnStock",
                authority: "content/config/food-wildlife.json plants.dawnStock");
        RequireFlag(parent: row, field: "clearingRemoves", expected: false);
        return new PlantSite(id: placed.Id, side: placed.Side, kind: kind, xSubunits: placed.XSubunits,
                interactionRadiusSubunits: Subunits(parent: row, field: "interactionRadius", minimum: 1,
                        maximum: 1000));
    }

    private static Zone ReadZone(JsonElement row, long left, long right, ImmutableArray<Placed> portals,
            WildlifeSettings wildlife)
    {
        Side side = ReadSide(row: row);
        long center = Subunits(parent: row, field: "center", minimum: -10000, maximum: 10000);
        long width = Subunits(parent: row, field: "width", minimum: 1, maximum: 1000);
        long low = checked(2 * center - width);
        long high = checked(2 * center + width);
        Require(condition: low > 2 * left && high < 2 * right, field: "center");
        Require(condition: side is Side.Left ? high < 0 : low > 0, field: "side");
        Require(condition: !portals.Any(predicate: portal => 2 * portal.XSubunits >= low
                && 2 * portal.XSubunits <= high), field: "center");
        JsonElement batch = Field(parent: row, field: "batch");
        RequireSame(condition: batch.ValueKind is JsonValueKind.Object && batch.EnumerateObject().Count()
                == wildlife.Batch.Length && wildlife.Batch.All(predicate: entry => batch.TryGetProperty(
                        propertyName: entry.Species, value: out JsonElement count) && ReadInteger(value: count,
                                field: "batch", minimum: 0, maximum: 100) == entry.Count),
                field: "wildlifeZones.batch", authority: "content/config/food-wildlife.json wildlife.batchPerZone");
        return new Zone(id: Text(parent: row, field: "id"), side: side, centerSubunits: center,
                widthSubunits: width);
    }

    private static void ReadBoundaries(JsonElement root, SurvivorSettings survivors)
    {
        JsonElement boundaries = Field(parent: root, field: "boundaries");
        RequireSame(condition: Integer(parent: boundaries, field: "refugeUnits", minimum: 1, maximum: 1000)
                == survivors.RefugeUnits, field: "boundaries.refugeUnits",
                authority: "content/config/survivors.json refugeDistanceUnits");
        RequireText(parent: boundaries, field: "source", expected: "outermost-completed-living-wall-per-side");
        RequireFlag(parent: boundaries, field: "towerExpands", expected: false);
        RequireFlag(parent: boundaries, field: "oldWallsRemain", expected: true);
        JsonElement rules = Field(parent: root, field: "rules");
        RequireText(parent: rules, field: "activePortal", expected: "uncrossable-survivor-boundary-all-jump-heights");
        RequireText(parent: rules, field: "firstSitePairs", expected: "available-without-clearing");
        RequireText(parent: rules, field: "outerSites",
                expected: "associated-clearing-and-all-intervening-portals-destroyed");
        RequireFlag(parent: rules, field: "clearingCreatesWood", expected: false);
        RequireFlag(parent: rules, field: "clearingRemovesPlants", expected: false);
        RequireFlag(parent: rules, field: "forestBlocksWalking", expected: false);
    }

    private static SubunitRect ReadRect(JsonElement value, string field)
    {
        Require(condition: value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 4, field: field);
        return new SubunitRect(
                x: checked(ReadInteger(value: value[0], field: field, minimum: -10000, maximum: 10000)
                        * RunWorld.SubunitsPerUnit),
                y: checked(ReadInteger(value: value[1], field: field, minimum: -10000, maximum: 10000)
                        * RunWorld.SubunitsPerUnit),
                width: checked(ReadInteger(value: value[2], field: field, minimum: 1, maximum: 10000)
                        * RunWorld.SubunitsPerUnit),
                height: checked(ReadInteger(value: value[3], field: field, minimum: 1, maximum: 10000)
                        * RunWorld.SubunitsPerUnit));
    }

    private static long Subunits(JsonElement parent, string field, int minimum, int maximum)
    {
        return checked(Integer(parent: parent, field: field, minimum: minimum, maximum: maximum)
                * RunWorld.SubunitsPerUnit);
    }

    /// <summary>The map side of a site, measured from the main building at x = 0.</summary>
    internal enum Side
    {
        /// <summary>Negative x.</summary>
        Left,

        /// <summary>Positive x.</summary>
        Right,
    }

    /// <summary>A rectangle in subunits relative to its owner's position.</summary>
    [StructLayout(layoutKind: LayoutKind.Auto)]
    internal readonly record struct SubunitRect
    {
        internal SubunitRect(long x, long y, long width, long height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        internal long X { get; }
        internal long Y { get; }
        internal long Width { get; }
        internal long Height { get; }
    }

    /// <summary>DT-08 sale prices, NPC consumption, plant kinds and gathering time.</summary>
    internal sealed record FoodSettings
    {
        internal FoodSettings(ImmutableDictionary<string, int> salePrices, int npcReserveItems,
                decimal npcHealthThreshold, decimal npcStaminaThreshold, decimal npcCooldownMilliseconds,
                ImmutableDictionary<string, Plant> plants, decimal gatherMillisecondsPerItem)
        {
            SalePrices = salePrices;
            NpcReserveItems = npcReserveItems;
            NpcHealthThreshold = npcHealthThreshold;
            NpcStaminaThreshold = npcStaminaThreshold;
            NpcCooldownMilliseconds = npcCooldownMilliseconds;
            Plants = plants;
            GatherMillisecondsPerItem = gatherMillisecondsPerItem;
        }

        internal ImmutableDictionary<string, int> SalePrices { get; }
        internal int NpcReserveItems { get; }
        internal decimal NpcHealthThreshold { get; }
        internal decimal NpcStaminaThreshold { get; }
        internal decimal NpcCooldownMilliseconds { get; }
        internal ImmutableDictionary<string, Plant> Plants { get; }
        internal decimal GatherMillisecondsPerItem { get; }
    }

    /// <summary>A plant kind, the food it yields and its stock after each dawn refill.</summary>
    internal sealed record Plant
    {
        internal Plant(string id, string itemId, int dawnStock)
        {
            Id = id;
            ItemId = itemId;
            DawnStock = dawnStock;
        }

        internal string Id { get; }
        internal string ItemId { get; }
        internal int DawnStock { get; }
    }

    /// <summary>DT-08 wildlife: the per-zone dawn batch, prey, danger and hunting ranges and meat item.</summary>
    internal sealed record WildlifeSettings
    {
        internal WildlifeSettings(ImmutableArray<SpeciesCount> batch, ImmutableDictionary<string, Prey> prey,
                long dangerDistanceSubunits, long hunterBeyondBorderSubunits, string meatItemId)
        {
            Batch = batch;
            Prey = prey;
            DangerDistanceSubunits = dangerDistanceSubunits;
            HunterBeyondBorderSubunits = hunterBeyondBorderSubunits;
            MeatItemId = meatItemId;
        }

        internal ImmutableArray<SpeciesCount> Batch { get; }
        internal ImmutableDictionary<string, Prey> Prey { get; }
        internal long DangerDistanceSubunits { get; }
        internal long HunterBeyondBorderSubunits { get; }
        internal string MeatItemId { get; }
    }

    /// <summary>The number of one prey species introduced in each zone at dawn.</summary>
    internal sealed record SpeciesCount
    {
        internal SpeciesCount(string species, int count)
        {
            Species = species;
            Count = count;
        }

        internal string Species { get; }
        internal int Count { get; }
    }

    /// <summary>One prey species with its health, flee speed and meat yield.</summary>
    internal sealed record Prey
    {
        internal Prey(string id, decimal health, decimal fleeSpeedUnitsPerSecond, int meat)
        {
            Id = id;
            Health = health;
            FleeSpeedUnitsPerSecond = fleeSpeedUnitsPerSecond;
            Meat = meat;
        }

        internal string Id { get; }
        internal decimal Health { get; }
        internal decimal FleeSpeedUnitsPerSecond { get; }
        internal int Meat { get; }
    }

    /// <summary>The DT-09 camp map: edges, portals, wall and tower sites, clearings, plants and zones.</summary>
    internal sealed record SiteMap
    {
        internal SiteMap(long leftEdgeSubunits, long rightEdgeSubunits, ImmutableArray<Portal> portals,
                ImmutableArray<Site> walls, ImmutableArray<Site> towers, ImmutableArray<Clearing> clearings,
                ImmutableArray<PlantSite> plants, ImmutableArray<Zone> wildlifeZones)
        {
            LeftEdgeSubunits = leftEdgeSubunits;
            RightEdgeSubunits = rightEdgeSubunits;
            Portals = portals;
            Walls = walls;
            Towers = towers;
            Clearings = clearings;
            Plants = plants;
            WildlifeZones = wildlifeZones;
        }

        internal long LeftEdgeSubunits { get; }
        internal long RightEdgeSubunits { get; }
        internal ImmutableArray<Portal> Portals { get; }
        internal ImmutableArray<Site> Walls { get; }
        internal ImmutableArray<Site> Towers { get; }
        internal ImmutableArray<Clearing> Clearings { get; }
        internal ImmutableArray<PlantSite> Plants { get; }
        internal ImmutableArray<Zone> WildlifeZones { get; }
    }

    /// <summary>A portal with its rank from the main building on its side and its survivor blocker.</summary>
    internal sealed record Portal
    {
        internal Portal(string id, Side side, int ordinal, long xSubunits, SubunitRect blocker,
                long interactionRadiusSubunits)
        {
            Id = id;
            Side = side;
            Ordinal = ordinal;
            XSubunits = xSubunits;
            Blocker = blocker;
            InteractionRadiusSubunits = interactionRadiusSubunits;
        }

        internal string Id { get; }
        internal Side Side { get; }
        internal int Ordinal { get; }
        internal long XSubunits { get; }
        internal SubunitRect Blocker { get; }
        internal long InteractionRadiusSubunits { get; }
    }

    /// <summary>A wall or tower site with its clearing and the portals that must be destroyed first.</summary>
    internal sealed record Site
    {
        internal Site(string id, Side side, int ordinal, long xSubunits, string? clearingId,
                ImmutableArray<string> requiredDestroyedPortals, SubunitRect collision, bool blocksZombies,
                long interactionRadiusSubunits)
        {
            Id = id;
            Side = side;
            Ordinal = ordinal;
            XSubunits = xSubunits;
            ClearingId = clearingId;
            RequiredDestroyedPortals = requiredDestroyedPortals;
            Collision = collision;
            BlocksZombies = blocksZombies;
            InteractionRadiusSubunits = interactionRadiusSubunits;
        }

        internal string Id { get; }
        internal Side Side { get; }
        internal int Ordinal { get; }
        internal long XSubunits { get; }
        internal string? ClearingId { get; }
        internal ImmutableArray<string> RequiredDestroyedPortals { get; }
        internal SubunitRect Collision { get; }
        internal bool BlocksZombies { get; }
        internal long InteractionRadiusSubunits { get; }
    }

    /// <summary>A forest clearing with the sites it unlocks and its trees.</summary>
    internal sealed record Clearing
    {
        internal Clearing(string id, Side side, int ordinal, long xSubunits, long extentSubunits,
                ImmutableArray<string> unlocks, ImmutableArray<Tree> trees)
        {
            Id = id;
            Side = side;
            Ordinal = ordinal;
            XSubunits = xSubunits;
            ExtentSubunits = extentSubunits;
            Unlocks = unlocks;
            Trees = trees;
        }

        internal string Id { get; }
        internal Side Side { get; }
        internal int Ordinal { get; }
        internal long XSubunits { get; }
        internal long ExtentSubunits { get; }
        internal ImmutableArray<string> Unlocks { get; }
        internal ImmutableArray<Tree> Trees { get; }
    }

    /// <summary>One clearing tree with its horizontal offset from the clearing centre.</summary>
    internal sealed record Tree
    {
        internal Tree(long offsetSubunits, string species)
        {
            OffsetSubunits = offsetSubunits;
            Species = species;
        }

        internal long OffsetSubunits { get; }
        internal string Species { get; }
    }

    /// <summary>A placed food plant of one DT-08 kind.</summary>
    internal sealed record PlantSite
    {
        internal PlantSite(string id, Side side, string kind, long xSubunits, long interactionRadiusSubunits)
        {
            Id = id;
            Side = side;
            Kind = kind;
            XSubunits = xSubunits;
            InteractionRadiusSubunits = interactionRadiusSubunits;
        }

        internal string Id { get; }
        internal Side Side { get; }
        internal string Kind { get; }
        internal long XSubunits { get; }
        internal long InteractionRadiusSubunits { get; }
    }

    /// <summary>A wildlife zone, the closed interval of its centre plus or minus half its width.</summary>
    internal sealed record Zone
    {
        internal Zone(string id, Side side, long centerSubunits, long widthSubunits)
        {
            Id = id;
            Side = side;
            CenterSubunits = centerSubunits;
            WidthSubunits = widthSubunits;
        }

        internal string Id { get; }
        internal Side Side { get; }
        internal long CenterSubunits { get; }
        internal long WidthSubunits { get; }
    }

    [StructLayout(layoutKind: LayoutKind.Auto)]
    private readonly record struct Placed
    {
        internal Placed(string id, Side side, long xSubunits, JsonElement row)
        {
            Id = id;
            Side = side;
            XSubunits = xSubunits;
            Row = row;
        }

        internal string Id { get; }
        internal Side Side { get; }
        internal long XSubunits { get; }
        internal JsonElement Row { get; }
    }
}

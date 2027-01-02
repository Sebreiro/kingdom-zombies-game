using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.FieldRules;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads every DT-08 section (food sale, NPC consumption, plants, gathering and wildlife) and the Phase 7 parts of
/// the DT-09 camp map. DT-08 is the authority for plant stock and the wildlife batch, which DT-09 must match.
/// </summary>
internal static class CampWorldReader
{
    internal static FoodSettings ReadFood(JsonElement root, ImmutableDictionary<string, ItemDefinition> items)
    {
        ImmutableDictionary<string, int>.Builder prices = ImmutableDictionary.CreateBuilder<string, int>(
                keyComparer: StringComparer.Ordinal);
        foreach ((string id, JsonElement row) in IndexById(rows: JsonFields.Array(parent: root, field: "food"),
                field: "itemRef"))
        {
            Require(condition: items.TryGetValue(key: id, value: out ItemDefinition? item) && item.IsFood,
                    field: "itemRef", place: Field(parent: row, field: "itemRef"), cause: FaultCause.Unknown);
            prices.Add(key: id, value: Integer(parent: row, field: "salePrice", minimum: 1, maximum: 10000));
        }

        JsonElement consumption = Field(parent: root, field: "consumption");
        decimal health = Fraction(parent: consumption, field: "healthThresholdFraction");
        decimal stamina = Fraction(parent: consumption, field: "staminaThresholdFraction");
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
                plants: ReadPlants(rows: JsonFields.Array(parent: root, field: "plants"), items: items),
                gatherMillisecondsPerItem: Milliseconds(root: gathering, name: "secondsPerItem", minimum: 0.001m));
    }

    internal static WildlifeSettings ReadWildlife(JsonElement root, FoodSettings food, OpeningSettings opening)
    {
        JsonElement wildlife = Field(parent: root, field: "wildlife");
        RequireSame(condition: Integer(parent: wildlife, field: "livingCap", minimum: 0, maximum: 10000)
                == opening.LivingWildlifeCap, field: "wildlife.livingCap",
                authority: "content/config/run.json livingWildlifeCap",
                place: Field(parent: wildlife, field: "livingCap"));
        ImmutableDictionary<string, Prey> prey = ReadPrey(rows: JsonFields.Array(parent: wildlife,
                field: "prey"));
        string meat = Text(parent: wildlife, field: "meatItemRef");
        RequireText(parent: wildlife, field: "meatItemRef", expected: "IT-10");
        Require(condition: food.SalePrices.ContainsKey(key: meat), field: "meatItemRef",
                place: Field(parent: wildlife, field: "meatItemRef"),
                cause: FaultCause.Relation(other: Field(parent: root, field: "food")));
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
        JsonElement edges = JsonFields.Array(parent: root, field: "edges");
        Require(condition: edges.GetArrayLength() == 2, field: "edges", place: edges,
                cause: FaultCause.Entries);
        long left = checked(ReadInteger(value: edges[0], field: "edges", minimum: -10000, maximum: -1)
                * RunWorld.SubunitsPerUnit);
        long right = checked(ReadInteger(value: edges[1], field: "edges", minimum: 1, maximum: 10000)
                * RunWorld.SubunitsPerUnit);
        ImmutableArray<Placed> portals = Place(root: root, field: "portals", left: left, right: right);
        ImmutableArray<Placed> walls = Place(root: root, field: "walls", left: left, right: right);
        ImmutableArray<Placed> towers = Place(root: root, field: "towers", left: left, right: right);
        ImmutableArray<Placed> clearings = Place(root: root, field: "clearings", left: left, right: right);
        ImmutableArray<Placed> plants = Place(root: root, field: "plants", left: left, right: right);
        JsonElement zones = JsonFields.Array(parent: root, field: "wildlifeZones");
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        _ = MapIdReader.ReadZones(rows: zones, wildlife: wildlife);
        foreach (JsonElement row in portals.Concat(second: walls).Concat(second: towers).Concat(second: clearings)
                .Concat(second: plants).Select(selector: placed => placed.Row).Concat(second: zones.EnumerateArray()))
        {
            string id = Text(parent: row, field: "id");
            Require(condition: ids.Add(item: id), field: "id." + id, place: Field(parent: row, field: "id"),
                    cause: FaultCause.Twice);
        }

        ReadBoundaries(root: root, survivors: survivors);
        PortalPlaceReader.CheckNames(portals: [.. portals.Select(selector: portal => Field(parent: portal.Row,
                field: "id"))]);
        long reveal = PortalPlaceReader.ReadReveal(root: root);
        ImmutableArray<MapPortal> gates = [.. portals.Select(selector: (portal, index) => ReadPortal(placed: portal,
                index: index, ordinal: Rank(group: portals, item: portal),
                edge: portal.Side is MapSide.Left ? left : right, reveal: reveal))];
        PortalPlaceReader.CheckBlockers(rows: [.. portals.Select(selector: portal => portal.Row)],
                blockers: [.. gates.Select(selector: gate => gate.Blocker)]);
        return new SiteMap(leftEdgeSubunits: left, rightEdgeSubunits: right, portals: gates,
                walls: [.. walls.Select(selector: wall => ReadSite(placed: wall, ordinal: Rank(group: walls,
                        item: wall), portals: portals, clearings: clearings))],
                towers: [.. towers.Select(selector: tower => ReadSite(placed: tower, ordinal: Rank(group: towers,
                        item: tower), portals: portals, clearings: clearings))],
                clearings: [.. clearings.Select(selector: clearing => ReadClearing(placed: clearing,
                        ordinal: Rank(group: clearings, item: clearing), sites: [.. walls, .. towers]))],
                plants: [.. plants.Select(selector: plant => ReadPlantSite(placed: plant, food: food))],
                wildlifeZones: [.. zones.EnumerateArray().Select(selector: zone => ReadZone(row: zone, left: left,
                        right: right, portals: portals, wildlife: wildlife))], revealSubunits: reveal);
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

    private static ImmutableDictionary<string, PlantKind> ReadPlants(JsonElement rows,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        ImmutableDictionary<string, PlantKind>.Builder plants = ImmutableDictionary.CreateBuilder<string, PlantKind>(
                keyComparer: StringComparer.Ordinal);
        foreach ((string id, JsonElement row) in IndexById(rows: rows, field: "plantId"))
        {
            string item = Text(parent: row, field: "itemRef");
            Require(condition: items.TryGetValue(key: item, value: out ItemDefinition? definition) && definition.IsFood,
                    field: "itemRef", place: Field(parent: row, field: "itemRef"), cause: FaultCause.Unknown);
            plants.Add(key: id, value: new PlantKind(id: id, itemId: item,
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
            Require(condition: id is "rabbit" or "deer", field: "preyId." + id,
                    place: Field(parent: row, field: "preyId"), cause: FaultCause.Unknown);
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
        Require(condition: value.ValueKind is JsonValueKind.Object, field: "batchPerZone", place: value,
                cause: FaultCause.Entries);
        ImmutableArray<SpeciesCount> batch = [.. value.EnumerateObject().Select(selector: species =>
                new SpeciesCount(species: species.Name, count: ReadInteger(value: species.Value,
                        field: "batchPerZone", minimum: 0, maximum: 100)))];
        foreach (JsonProperty species in value.EnumerateObject())
        {
            Require(condition: prey.ContainsKey(key: species.Name), field: "batchPerZone", place: species.Value,
                    cause: FaultCause.Unknown);
        }

        return batch;
    }

    private static ImmutableArray<Placed> Place(JsonElement root, string field, long left, long right)
    {
        ImmutableArray<Placed> placed = [.. JsonFields.Array(parent: root, field: field).EnumerateArray()
                .Select(selector: (row, index) => PlaceRow(row: row, id: MapIdReader.Read(row: row, list: field,
                        index: index), left: left, right: right))];
        if (placed.GroupBy(keySelector: item => (item.Side, Math.Abs(value: item.XSubunits)))
                .FirstOrDefault(predicate: group => group.Count() > 1) is { } same)
        {
            throw FieldFault.At(message: field + ".x", value: Field(parent: same.Last().Row, field: "x"),
                    cause: FaultCause.Relation(other: Field(parent: same.First().Row, field: "x")));
        }

        return placed;
    }

    private static Placed PlaceRow(JsonElement row, string id, long left, long right)
    {
        MapSide side = ReadSide(row: row);
        long x = Subunits(parent: row, field: "x", minimum: -10000, maximum: 10000);
        Require(condition: x > left && x < right, field: "x", place: Field(parent: row, field: "x"),
                cause: FaultCause.Relation(other: "edges"));
        Require(condition: side is MapSide.Left ? x < 0 : x > 0, field: "side",
                place: Field(parent: row, field: "side"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "x")));
        return new Placed(id: id, side: side, xSubunits: x, row: row);
    }

    private static MapSide ReadSide(JsonElement row)
    {
        return Text(parent: row, field: "side") switch
        {
            "left" => MapSide.Left,
            "right" => MapSide.Right,
            _ => throw FieldFault.At(message: "side", value: Field(parent: row, field: "side"),
                    cause: FaultCause.Unknown),
        };
    }

    private static int Rank(ImmutableArray<Placed> group, Placed item)
    {
        return 1 + group.Count(predicate: other => other.Side == item.Side
                && Math.Abs(value: other.XSubunits) < Math.Abs(value: item.XSubunits));
    }

    private static MapPortal ReadPortal(Placed placed, int index, int ordinal, long edge, long reveal)
    {
        JsonElement row = placed.Row;
        Require(condition: Integer(parent: row, field: "sourceIndex", minimum: 1, maximum: 100) == ordinal,
                field: "sourceIndex", place: Field(parent: row, field: "sourceIndex"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "x")));
        JsonElement blocker = Field(parent: row, field: "blocker");
        Require(condition: ReadOutfit(parent: blocker, field: "blocks").SequenceEqual(second: ["survivor"],
                comparer: StringComparer.Ordinal), field: "blocks", place: Field(parent: blocker, field: "blocks"),
                cause: FaultCause.Entries);
        Require(condition: ReadOutfit(parent: blocker, field: "passes").SequenceEqual(second: ["zombie"],
                comparer: StringComparer.Ordinal), field: "passes", place: Field(parent: blocker, field: "passes"),
                cause: FaultCause.Entries);
        RequireFlag(parent: blocker, field: "extendsAllJumpHeights", expected: true);
        SubunitRect rect = ReadRect(value: Field(parent: blocker, field: "rect"), field: "rect");
        (long spawnX, SubunitRect hitBox) = PortalPlaceReader.ReadPlace(row: row, index: index, x: placed.XSubunits,
                edge: edge, blocker: rect, reveal: reveal);
        return new MapPortal(id: placed.Id, side: placed.Side, ordinal: ordinal, xSubunits: placed.XSubunits,
                blocker: rect, interactionRadiusSubunits: Subunits(parent: row, field: "interactionRadius", minimum: 1,
                        maximum: 1000), spawnXSubunits: spawnX, hitBox: hitBox);
    }

    private static StructureSite ReadSite(Placed placed, int ordinal, ImmutableArray<Placed> portals,
            ImmutableArray<Placed> clearings)
    {
        JsonElement row = placed.Row;
        string? clearing = NullableText(parent: row, field: "clearing");
        Require(condition: clearing is null ? ordinal == 1 : clearings.Any(predicate: candidate =>
                candidate.Side == placed.Side && StringComparer.Ordinal.Equals(x: candidate.Id, y: clearing)),
                field: "clearing", place: Field(parent: row, field: "clearing"),
                cause: clearing is null ? FaultCause.Empty : FaultCause.Unknown);
        ImmutableArray<string> between = [.. portals.Where(predicate: portal => portal.Side == placed.Side
                && Math.Abs(value: portal.XSubunits) < Math.Abs(value: placed.XSubunits))
                .OrderBy(keySelector: portal => Math.Abs(value: portal.XSubunits))
                .Select(selector: portal => portal.Id)];
        ImmutableArray<string> required = ReadOutfit(parent: row, field: "requiresDestroyedPortals");
        Require(condition: required.SequenceEqual(second: between, comparer: StringComparer.Ordinal),
                field: "requiresDestroyedPortals", place: Field(parent: row, field: "requiresDestroyedPortals"),
                cause: FaultCause.Entries);
        string? faction = NullableText(parent: row, field: "factionBlocker");
        Require(condition: faction is null or "zombie", field: "factionBlocker",
                place: Field(parent: row, field: "factionBlocker"), cause: FaultCause.Unknown);
        return new StructureSite(id: placed.Id, side: placed.Side, ordinal: ordinal, xSubunits: placed.XSubunits,
                clearingId: clearing, requiredDestroyedPortals: required,
                collision: ReadRect(value: Field(parent: row, field: "collisionRect"), field: "collisionRect"),
                blocksZombies: faction is not null,
                interactionRadiusSubunits: Subunits(parent: row, field: "interactionRadius", minimum: 1,
                        maximum: 1000));
    }

    private static MapClearing ReadClearing(Placed placed, int ordinal, ImmutableArray<Placed> sites)
    {
        JsonElement row = placed.Row;
        long extent = Subunits(parent: row, field: "extent", minimum: 1, maximum: 1000);
        ImmutableArray<string> unlocks = ReadOutfit(parent: row, field: "unlocks");
        Require(condition: unlocks.Order(comparer: StringComparer.Ordinal).SequenceEqual(second: sites
                .Where(predicate: site => StringComparer.Ordinal.Equals(x: NullableText(parent: site.Row,
                        field: "clearing"), y: placed.Id)).Select(selector: site => site.Id)
                .Order(comparer: StringComparer.Ordinal), comparer: StringComparer.Ordinal), field: "unlocks",
                place: Field(parent: row, field: "unlocks"), cause: FaultCause.Entries);
        ImmutableArray<ClearingTree> trees = [.. JsonFields.Array(parent: row, field: "trees").EnumerateArray()
                .Select(selector: tree => ReadTree(row: tree, extent: extent,
                        limit: Field(parent: row, field: "extent")))];
        RequireFlag(parent: row, field: "blocksWalking", expected: false);
        RequireFlag(parent: row, field: "foodIndependent", expected: true);
        return new MapClearing(id: placed.Id, side: placed.Side, ordinal: ordinal, xSubunits: placed.XSubunits,
                extentSubunits: extent, unlocks: unlocks, trees: trees);
    }

    /// <summary>
    /// Reads a tree: the middle of its trunk lies inside the clearing, and the wood is at most as wide as the
    /// clearing reaches to one side.
    /// </summary>
    private static ClearingTree ReadTree(JsonElement row, long extent, JsonElement limit)
    {
        JsonElement offset = JsonFields.Array(parent: row, field: "offset");
        Require(condition: offset.GetArrayLength() == 2, field: "offset", place: offset,
                cause: FaultCause.Entries);
        long x = ReadParts(value: offset[0], field: "offset", lowest: -1000);
        JsonElement wide = Field(parent: row, field: "width");
        long width = ReadParts(value: wide, field: "width", lowest: 0.001m);
        _ = ReadInteger(value: offset[1], field: "offset", minimum: -1000, maximum: 1000);
        Require(condition: Math.Abs(value: x) <= extent, field: "offset", place: offset[0],
                cause: FaultCause.Relation(other: limit));
        Require(condition: width > 0 && width <= extent, field: "width", place: wide,
                cause: width > 0 ? FaultCause.Relation(other: limit)
                        : FaultCause.Between(minimum: 0.001m, maximum: 1000));
        return new ClearingTree(offsetSubunits: x, widthSubunits: width, species: Text(parent: row, field: "species"));
    }

    /// <summary>
    /// Reads a distance in u with at most three decimals, so it is a whole number of subunits. The lowest one is only
    /// for the text of a refusal: the caller checks it.
    /// </summary>
    private static long ReadParts(JsonElement value, string field, decimal lowest)
    {
        Require(condition: value.ValueKind is JsonValueKind.Number, field: field, place: value,
                cause: FaultCause.Number);
        Require(condition: value.TryGetDecimal(value: out decimal units) && Math.Abs(value: units) <= 1000,
                field: field, place: value, cause: FaultCause.Between(minimum: lowest, maximum: 1000));
        Require(condition: decimal.IsInteger(value: units * RunWorld.SubunitsPerUnit), field: field, place: value,
                cause: FaultCause.Multiple(step: 0.001m));
        return (long)(units * RunWorld.SubunitsPerUnit);
    }

    private static PlantSite ReadPlantSite(Placed placed, FoodSettings food)
    {
        JsonElement row = placed.Row;
        string kind = Text(parent: row, field: "kind");
        PlantKind plant = food.Plants.TryGetValue(key: kind, value: out PlantKind? found) ? found
                : throw FieldFault.At(message: "kind", value: Field(parent: row, field: "kind"),
                        cause: FaultCause.Unknown);
        RequireSame(condition: Integer(parent: row, field: "dawnStock", minimum: 0, maximum: 10000)
                == plant.DawnStock, field: "plants.dawnStock",
                authority: "content/config/food-wildlife.json plants.dawnStock",
                place: Field(parent: row, field: "dawnStock"));
        RequireFlag(parent: row, field: "clearingRemoves", expected: false);
        return new PlantSite(id: placed.Id, side: placed.Side, kind: kind, xSubunits: placed.XSubunits,
                interactionRadiusSubunits: Subunits(parent: row, field: "interactionRadius", minimum: 1,
                        maximum: 1000));
    }

    private static WildlifeZone ReadZone(JsonElement row, long left, long right, ImmutableArray<Placed> portals,
            WildlifeSettings wildlife)
    {
        MapSide side = ReadSide(row: row);
        long center = Subunits(parent: row, field: "center", minimum: -10000, maximum: 10000);
        long width = Subunits(parent: row, field: "width", minimum: 1, maximum: 1000);
        long low = checked(2 * center - width);
        long high = checked(2 * center + width);
        JsonElement middle = Field(parent: row, field: "center");
        Require(condition: low > 2 * left && high < 2 * right, field: "center", place: middle,
                cause: FaultCause.Relation(other: "edges"));
        Require(condition: side is MapSide.Left ? high < 0 : low > 0, field: "side",
                place: Field(parent: row, field: "side"), cause: FaultCause.Relation(other: middle));
        foreach (Placed portal in portals)
        {
            Require(condition: 2 * portal.XSubunits < low || 2 * portal.XSubunits > high, field: "center",
                    place: middle, cause: FaultCause.Relation(other: Field(parent: portal.Row, field: "x")));
        }

        const string Batch = "wildlifeZones.batch";
        const string Authority = "content/config/food-wildlife.json wildlife.batchPerZone";
        JsonElement batch = Field(parent: row, field: "batch");
        RequireSame(condition: batch.ValueKind is JsonValueKind.Object && batch.EnumerateObject().Count()
                == wildlife.Batch.Length, field: Batch, authority: Authority, place: batch);
        foreach (SpeciesCount entry in wildlife.Batch)
        {
            bool stands = batch.TryGetProperty(propertyName: entry.Species, value: out JsonElement count);
            RequireSame(condition: stands && ReadInteger(value: count, field: "batch", minimum: 0, maximum: 100)
                    == entry.Count, field: Batch, authority: Authority, place: stands ? count : batch);
        }

        return new WildlifeZone(id: Text(parent: row, field: "id"), side: side, centerSubunits: center,
                widthSubunits: width);
    }

    private static void ReadBoundaries(JsonElement root, SurvivorSettings survivors)
    {
        JsonElement boundaries = Field(parent: root, field: "boundaries");
        RequireSame(condition: Integer(parent: boundaries, field: "refugeUnits", minimum: 1, maximum: 1000)
                == survivors.RefugeUnits, field: "boundaries.refugeUnits",
                authority: "content/config/survivors.json refugeDistanceUnits",
                place: Field(parent: boundaries, field: "refugeUnits"));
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
        Require(condition: value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 4, field: field,
                place: value, cause: FaultCause.Entries);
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

    [StructLayout(layoutKind: LayoutKind.Auto)]
    private readonly record struct Placed
    {
        internal Placed(string id, MapSide side, long xSubunits, JsonElement row)
        {
            Id = id;
            Side = side;
            XSubunits = xSubunits;
            Row = row;
        }

        internal string Id { get; }
        internal MapSide Side { get; }
        internal long XSubunits { get; }
        internal JsonElement Row { get; }
    }
}

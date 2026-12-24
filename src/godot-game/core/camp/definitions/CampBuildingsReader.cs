using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads buildings.json: the sites and levels of the barracks, the sawmill and the workshop. The read is strict:
/// an unknown member is refused in every object, and each value is checked against its bounds, the first walls
/// and the repair rule of structures.json. CampBuildingRulesReader reads the rule blocks; it gets the wood store of
/// the first workshop level, which no recipe may exceed. A refusal names the block, the row and the key.
/// </summary>
internal static class CampBuildingsReader
{
    /// <summary>The highest number of places, wood or products that one level of a building may have.</summary>
    internal const int MaximumStore = 10000;

    internal static BuildingSettings ReadBuildings(JsonElement root,
            ImmutableDictionary<string, ItemDefinition> items, RunCombatDefinitions combat, SiteMap sites,
            StructureSettings structures)
    {
        RequireMembers(value: root, field: "buildings", allowed: _rootMembers);
        JsonElement siteRows = JsonFields.Array(parent: root, field: "sites");
        Require(condition: siteRows.GetArrayLength() == _kinds.Length, field: "sites");
        JsonElement tierRows = JsonFields.Array(parent: root, field: "tiers");
        Require(condition: tierRows.GetArrayLength() == _kinds.Sum(selector: kind => kind.Levels), field: "tiers");
        ImmutableDictionary<string, StructureKind>.Builder siteKinds =
                ImmutableDictionary.CreateBuilder<string, StructureKind>(keyComparer: StringComparer.Ordinal);
        ImmutableArray<StructureSite> placed = Scoped(scope: "sites",
                read: () => ReadSites(rows: siteRows, map: sites, kinds: siteKinds));
        ImmutableDictionary<string, BuildingCapacity>.Builder capacities =
                ImmutableDictionary.CreateBuilder<string, BuildingCapacity>(keyComparer: StringComparer.Ordinal);
        ImmutableArray<StructureTier> tiers = Scoped(scope: "tiers",
                read: () => ReadTiers(rows: tierRows, structures: structures, capacities: capacities));
        (decimal sawMilliseconds, int sawCarry) = CampBuildingRulesReader.ReadSawmill(root: root);
        (int queueLimit, int woodPerTrip, ImmutableArray<WorkshopRecipe> recipes) =
                CampBuildingRulesReader.ReadWorkshop(root: root, items: items,
                        woodStore: capacities["workshop-1"].WoodStore);
        return new BuildingSettings(sites: placed, siteKinds: siteKinds.ToImmutable(), tiers: tiers,
                capacities: capacities.ToImmutable(), sawMillisecondsPerWood: sawMilliseconds,
                sawCarryPerTrip: sawCarry, queueLimit: queueLimit, workshopWoodPerTrip: woodPerTrip,
                recipes: recipes, alarm: CampBuildingRulesReader.ReadAlarm(root: root, combat: combat),
                foraging: CampBuildingRulesReader.ReadForaging(root: root, items: items),
                presentation: CampBuildingRulesReader.ReadPresentation(root: root));
    }

    /// <summary>
    /// Refuses a value that is not an object and an object with a member that is not in the list. The helper
    /// that reads a member refuses a missing one, so the reader must read every allowed member.
    /// </summary>
    internal static void RequireMembers(JsonElement value, string field, ImmutableArray<string> allowed)
    {
        Require(condition: value.ValueKind is JsonValueKind.Object, field: field);
        foreach (JsonProperty member in value.EnumerateObject())
        {
            Require(condition: allowed.Contains(value: member.Name, comparer: StringComparer.Ordinal),
                    field: field + "." + member.Name);
        }
    }

    /// <summary>Runs one read and puts the scope and a dot before the message of a refusal.</summary>
    internal static T Scoped<T>(string scope, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException(message: scope + "." + error.Message, innerException: error);
        }
    }

    private const int MaximumPrice = 100000;
    private const int MaximumWorkers = 100;
    private static readonly ImmutableArray<string> _rootMembers =
    [
        "id", "version", "sites", "tiers", "sawmill", "workshop", "alarm", "foraging", "presentation",
    ];
    private static readonly ImmutableArray<string> _siteMembers = ["id", "kind", "side", "x", "interactionRadius"];
    private static readonly ImmutableArray<string> _tierMembers =
    [
        "structureId", "kind", "tier", "maximumHealth", "price", "workerSeconds", "rebuildPrice",
        "rebuildWorkerSeconds", "fullValuation", "repairFee", "requiredCompletedMainTier", "previousTier",
    ];
    private static readonly ImmutableArray<KindRow> _kinds =
    [
        new(name: "barracks", kind: StructureKind.Barracks, levels: 3, capacity: ["places"]),
        new(name: "sawmill", kind: StructureKind.Sawmill, levels: 3, capacity: ["workers", "woodStore"]),
        new(name: "workshop", kind: StructureKind.Workshop, levels: 1,
                capacity: ["workers", "woodStore", "productStore"]),
    ];

    private static ImmutableArray<StructureSite> ReadSites(JsonElement rows, SiteMap map,
            ImmutableDictionary<string, StructureKind>.Builder kinds)
    {
        ImmutableArray<StructureSite>.Builder placed = ImmutableArray.CreateBuilder<StructureSite>();
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string id = Text(parent: row, field: "id");
            RequireMembers(value: row, field: id, allowed: _siteMembers);
            KindRow kind = Scoped(scope: id, read: () => ReadSiteKind(row: row));
            Require(condition: !kinds.ContainsValue(value: kind.Kind) && kinds.TryAdd(key: id, value: kind.Kind),
                    field: id + ".kind");
            placed.Add(item: Scoped(scope: id, read: () => ReadSite(row: row, id: id, kind: kind, map: map)));
        }

        return placed.ToImmutable();
    }

    private static KindRow ReadSiteKind(JsonElement row)
    {
        string name = Text(parent: row, field: "kind");
        return _kinds.FirstOrDefault(predicate: kind => StringComparer.Ordinal.Equals(x: kind.Name, y: name))
                ?? throw Invalid(field: "kind");
    }

    private static StructureSite ReadSite(JsonElement row, string id, KindRow kind, SiteMap map)
    {
        string sideName = Text(parent: row, field: "side");
        Require(condition: sideName is "left" or "right", field: "side");
        MapSide side = sideName is "left" ? MapSide.Left : MapSide.Right;
        decimal x = Number(parent: row, field: "x", minimum: -1000, maximum: 1000) * RunWorld.SubunitsPerUnit;
        Require(condition: x != 0 && x == decimal.Truncate(d: x), field: "x");
        Require(condition: (x < 0) == (side is MapSide.Left), field: "side");
        long position = (long)x;
        long firstWall = map.Walls.Where(predicate: wall => wall.Side == side && wall.Ordinal == 1)
                .Select(selector: wall => Math.Abs(value: wall.XSubunits)).FirstOrDefault();
        Require(condition: Math.Abs(value: position) < firstWall, field: "x");
        Require(condition: StringComparer.Ordinal.Equals(x: id, y: sideName + "." + kind.Name + ".1"), field: "id");
        return new StructureSite(id: id, side: side, ordinal: 1, xSubunits: position, clearingId: null,
                requiredDestroyedPortals: [], collision: new SubunitRect(x: 0, y: 0, width: 0, height: 0),
                blocksZombies: false, interactionRadiusSubunits: Subunits(parent: row, field: "interactionRadius",
                        minimum: 1, maximum: 1000));
    }

    private static ImmutableArray<StructureTier> ReadTiers(JsonElement rows, StructureSettings structures,
            ImmutableDictionary<string, BuildingCapacity>.Builder capacities)
    {
        Dictionary<string, JsonElement> indexed = IndexById(rows: rows, field: "structureId");
        var typed = new Dictionary<string, StructureTier>(comparer: StringComparer.Ordinal);
        foreach (KindRow kind in _kinds)
        {
            StructureTier? previous = null;
            BuildingCapacity? before = null;
            for (int level = 1; level <= kind.Levels; level++)
            {
                string id = kind.Name + "-" + level.ToString(provider: CultureInfo.InvariantCulture);
                JsonElement row = FieldFrom(rows: indexed, id: id);
                RequireMembers(value: row, field: id, allowed: _tierMembers.AddRange(items: kind.Capacity));
                StructureTier? lower = previous;
                BuildingCapacity? smaller = before;
                int number = level;
                previous = Scoped(scope: id, read: () => ReadLevel(row: row, id: id, kind: kind, level: number,
                        previous: lower, structures: structures));
                before = Scoped(scope: id, read: () => ReadCapacity(row: row, kind: kind, before: smaller));
                typed.Add(key: id, value: previous);
                capacities.Add(key: id, value: before);
            }
        }

        return [.. rows.EnumerateArray().Select(selector: row => typed[Text(parent: row, field: "structureId")])];
    }

    private static StructureTier ReadLevel(JsonElement row, string id, KindRow kind, int level,
            StructureTier? previous, StructureSettings structures)
    {
        RequireText(parent: row, field: "kind", expected: kind.Name);
        _ = Integer(parent: row, field: "tier", minimum: level, maximum: level);
        Require(condition: StringComparer.Ordinal.Equals(x: NullableText(parent: row, field: "previousTier"),
                y: previous?.Id), field: "previousTier");
        int required = Integer(parent: row, field: "requiredCompletedMainTier", minimum: level, maximum: level);
        decimal health = Number(parent: row, field: "maximumHealth", minimum: 0.001m, maximum: 100000);
        Require(condition: previous is null || health > previous.MaximumHealth, field: "maximumHealth");
        int price = Integer(parent: row, field: "price", minimum: 1, maximum: MaximumPrice);
        decimal work = Milliseconds(root: row, name: "workerSeconds", minimum: 0.001m);
        int valuation = Integer(parent: row, field: "fullValuation", minimum: 1, maximum: MaximumPrice);
        Require(condition: valuation == price, field: "fullValuation");
        int rebuildPrice = Integer(parent: row, field: "rebuildPrice", minimum: 1, maximum: MaximumPrice);
        Require(condition: rebuildPrice == valuation, field: "rebuildPrice");
        decimal rebuildWork = Milliseconds(root: row, name: "rebuildWorkerSeconds", minimum: 0.001m);
        Require(condition: rebuildWork == work, field: "rebuildWorkerSeconds");
        int fee = Integer(parent: row, field: "repairFee", minimum: 1, maximum: MaximumPrice);
        RequireSame(condition: fee == Math.Max(val1: structures.MinimumRepairFee, val2: (int)Math.Ceiling(
                d: structures.RepairFraction * valuation)), field: "repairFee",
                authority: "content/config/structures.json repair");
        return new StructureTier(id: id, kind: kind.Kind, tier: level, maximumHealth: health, price: price,
                workerMilliseconds: work, rebuildPrice: rebuildPrice, rebuildWorkerMilliseconds: rebuildWork,
                fullValuation: valuation, repairFee: fee, requiredCompletedMainTier: required,
                previousTierId: previous?.Id, socketIds: [], guardProfileId: null);
    }

    private static BuildingCapacity ReadCapacity(JsonElement row, KindRow kind, BuildingCapacity? before)
    {
        return new BuildingCapacity(
                places: Capacity(row: row, kind: kind, field: "places", above: before?.Places ?? 0,
                        maximum: MaximumStore),
                workers: Capacity(row: row, kind: kind, field: "workers", above: before?.Workers ?? 0,
                        maximum: MaximumWorkers),
                woodStore: Capacity(row: row, kind: kind, field: "woodStore", above: before?.WoodStore ?? 0,
                        maximum: MaximumStore),
                productStore: Capacity(row: row, kind: kind, field: "productStore",
                        above: before?.ProductStore ?? 0, maximum: MaximumStore));
    }

    private static int Capacity(JsonElement row, KindRow kind, string field, int above, int maximum)
    {
        return kind.Capacity.Contains(value: field, comparer: StringComparer.Ordinal)
                ? Integer(parent: row, field: field, minimum: above + 1, maximum: maximum) : 0;
    }

    private sealed record KindRow
    {
        internal KindRow(string name, StructureKind kind, int levels, ImmutableArray<string> capacity)
        {
            Name = name;
            Kind = kind;
            Levels = levels;
            Capacity = capacity;
        }

        internal string Name { get; }
        internal StructureKind Kind { get; }
        internal int Levels { get; }
        internal ImmutableArray<string> Capacity { get; }
    }
}

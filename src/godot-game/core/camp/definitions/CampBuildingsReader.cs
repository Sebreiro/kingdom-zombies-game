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
using static KingdomZombies.Core.Content.FieldRules;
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
        Require(condition: siteRows.GetArrayLength() == _kinds.Length, field: "sites", place: siteRows,
                cause: FaultCause.Entries);
        JsonElement tierRows = JsonFields.Array(parent: root, field: "tiers");
        Require(condition: tierRows.GetArrayLength() == _kinds.Sum(selector: kind => kind.Levels), field: "tiers",
                place: tierRows, cause: FaultCause.Entries);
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
        Require(condition: value.ValueKind is JsonValueKind.Object, field: field, place: value,
                cause: FaultCause.Entries);
        foreach (JsonProperty member in value.EnumerateObject())
        {
            Require(condition: allowed.Contains(value: member.Name, comparer: StringComparer.Ordinal),
                    field: field + "." + member.Name, place: member.Value, cause: FaultCause.Unknown);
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

    private static readonly ImmutableArray<string> _tierIds = [.. _kinds.SelectMany(selector: kind => Enumerable.Range(
            start: 1, count: kind.Levels).Select(selector: level => kind.Name + "-" + level.ToString(
                    provider: CultureInfo.InvariantCulture)))];

    private static ImmutableArray<StructureSite> ReadSites(JsonElement rows, SiteMap map,
            ImmutableDictionary<string, StructureKind>.Builder kinds)
    {
        ImmutableArray<StructureSite>.Builder placed = ImmutableArray.CreateBuilder<StructureSite>();
        foreach (JsonElement row in rows.EnumerateArray())
        {
            string id = Text(parent: row, field: "id");
            RequireMembers(value: row, field: id, allowed: _siteMembers);
            KindRow kind = Scoped(scope: id, read: () => ReadSiteKind(row: row));
            Require(condition: !kinds.ContainsValue(value: kind.Kind), field: id + ".kind",
                    place: Field(parent: row, field: "kind"), cause: FaultCause.Twice);
            Require(condition: kinds.TryAdd(key: id, value: kind.Kind), field: id + ".kind",
                    place: Field(parent: row, field: "id"), cause: FaultCause.Twice);
            placed.Add(item: Scoped(scope: id, read: () => ReadSite(row: row, id: id, kind: kind, map: map)));
        }

        return placed.ToImmutable();
    }

    private static KindRow ReadSiteKind(JsonElement row)
    {
        string name = Text(parent: row, field: "kind");
        return _kinds.FirstOrDefault(predicate: kind => StringComparer.Ordinal.Equals(x: kind.Name, y: name))
                ?? throw FieldFault.At(message: "kind", value: Field(parent: row, field: "kind"),
                        cause: FaultCause.Unknown);
    }

    private static StructureSite ReadSite(JsonElement row, string id, KindRow kind, SiteMap map)
    {
        string sideName = Text(parent: row, field: "side");
        JsonElement sided = Field(parent: row, field: "side");
        Require(condition: sideName is "left" or "right", field: "side", place: sided, cause: FaultCause.Unknown);
        MapSide side = sideName is "left" ? MapSide.Left : MapSide.Right;
        decimal x = Number(parent: row, field: "x", minimum: -1000, maximum: 1000) * RunWorld.SubunitsPerUnit;
        JsonElement place = Field(parent: row, field: "x");
        Require(condition: x != 0, field: "x", place: place, cause: FaultCause.Relation(other: sided));
        Require(condition: x == decimal.Truncate(d: x), field: "x", place: place,
                cause: FaultCause.Multiple(step: 0.001m));
        Require(condition: (x < 0) == (side is MapSide.Left), field: "side", place: sided,
                cause: FaultCause.Relation(other: place));
        long position = (long)x;
        long firstWall = map.Walls.Where(predicate: wall => wall.Side == side && wall.Ordinal == 1)
                .Select(selector: wall => Math.Abs(value: wall.XSubunits)).FirstOrDefault();
        Require(condition: Math.Abs(value: position) < firstWall, field: "x", place: place,
                cause: FaultCause.Relation(other: "map-sites.json: walls"));
        RequireText(parent: row, field: "id", expected: sideName + "." + kind.Name + ".1");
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
                JsonElement row = FieldFrom(rows: indexed, id: id, list: rows, field: "structureId",
                        known: _tierIds);
                RequireMembers(value: row, field: id, allowed: _tierMembers.AddRange(items: kind.Capacity));
                StructureTier? lower = previous;
                BuildingCapacity? smaller = before;
                JsonElement? below = lower is null ? null : indexed[key: lower.Id];
                int number = level;
                previous = Scoped(scope: id, read: () => ReadLevel(row: row, id: id, kind: kind, level: number,
                        previous: lower, below: below, structures: structures));
                before = Scoped(scope: id, read: () => ReadCapacity(row: row, kind: kind, before: smaller,
                        below: below));
                typed.Add(key: id, value: previous);
                capacities.Add(key: id, value: before);
            }
        }

        return [.. rows.EnumerateArray().Select(selector: row => typed[Text(parent: row, field: "structureId")])];
    }

    private static StructureTier ReadLevel(JsonElement row, string id, KindRow kind, int level,
            StructureTier? previous, JsonElement? below, StructureSettings structures)
    {
        RequireText(parent: row, field: "kind", expected: kind.Name);
        _ = Integer(parent: row, field: "tier", minimum: level, maximum: level);
        Expect(parent: row, field: "previousTier", ("previousTier", previous?.Id));
        int required = Integer(parent: row, field: "requiredCompletedMainTier", minimum: level, maximum: level);
        decimal health = Number(parent: row, field: "maximumHealth", minimum: 0.001m, maximum: 100000);
        if (previous is not null && below is { } smaller)
        {
            Require(condition: health > previous.MaximumHealth, field: "maximumHealth",
                    place: Field(parent: row, field: "maximumHealth"),
                    cause: FaultCause.Relation(other: Field(parent: smaller, field: "maximumHealth")));
        }

        int price = Integer(parent: row, field: "price", minimum: 1, maximum: MaximumPrice);
        decimal work = Milliseconds(root: row, name: "workerSeconds", minimum: 0.001m);
        int valuation = Integer(parent: row, field: "fullValuation", minimum: 1, maximum: MaximumPrice);
        Require(condition: valuation == price, field: "fullValuation",
                place: Field(parent: row, field: "fullValuation"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "price")));
        int rebuildPrice = Integer(parent: row, field: "rebuildPrice", minimum: 1, maximum: MaximumPrice);
        Require(condition: rebuildPrice == valuation, field: "rebuildPrice",
                place: Field(parent: row, field: "rebuildPrice"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "fullValuation")));
        decimal rebuildWork = Milliseconds(root: row, name: "rebuildWorkerSeconds", minimum: 0.001m);
        Require(condition: rebuildWork == work, field: "rebuildWorkerSeconds",
                place: Field(parent: row, field: "rebuildWorkerSeconds"),
                cause: FaultCause.Relation(other: Field(parent: row, field: "workerSeconds")));
        int fee = Integer(parent: row, field: "repairFee", minimum: 1, maximum: MaximumPrice);
        RequireSame(condition: fee == Math.Max(val1: structures.MinimumRepairFee, val2: (int)Math.Ceiling(
                d: structures.RepairFraction * valuation)), field: "repairFee",
                authority: "content/config/structures.json repair",
                place: Field(parent: row, field: "repairFee"));
        return new StructureTier(id: id, kind: kind.Kind, tier: level, maximumHealth: health, price: price,
                workerMilliseconds: work, rebuildPrice: rebuildPrice, rebuildWorkerMilliseconds: rebuildWork,
                fullValuation: valuation, repairFee: fee, requiredCompletedMainTier: required,
                previousTierId: previous?.Id, socketIds: [], guardProfileId: null);
    }

    private static BuildingCapacity ReadCapacity(JsonElement row, KindRow kind, BuildingCapacity? before,
            JsonElement? below)
    {
        return new BuildingCapacity(
                places: Capacity(row: row, kind: kind, field: "places", below: below, above: before?.Places ?? 0,
                        maximum: MaximumStore),
                workers: Capacity(row: row, kind: kind, field: "workers", below: below, above: before?.Workers ?? 0,
                        maximum: MaximumWorkers),
                woodStore: Capacity(row: row, kind: kind, field: "woodStore", below: below,
                        above: before?.WoodStore ?? 0,
                        maximum: MaximumStore),
                productStore: Capacity(row: row, kind: kind, field: "productStore", below: below,
                        above: before?.ProductStore ?? 0, maximum: MaximumStore));
    }

    private static int Capacity(JsonElement row, KindRow kind, string field, JsonElement? below, int above,
            int maximum)
    {
        if (!kind.Capacity.Contains(value: field, comparer: StringComparer.Ordinal))
        {
            return 0;
        }

        if (below is { } smaller)
        {
            NotBelow(value: Field(parent: row, field: field), field: field, limit: above + 1,
                    cause: FaultCause.Relation(other: Field(parent: smaller, field: field)));
        }

        return Integer(parent: row, field: field, minimum: above + 1, maximum: maximum);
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

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Reads one building sample of the camp document: a camp like that of a People sample (<see cref="CampJobSample"/>),
/// the building that the hub shows, and the numbers of that building now. <see cref="CampSiteWire"/> makes the rows of
/// the host from it. Prices, levels of health, work and stores come from the definitions. A sample that no run can have
/// fails with the code of the People samples, its ID and a short reason.
/// </summary>
internal sealed record CampSiteSample
{
    /// <summary>The surface of a building sample in the document.</summary>
    internal const string Surface = "building";
    internal const string Workshop = "workshop";
    internal const string Sawmill = "sawmill";

    internal required CampJobSample Camp { get; init; }

    /// <summary>Gets the kind of the shown building: main, barracks, sawmill or workshop.</summary>
    internal required string Kind { get; init; }

    /// <summary>Gets the health of the shown building now.</summary>
    internal required int Health { get; init; }

    /// <summary>Gets the finished work of its paid order in worker-seconds, or 0 without an order.</summary>
    internal required int Work { get; init; }

    /// <summary>Gets the wood in the sawmill or on the bench of the workshop.</summary>
    internal required int Wood { get; init; }

    /// <summary>Gets the wood in the stash, which the bench of the workshop shows.</summary>
    internal required int StashWood { get; init; }

    /// <summary>Gets the ordered products of the workshop, the next one first.</summary>
    internal required ImmutableArray<string> Queue { get; init; }

    /// <summary>Gets the finished products of the workshop, counted in items.</summary>
    internal required ImmutableArray<(string id, int quantity)> Products { get; init; }

    /// <summary>Gets the products that a workshop makes, in the order of its tiles.</summary>
    internal required ImmutableArray<string> Recipes { get; init; }

    /// <summary>Gets the number of places in the queue of a workshop.</summary>
    internal required int QueueLimit { get; init; }

    /// <summary>Gets the levels of each kind of building, the first one first.</summary>
    internal required ImmutableDictionary<string, ImmutableArray<CampSiteLevel>> Levels { get; init; }

    /// <summary>Gets the ID of the shown building.</summary>
    internal string Id => Building?.Id ?? CampJobSample.MainId;

    /// <summary>Gets the shown building, or null for the main building.</summary>
    internal CampJobBuilding? Building => Camp.Buildings.FirstOrDefault(predicate: building =>
            Same(left: building.Kind, right: Kind));

    /// <summary>Gets the last completed level of the shown building.</summary>
    internal int Tier => Building?.Tier ?? Camp.MainTier;

    /// <summary>Gets the state of the shown building by its word on the wire.</summary>
    internal string State => Building switch
    {
        null or { Standing: true } => "Completed",
        { Ordered: true } => "Frame",
        { Tier: 0 } => "Unbuilt",
        _ => "Destroyed",
    };

    /// <summary>Reads and checks a sample.</summary>
    internal static CampSiteSample Read(JsonElement definitions, JsonElement state)
    {
        JsonElement workshop = Find(rows: definitions.GetProperty(propertyName: "buildings"), id: Workshop);
        JsonElement detail = state.GetProperty(propertyName: "detail");
        var sample = new CampSiteSample
        {
            Camp = CampJobSample.Read(definitions: definitions, state: state),
            Kind = Text(value: state, key: "site"),
            Health = Amount(detail: detail, key: "health"),
            Work = Amount(detail: detail, key: "work"),
            Wood = Amount(detail: detail, key: "wood"),
            StashWood = Amount(detail: detail, key: "stashWood"),
            Queue = [.. Rows(detail: detail, key: "queue").Select(selector: row => row.GetString() ?? "")],
            Products = [.. Rows(detail: detail, key: "products").Select(selector: row => (Text(value: row, key: "id"),
                    Number(value: row, key: "quantity", minimum: 1, maximum: 1000)))],
            Recipes = [.. workshop.GetProperty(propertyName: "recipes").EnumerateArray().Select(selector: row =>
                    row.GetString() ?? "")],
            QueueLimit = Number(value: workshop, key: "queue", minimum: 1, maximum: 100),
            Levels = ReadLevels(definitions: definitions),
        };
        sample.Check(detail: detail);
        return sample;
    }

    /// <summary>Gets the numbers of a level of a kind.</summary>
    internal CampSiteLevel Level(string kind, int tier)
    {
        Need(valid: tier >= 1 && tier <= Top(kind: kind), detail: "level " + kind);
        return Levels[kind][tier - 1];
    }

    /// <summary>Gets the number of levels of a kind, 0 for an unknown one.</summary>
    internal int Top(string kind)
    {
        return Levels.TryGetValue(key: kind, value: out ImmutableArray<CampSiteLevel> levels) ? levels.Length : 0;
    }

    private static int Amount(JsonElement detail, string key)
    {
        return detail.TryGetProperty(propertyName: key, value: out _)
                ? Number(value: detail, key: key, minimum: 0, maximum: 1000000) : 0;
    }

    private static ImmutableArray<JsonElement> Rows(JsonElement detail, string key)
    {
        return detail.TryGetProperty(propertyName: key, value: out JsonElement rows) ? [.. rows.EnumerateArray()] : [];
    }

    /// <summary>Reads the levels of the main building from the structures and the others from the buildings.</summary>
    private static ImmutableDictionary<string, ImmutableArray<CampSiteLevel>> ReadLevels(JsonElement definitions)
    {
        ImmutableArray<CampSiteLevel> main = [.. definitions.GetProperty(propertyName: "structures").EnumerateArray()
                .Where(predicate: row => Same(left: Text(value: row, key: "kind"), right: CampJobSample.MainId))
                .Select(selector: row => new CampSiteLevel
                {
                    Health = Whole(value: row, key: "health"),
                    Price = Whole(value: row, key: "price"),
                    Repair = Whole(value: row, key: "repair"),
                    Work = Whole(value: row, key: "work"),
                    Wood = 0,
                })];
        return definitions.GetProperty(propertyName: "buildings").EnumerateArray().ToImmutableDictionary(
                keySelector: row => Text(value: row, key: "id"), elementSelector: BuildingLevels,
                keyComparer: StringComparer.Ordinal).Add(key: CampJobSample.MainId, value: main);
    }

    private static ImmutableArray<CampSiteLevel> BuildingLevels(JsonElement row)
    {
        int[] health = Numbers(row: row, key: "health"), price = Numbers(row: row, key: "price"),
                repair = Numbers(row: row, key: "repair"), work = Numbers(row: row, key: "work"),
                wood = row.TryGetProperty(propertyName: "wood", value: out _) ? Numbers(row: row, key: "wood")
                        : new int[health.Length];
        Require(condition: price.Length == health.Length && repair.Length == health.Length
                && work.Length == health.Length && wood.Length == health.Length, code: "CAMP_BUILDING_BASELINE");
        return [.. health.Select(selector: (full, index) => new CampSiteLevel
        {
            Health = full,
            Price = price[index],
            Repair = repair[index],
            Work = work[index],
            Wood = wood[index],
        })];
    }

    private static int[] Numbers(JsonElement row, string key)
    {
        return [.. row.GetProperty(propertyName: key).EnumerateArray().Select(selector: number => number.GetInt32())];
    }

    private static int Whole(JsonElement value, string key)
    {
        return Number(value: value, key: key, minimum: 0, maximum: 10000);
    }

    /// <summary>
    /// Checks the shown building: a number only for a member that its kind and its state have, a health that the state
    /// allows, open work, and a bench that the workshop can hold. A first building that nobody hit has a quarter of its
    /// health until it is finished.
    /// </summary>
    private void Check(JsonElement detail)
    {
        Need(valid: Building is not null || Same(left: Kind, right: CampJobSample.MainId), detail: "site " + Kind);
        string state = State;
        bool ordered = state is "Frame" || Building is null && Camp.PendingTier > 0;
        bool standing = state is "Completed";
        string[] members =
        [
            .. standing || ordered ? ["health"] : Array.Empty<string>(),
            .. ordered ? ["work"] : Array.Empty<string>(),
            .. standing && Kind is Sawmill or Workshop ? ["wood"] : Array.Empty<string>(),
            .. standing && Kind is Workshop ? ["queue", "products", "stashWood"] : Array.Empty<string>(),
        ];
        Need(valid: detail.EnumerateObject().Select(selector: member => member.Name).ToHashSet(
                comparer: StringComparer.Ordinal).SetEquals(other: members), detail: "detail");
        if (standing || ordered)
        {
            int full = Level(kind: Kind, tier: Math.Max(val1: 1, val2: Tier)).Health;
            Need(valid: Health >= 1 && (standing ? Health <= full : Health * 4 <= full), detail: "health");
        }

        Need(valid: !ordered || Work < Level(kind: Kind, tier: Building is null ? Camp.PendingTier : 1).Work,
                detail: "work");
        Need(valid: !standing || Wood <= Level(kind: Kind, tier: Tier).Wood, detail: "wood");
        Need(valid: Queue.Length <= QueueLimit && Queue.All(predicate: Made), detail: "queue");
        Need(valid: Products.All(predicate: product => Made(product: product.id)) && Products.Select(
                selector: product => product.id).Distinct(comparer: StringComparer.Ordinal).Count() == Products.Length,
                detail: "products");
    }

    private bool Made(string product)
    {
        return Recipes.Contains(item: product, equalityComparer: StringComparer.Ordinal);
    }

    private void Need(bool valid, string detail)
    {
        if (!valid)
        {
            throw CampJobSample.Fail(id: Camp.Id, detail: detail);
        }
    }
}

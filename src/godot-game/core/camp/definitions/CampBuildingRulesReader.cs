using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Camp.Definitions.CampBuildingsReader;
using static KingdomZombies.Core.Content.FieldRules;
using static KingdomZombies.Core.Content.JsonFields;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// Reads the rule blocks of buildings.json: sawmill, workshop with its recipes, alarm, foraging with its finds,
/// and presentation. Each block is read strictly and each value is checked against its bounds, the known items
/// and the weapon table. A recipe may cost no more wood than the first level of the workshop can store, because
/// nobody could ever make it. A refusal names the block, the row and the key.
/// </summary>
internal static class CampBuildingRulesReader
{
    /// <summary>
    /// The longest list that buildings.json may give and the highest queue limit, so no queue is ever longer.
    /// </summary>
    internal const int MaximumRows = 32;

    /// <summary>The highest amount of one row of buildings.json, for example the items of one recipe.</summary>
    internal const int MaximumAmount = 10000;

    internal static (decimal MillisecondsPerWood, int CarryPerTrip) ReadSawmill(JsonElement root)
    {
        JsonElement block = Field(parent: root, field: "sawmill");
        RequireMembers(value: block, field: "sawmill", allowed: _sawmillMembers);
        return Scoped(scope: "sawmill", read: () => (
                Milliseconds(root: block, name: "secondsPerWood", minimum: 0.001m),
                Integer(parent: block, field: "carryPerTrip", minimum: 1, maximum: MaximumAmount)));
    }

    internal static (int QueueLimit, int WoodPerTrip, ImmutableArray<WorkshopRecipe> Recipes) ReadWorkshop(
            JsonElement root, ImmutableDictionary<string, ItemDefinition> items, int woodStore)
    {
        JsonElement block = Field(parent: root, field: "workshop");
        RequireMembers(value: block, field: "workshop", allowed: _workshopMembers);
        JsonElement store = Field(parent: root, field: "tiers").EnumerateArray().First(predicate: row => Text(
                parent: row, field: "structureId") is "workshop-1").GetProperty(propertyName: "woodStore");
        return Scoped(scope: "workshop", read: () => (
                Integer(parent: block, field: "queueLimit", minimum: 1, maximum: MaximumRows),
                Integer(parent: block, field: "woodPerTrip", minimum: 1, maximum: MaximumAmount),
                ReadRecipes(rows: JsonFields.Array(parent: block, field: "recipes"), items: items,
                        woodStore: woodStore, store: store)));
    }

    internal static AlarmSettings ReadAlarm(JsonElement root, RunCombatDefinitions combat)
    {
        JsonElement block = Field(parent: root, field: "alarm");
        RequireMembers(value: block, field: "alarm", allowed: _alarmMembers);
        return Scoped(scope: "alarm", read: () => ReadAlarmBlock(block: block, combat: combat));
    }

    internal static ForageSettings ReadForaging(JsonElement root, ImmutableDictionary<string, ItemDefinition> items)
    {
        JsonElement block = Field(parent: root, field: "foraging");
        RequireMembers(value: block, field: "foraging", allowed: _foragingMembers);
        return Scoped(scope: "foraging", read: () => ReadForagingBlock(block: block, items: items));
    }

    internal static BuildingPresentation ReadPresentation(JsonElement root)
    {
        JsonElement block = Field(parent: root, field: "presentation");
        RequireMembers(value: block, field: "presentation", allowed: _presentationMembers);
        return Scoped(scope: "presentation", read: () => new BuildingPresentation(
                sawCycleMilliseconds: Integer(parent: block, field: "sawCycleMilliseconds", minimum: 1,
                        maximum: MaximumPresentationMilliseconds),
                workshopSoundMilliseconds: Integer(parent: block, field: "workshopSoundMilliseconds", minimum: 1,
                        maximum: MaximumPresentationMilliseconds)));
    }

    private const int MaximumUnits = 1000;
    private const int MaximumPresentationMilliseconds = 600000;
    private static readonly ImmutableArray<string> _sawmillMembers = ["secondsPerWood", "carryPerTrip"];
    private static readonly ImmutableArray<string> _workshopMembers = ["queueLimit", "woodPerTrip", "recipes"];
    private static readonly ImmutableArray<string> _recipeMembers = ["product", "quantity", "wood", "seconds"];
    private static readonly ImmutableArray<string> _alarmMembers =
    [
        "calmSeconds", "threatRangeUnits", "borrowMelee", "borrowBow", "borrowedArrows",
    ];
    private static readonly ImmutableArray<string> _foragingMembers =
    [
        "searchSeconds", "minimumUnits", "maximumUnits", "nothingWeight", "finds",
    ];
    private static readonly ImmutableArray<string> _findMembers = ["item", "minimum", "maximum", "weight"];
    private static readonly ImmutableArray<string> _presentationMembers =
    [
        "sawCycleMilliseconds", "workshopSoundMilliseconds",
    ];

    private static ImmutableArray<WorkshopRecipe> ReadRecipes(JsonElement rows,
            ImmutableDictionary<string, ItemDefinition> items, int woodStore, JsonElement store)
    {
        Require(condition: rows.GetArrayLength() is >= 1 and <= MaximumRows, field: "recipes", place: rows,
                cause: FaultCause.Entries);
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        return [.. rows.EnumerateArray().Select(selector: row => ReadRecipe(row: row, items: items, seen: seen,
                woodStore: woodStore, store: store))];
    }

    private static WorkshopRecipe ReadRecipe(JsonElement row, ImmutableDictionary<string, ItemDefinition> items,
            HashSet<string> seen, int woodStore, JsonElement store)
    {
        string id = Scoped(scope: "recipes", read: () => Text(parent: row, field: "product"));
        string scope = "recipes." + id;
        RequireMembers(value: row, field: scope, allowed: _recipeMembers);
        CheckItem(items: items, seen: seen, item: Field(parent: row, field: "product"), field: scope + ".product");
        return Scoped(scope: scope, read: () =>
        {
            int quantity = Integer(parent: row, field: "quantity", minimum: 1, maximum: MaximumAmount);
            NotAbove(value: Field(parent: row, field: "wood"), field: "wood", limit: woodStore,
                    cause: FaultCause.Relation(other: store));
            return new WorkshopRecipe(productId: id, quantity: quantity, wood: Integer(parent: row, field: "wood",
                    minimum: 1, maximum: Math.Min(val1: MaximumAmount, val2: woodStore)),
                    milliseconds: Milliseconds(root: row, name: "seconds", minimum: 0.001m));
        });
    }

    /// <summary>Accepts an item that exists and that no earlier row of the list has.</summary>
    private static void CheckItem(ImmutableDictionary<string, ItemDefinition> items, HashSet<string> seen,
            JsonElement item, string field)
    {
        string id = ReadText(value: item, field: field);
        Require(condition: items.ContainsKey(key: id), field: field, place: item, cause: FaultCause.Unknown);
        Require(condition: seen.Add(item: id), field: field, place: item, cause: FaultCause.Twice);
    }

    private static AlarmSettings ReadAlarmBlock(JsonElement block, RunCombatDefinitions combat)
    {
        ImmutableArray<string> melee = ReadOutfit(parent: block, field: "borrowMelee");
        JsonElement list = Field(parent: block, field: "borrowMelee");
        Require(condition: melee.Length is >= 1 and <= MaximumRows, field: "borrowMelee", place: list,
                cause: FaultCause.Entries);
        Names(list: list, field: "borrowMelee", known: item => IsWeapon(combat: combat, item: item, melee: true));
        string bow = Text(parent: block, field: "borrowBow");
        Require(condition: IsWeapon(combat: combat, item: bow, melee: false), field: "borrowBow",
                place: Field(parent: block, field: "borrowBow"), cause: FaultCause.Unknown);
        return new AlarmSettings(
                calmMilliseconds: Milliseconds(root: block, name: "calmSeconds", minimum: 0.001m),
                threatRangeSubunits: Subunits(parent: block, field: "threatRangeUnits", minimum: 1,
                        maximum: MaximumUnits),
                borrowMelee: melee, borrowBow: bow,
                borrowedArrows: Integer(parent: block, field: "borrowedArrows", minimum: 1, maximum: MaximumAmount));
    }

    private static bool IsWeapon(RunCombatDefinitions combat, string item, bool melee)
    {
        return combat.Weapons.TryGetValue(key: item, value: out AttackDefinition? attack)
                && attack.Reach.HasValue == melee;
    }

    private static ForageSettings ReadForagingBlock(JsonElement block,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        long nearest = Subunits(parent: block, field: "minimumUnits", minimum: 1, maximum: MaximumUnits);
        long farthest = Subunits(parent: block, field: "maximumUnits", minimum: 1, maximum: MaximumUnits);
        Require(condition: farthest >= nearest, field: "maximumUnits",
                place: Field(parent: block, field: "maximumUnits"),
                cause: FaultCause.Relation(other: Field(parent: block, field: "minimumUnits")));
        JsonElement rows = JsonFields.Array(parent: block, field: "finds");
        Require(condition: rows.GetArrayLength() is >= 1 and <= MaximumRows, field: "finds", place: rows,
                cause: FaultCause.Entries);
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        return new ForageSettings(
                searchMilliseconds: Milliseconds(root: block, name: "searchSeconds", minimum: 0.001m),
                minimumSubunits: nearest, maximumSubunits: farthest,
                nothingWeight: Integer(parent: block, field: "nothingWeight", minimum: 0, maximum: MaximumAmount),
                finds: [.. rows.EnumerateArray().Select(selector: row => ReadFind(row: row, items: items,
                        seen: seen))]);
    }

    private static ForageFind ReadFind(JsonElement row, ImmutableDictionary<string, ItemDefinition> items,
            HashSet<string> seen)
    {
        string id = Scoped(scope: "finds", read: () => Text(parent: row, field: "item"));
        string scope = "finds." + id;
        RequireMembers(value: row, field: scope, allowed: _findMembers);
        CheckItem(items: items, seen: seen, item: Field(parent: row, field: "item"), field: scope + ".item");
        return Scoped(scope: scope, read: () =>
        {
            int least = Integer(parent: row, field: "minimum", minimum: 1, maximum: MaximumAmount);
            NotBelow(value: Field(parent: row, field: "maximum"), field: "maximum", limit: least,
                    cause: FaultCause.Relation(other: Field(parent: row, field: "minimum")));
            return new ForageFind(itemId: id, minimum: least,
                    maximum: Integer(parent: row, field: "maximum", minimum: least, maximum: MaximumAmount),
                    weight: Integer(parent: row, field: "weight", minimum: 1, maximum: MaximumAmount));
        });
    }
}

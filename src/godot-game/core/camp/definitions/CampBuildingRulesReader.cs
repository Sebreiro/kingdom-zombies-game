using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using static KingdomZombies.Core.Camp.Definitions.CampBuildingsReader;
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
        return Scoped(scope: "workshop", read: () => (
                Integer(parent: block, field: "queueLimit", minimum: 1, maximum: MaximumRows),
                Integer(parent: block, field: "woodPerTrip", minimum: 1, maximum: MaximumAmount),
                ReadRecipes(rows: JsonFields.Array(parent: block, field: "recipes"), items: items,
                        woodStore: woodStore)));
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
            ImmutableDictionary<string, ItemDefinition> items, int woodStore)
    {
        Require(condition: rows.GetArrayLength() is >= 1 and <= MaximumRows, field: "recipes");
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        return [.. rows.EnumerateArray().Select(selector: row => ReadRecipe(row: row, items: items, seen: seen,
                woodStore: woodStore))];
    }

    private static WorkshopRecipe ReadRecipe(JsonElement row, ImmutableDictionary<string, ItemDefinition> items,
            HashSet<string> seen, int woodStore)
    {
        string id = Scoped(scope: "recipes", read: () => Text(parent: row, field: "product"));
        string scope = "recipes." + id;
        RequireMembers(value: row, field: scope, allowed: _recipeMembers);
        Require(condition: items.ContainsKey(key: id) && seen.Add(item: id), field: scope + ".product");
        return Scoped(scope: scope, read: () => new WorkshopRecipe(productId: id,
                quantity: Integer(parent: row, field: "quantity", minimum: 1, maximum: MaximumAmount),
                wood: Integer(parent: row, field: "wood", minimum: 1,
                        maximum: Math.Min(val1: MaximumAmount, val2: woodStore)),
                milliseconds: Milliseconds(root: row, name: "seconds", minimum: 0.001m)));
    }

    private static AlarmSettings ReadAlarmBlock(JsonElement block, RunCombatDefinitions combat)
    {
        ImmutableArray<string> melee = ReadOutfit(parent: block, field: "borrowMelee");
        Require(condition: melee.Length is >= 1 and <= MaximumRows
                && melee.Distinct(comparer: StringComparer.Ordinal).Count() == melee.Length
                && melee.All(predicate: item => IsWeapon(combat: combat, item: item, melee: true)),
                field: "borrowMelee");
        string bow = Text(parent: block, field: "borrowBow");
        Require(condition: IsWeapon(combat: combat, item: bow, melee: false), field: "borrowBow");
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
        Require(condition: farthest >= nearest, field: "maximumUnits");
        JsonElement rows = JsonFields.Array(parent: block, field: "finds");
        Require(condition: rows.GetArrayLength() is >= 1 and <= MaximumRows, field: "finds");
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
        Require(condition: items.ContainsKey(key: id) && seen.Add(item: id), field: scope + ".item");
        int least = Scoped(scope: scope, read: () => Integer(parent: row, field: "minimum", minimum: 1,
                maximum: MaximumAmount));
        return Scoped(scope: scope, read: () => new ForageFind(itemId: id, minimum: least,
                maximum: Integer(parent: row, field: "maximum", minimum: least, maximum: MaximumAmount),
                weight: Integer(parent: row, field: "weight", minimum: 1, maximum: MaximumAmount)));
    }
}

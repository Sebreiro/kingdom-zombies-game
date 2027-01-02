using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;
using static KingdomZombies.Core.Campaign.Definitions.CampaignRules;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Reads the DT-13 belongings of zombies. A table loads only when the guaranteed items of every archetype and quality
/// fit an empty body at every amount that a roll can give, so no wave can fail over them later.
/// </summary>
internal static class ZombieLootReader
{
    internal static ZombieLootSettings ReadLoot(JsonElement root, ImmutableDictionary<string, ItemDefinition> items,
            RunCombatDefinitions combat, ImmutableArray<string> archetypes)
    {
        (string money, string trousers, int minimumMoney) = Section(parent: root, field: "generation",
                read: generation => ReadGeneration(generation: generation, items: items));
        ImmutableArray<string> weapons = ReadWeapons(root: root, combat: combat);
        ImmutableArray<string> armor = ReadItems(parent: root, field: "armorPool", items: items, count: 2,
                accepts: IsBodyArmor, kind: "two body armors");
        ImmutableArray<string> food = ReadItems(parent: root, field: "foodPool", items: items, count: null,
                accepts: item => item.IsFood, kind: "food");
        ImmutableArray<QualitySettings> qualities = ReadQualities(root: root, minimumMoney: minimumMoney,
                weaponCount: weapons.Length);
        CheckLoadouts(root: root);
        ImmutableArray<string> backpacks = Section(parent: root, field: "backpack", read: backpack => ReadItems(
                parent: backpack, field: "itemRefs", items: items, count: 2, accepts: item =>
                        item.Slot is "backpack" && item.Storage is not null, kind: "two backpacks"));
        ((int lowest, int highest) archer, (int lowest, int highest) other, int hand, string bow) = Section(
                parent: root, field: "guarantees", read: guarantees => ReadGuarantees(guarantees: guarantees,
                        items: items, combat: combat, armor: armor));
        ImmutableDictionary<string, LootRoll> optional = ReadOptional(root: root, items: items, weapons: weapons,
                armor: armor, food: food);
        var loot = new ZombieLootSettings(qualities: qualities.ToImmutableDictionary(keySelector: quality =>
                quality.Id, keyComparer: StringComparer.Ordinal), moneyItem: money, trousersItem: trousers,
                arrowsItem: ArrowsId, bowItem: bow, helmetItem: items.Values.First(predicate: item =>
                        item.Slot is "headwear" && item.MaximumCondition is not null).Id, weaponPool: weapons,
                armorPool: armor, foodPool: food, archerArrows: archer, bowArrows: other, handArrows: hand,
                optional: optional, backpacks: backpacks);
        CheckMandatory(root: root, loot: loot, qualities: qualities, items: items, archetypes: archetypes);
        return loot;
    }

    private const string Fists = "fists";
    private const string ArrowsId = "IT-02";
    private const string ItemsPath = "content/config/items.json";
    private static readonly ImmutableArray<string> _rolls =
    [
        "arrows", "food", "pouch", "spare-weapon", "spare-armor", "shirt-or-coat", "boots", "cap", "gloves", "face",
        "belt",
    ];

    private static (string money, string trousers, int minimumMoney) ReadGeneration(JsonElement generation,
            ImmutableDictionary<string, ItemDefinition> items)
    {
        Words(parent: generation, rules: [("when", "before-spawn-never-on-death"), ("moneyItemRef", "IT-01"),
            ("moneyStorage", "worn-trousers-pocket-grid"),
            ("optionalFailure", "skip-without-creation-or-mandatory-loss"),
            ("guaranteedFailure", "reject-definition-with-file-field-value-reason"),
            ("condition", "quality-minimum-through-100-percent"),
            ("capacityPolicy", "actual-slots-grids-stacks-rotation-load-and-compatible-hands")]);
        Flags(parent: generation, expected: true, fields: ["mandatoryFirst", "guaranteeOverridesGeneralRoll"]);
        Flags(parent: generation, expected: false, fields: ["shop", "crafting"]);
        _ = Whole(parent: generation, field: "minimumWearableClothing", minimum: 1, maximum: 1);
        string trousers = Word(parent: generation, field: "clothingItemRef");
        return items.TryGetValue(key: trousers, value: out ItemDefinition? item) && item.Slot is "legs"
                && item.Storage is not null ? (Word(parent: generation, field: "moneyItemRef"),
                        trousers, Whole(parent: generation, field: "minimumMoney", minimum: 1,
                                maximum: MaximumCount))
                : throw Refuse(parent: generation, field: "clothingItemRef",
                        reason: "must be trousers with pockets of " + ItemsPath, cause: FaultCause.Unknown);
    }

    private static ImmutableArray<string> ReadWeapons(JsonElement root, RunCombatDefinitions combat)
    {
        const string Reason = "must hold fists and weapons of content/config/combat.json";
        ImmutableArray<string> pool = List(parent: root, field: "weaponPool");
        CheckKnown(parent: root, field: "weaponPool", reason: Reason, known: id => id is Fists
                || combat.Weapons.ContainsKey(key: id));
        return pool.Length > 1 && pool.Contains(value: Fists, comparer: StringComparer.Ordinal) ? pool
                : throw Refuse(parent: root, field: "weaponPool", reason: Reason, cause: FaultCause.Entries);
    }

    private static ImmutableArray<string> ReadItems(JsonElement parent, string field,
            ImmutableDictionary<string, ItemDefinition> items, int? count, Func<ItemDefinition, bool> accepts,
            string kind)
    {
        ImmutableArray<string> ids = List(parent: parent, field: field);
        string reason = "must name " + kind + " of " + ItemsPath;
        CheckKnown(parent: parent, field: field, reason: reason, known: id => items.TryGetValue(key: id,
                value: out ItemDefinition? item) && accepts(arg: item));
        return ids.Length == (count ?? ids.Length) ? ids
                : throw Refuse(parent: parent, field: field, reason: reason, cause: FaultCause.Entries);
    }

    /// <summary>Refuses the first text of a list that is not known.</summary>
    private static void CheckKnown(JsonElement parent, string field, string reason, Func<string, bool> known)
    {
        foreach (JsonElement row in Rows(parent: parent, field: field))
        {
            if (!known(arg: Text(value: row) ?? ""))
            {
                throw Refuse(parent: parent, field: field, reason: reason, place: row, cause: FaultCause.Unknown);
            }
        }
    }

    private static bool IsBodyArmor(ItemDefinition item)
    {
        return item.Slot is "body-armor" && item.MaximumCondition is not null;
    }

    private static ImmutableArray<QualitySettings> ReadQualities(JsonElement root, int minimumMoney, int weaponCount)
    {
        ImmutableArray<QualitySettings> qualities = [.. Rows(parent: root, field: "qualities").Select(
                selector: (row, index) => Within(prefix: Numbered(field: "qualities", index: index), read: () =>
                        ReadQuality(row: row, minimumMoney: minimumMoney, weaponCount: weaponCount)))];
        string? twice = qualities.GroupBy(keySelector: quality => quality.Id, comparer: StringComparer.Ordinal)
                .FirstOrDefault(predicate: group => group.Count() > 1)?.Key;
        return twice is null ? qualities : throw Refuse(field: "qualities.qualityId", value: twice,
                reason: "must be a different text in each row", place: FieldRules.Repeated(values:
                        [.. Rows(parent: root, field: "qualities").Select(selector: row => row.GetProperty(
                                propertyName: "qualityId"))]), cause: FaultCause.Twice);
    }

    private static QualitySettings ReadQuality(JsonElement row, int minimumMoney, int weaponCount)
    {
        return new QualitySettings(id: Word(parent: row, field: "qualityId"),
                money: Range(parent: row, field: "money", minimum: minimumMoney,
                        cause: FaultCause.Relation(other: "generation.minimumMoney")),
                weaponWeights: WeightTable.Read(parent: row, field: "weaponWeights", count: weaponCount),
                bodyArmorPercent: Percent(parent: row, field: "bodyArmorPercent"),
                platedSharePercent: Percent(parent: row, field: "platedSharePercent"),
                helmetPercent: Percent(parent: row, field: "helmetPercent"),
                backpackPercent: Percent(parent: row, field: "backpackPercent"),
                minimumConditionPercent: Percent(parent: row, field: "minimumConditionPercent", minimum: 1),
                coatSharePercent: Percent(parent: row, field: "coatSharePercent"),
                fieldBackpackSharePercent: Percent(parent: row, field: "fieldBackpackSharePercent"),
                secondMeleePercent: Percent(parent: row, field: "secondMeleePercent"));
    }

    private static void CheckLoadouts(JsonElement root)
    {
        _ = Section(parent: root, field: "backpack", read: backpack =>
        {
            Words(parent: backpack, rules: [("selection", "quality-backpack-chance-then-field-share")]);
            return true;
        });
        _ = Section(parent: root, field: "secondWeapon", read: second =>
        {
            Words(parent: second, rules: [("eligible", "legal-one-handed-primary-only"),
                ("pool", "current-quality-one-handed-melee"), ("slots", "distinct-logical-hands"),
                ("unplaceable", "skip")]);
            Flags(parent: second, expected: false, fields: ["bowEligible"]);
            return true;
        });
        _ = Section(parent: root, field: "bowLoadout", read: bow =>
        {
            Words(parent: bow, rules: [("bowHand", "one-logical-hand"), ("arrowHand", "other-logical-hand"),
                ("autoRefill", "actual-carried-reserves"),
                ("noArrows", "common-combat-fallback-no-free-ammunition")]);
            return true;
        });
    }

    private static ((int lowest, int highest) archer, (int lowest, int highest) other, int hand, string bow)
            ReadGuarantees(JsonElement guarantees, ImmutableDictionary<string, ItemDefinition> items,
                    RunCombatDefinitions combat, ImmutableArray<string> armor)
    {
        _ = Section(parent: guarantees, field: "armored", read: armored => CheckArmored(armored: armored,
                items: items, pool: armor));
        ((int lowest, int highest) arrows, int hand, string bow) = Section(parent: guarantees, field: "archer",
                read: archer =>
                {
                    Words(parent: archer, rules: [("arrowsItemRef", ArrowsId),
                        ("excess", "actual-trousers-reserve-stack")]);
                    Flags(parent: archer, expected: true, fields: ["usable"]);
                    string weapon = Word(parent: archer, field: "weaponItemRef");
                    return combat.Weapons.TryGetValue(key: weapon, value: out AttackDefinition? attack)
                            && attack.Reach is null ? (Range(parent: archer, field: "arrows", minimum: 1),
                                    Whole(parent: archer, field: "arrowHandMaximum", minimum: 1,
                                            maximum: items[ArrowsId].MaxStack, cause: FaultCause.Relation(
                                                    other: "items.json: " + ArrowsId + ".maxStack")), weapon)
                            : throw Refuse(parent: archer, field: "weaponItemRef",
                                    reason: "must be a bow of content/config/combat.json",
                                    cause: FaultCause.Unknown);
                });
        return (arrows, Section(parent: guarantees, field: "incidentalBow", read: other =>
        {
            Words(parent: other, rules: [("arrowsItemRef", ArrowsId)]);
            Flags(parent: other, expected: true, fields: ["arrowHand"]);
            return Range(parent: other, field: "arrows", minimum: 1);
        }), hand, bow);
    }

    private static bool CheckArmored(JsonElement armored, ImmutableDictionary<string, ItemDefinition> items,
            ImmutableArray<string> pool)
    {
        Flags(parent: armored, expected: true, fields: ["usable"]);
        _ = List(parent: armored, field: "armorItemRefs");
        foreach (JsonElement row in Rows(parent: armored, field: "armorItemRefs"))
        {
            string id = Text(value: row) ?? "";
            if (!items.TryGetValue(key: id, value: out ItemDefinition? item) || !IsBodyArmor(item: item))
            {
                throw Refuse(parent: armored, field: "armorItemRefs", reason: "does not fit an empty body: " + id
                        + " is no body armor of " + ItemsPath, place: row, cause: FaultCause.Unknown);
            }
        }

        FixedList(parent: armored, field: "armorItemRefs", expected: pool);
        return true;
    }

    private static ImmutableDictionary<string, LootRoll> ReadOptional(JsonElement root,
            ImmutableDictionary<string, ItemDefinition> items, ImmutableArray<string> weapons,
            ImmutableArray<string> armor, ImmutableArray<string> food)
    {
        ImmutableArray<JsonElement> rows = Rows(parent: root, field: "optional");
        return rows.Length != _rolls.Length ? throw Refuse(field: "optional", value: rows.Length.ToString(
                provider: CultureInfo.InvariantCulture) + " rows", reason: "must be the rolls "
                        + string.Join(separator: ", ", values: _rolls), place: root.GetProperty(
                                propertyName: "optional"), cause: FaultCause.Entries)
                : rows.Select(selector: (row, index) => Within(prefix: Numbered(field: "optional", index: index),
                        read: () => ReadRoll(row: row, id: _rolls[index], items: items, weapons: weapons,
                                armor: armor, food: food))).ToImmutableDictionary(keySelector: roll => roll.Id,
                                        keyComparer: StringComparer.Ordinal);
    }

    private static LootRoll ReadRoll(JsonElement row, string id, ImmutableDictionary<string, ItemDefinition> items,
            ImmutableArray<string> weapons, ImmutableArray<string> armor, ImmutableArray<string> food)
    {
        Words(parent: row, rules: [("rollId", id)]);
        ImmutableArray<string> given;
        ImmutableArray<int> weights = [];
        switch (id)
        {
            case "spare-weapon":
                Words(parent: row, rules: [("pool", "current-quality-non-fist-weapons")]);
                given = [.. weapons.Where(predicate: weapon => weapon is not Fists)];
                break;
            case "spare-armor":
                Words(parent: row, rules: [("pool", "current-quality-armor")]);
                given = armor;
                break;
            case "food":
                FixedList(parent: row, field: "itemRefs", expected: food);
                given = food;
                weights = ReadWeights(row: row, count: food.Length);
                break;
            case "shirt-or-coat":
                Words(parent: row, rules: [("selection", "quality-coat-share")]);
                given = ReadItems(parent: row, field: "itemRefs", items: items, count: 2,
                        accepts: item => item.Slot is "torso-clothing", kind: "a shirt and a coat");
                break;
            default:
                given = ReadItems(parent: row, field: "itemRefs", items: items, count: 1,
                        accepts: item => Belongs(roll: id, item: item), kind: "one item for " + id);
                break;
        }

        (int lowest, int highest) = Range(parent: row, field: "quantity", minimum: 1);
        string smallest = given.MinBy(keySelector: item => items[item].MaxStack) ?? "";
        int stack = items[smallest].MaxStack;
        return highest <= stack ? new LootRoll(id: id, percent: Percent(parent: row, field: "chancePercent"),
                lowest: lowest, highest: highest, items: given, weights: weights) : throw Refuse(parent: row,
                        field: "quantity", reason: FormattableString.Invariant(
                                formattable: $"must be at most one stack, which holds {stack}"),
                        place: row.GetProperty(propertyName: "quantity")[1],
                        cause: FaultCause.Relation(other: "items.json: " + smallest + ".maxStack"));
    }

    private static bool Belongs(string roll, ItemDefinition item)
    {
        return roll switch
        {
            "arrows" => item.Id is ArrowsId,
            "pouch" => item.Slot is null && item.Storage is not null,
            "cap" => item.Slot is "headwear" && item.MaximumCondition is null,
            _ => StringComparer.Ordinal.Equals(x: item.Slot, y: roll),
        };
    }

    private static ImmutableArray<int> ReadWeights(JsonElement row, int count)
    {
        string reason = FormattableString.Invariant(
                formattable: $"must hold {count} whole weights, at least one above 0");
        ImmutableArray<int> weights = [.. Rows(parent: row, field: "weights").Select(selector: weight =>
                weight.ValueKind is JsonValueKind.Number && weight.TryGetInt32(value: out int number)
                        && number is >= 0 and <= MaximumCount ? number : throw Refuse(parent: row, field: "weights",
                                reason: reason, place: weight, cause: weight.ValueKind is JsonValueKind.Number
                                        ? FaultCause.Whole(minimum: 0, maximum: MaximumCount) : FaultCause.Number))];
        return weights.Length == count && weights.Sum() > 0 ? weights : throw Refuse(parent: row, field: "weights",
                reason: reason, cause: FaultCause.Entries);
    }

    /// <summary>
    /// Places the guaranteed items of every zombie with the search that a spawn uses. Fewer stacks of money can leave
    /// the pockets in a worse shape for arrows, so each number of stacks that a roll can give has its own try. Every
    /// stack takes the first free place, so fewer arrows stand where the first ones of the highest amount stand.
    /// </summary>
    private static void CheckMandatory(JsonElement root, ZombieLootSettings loot,
            ImmutableArray<QualitySettings> qualities, ImmutableDictionary<string, ItemDefinition> items,
            ImmutableArray<string> archetypes)
    {
        JsonElement guarantees = root.GetProperty(propertyName: "guarantees");
        JsonElement archer = guarantees.GetProperty(propertyName: "archer");
        var room = FaultCause.Relation(other: "items.json: " + loot.TrousersItem + ".storage");
        GridSize pockets = items[loot.TrousersItem].Storage ?? default;
        if (loot.BowArrows.highest > loot.HandArrows)
        {
            throw NoPlace(field: "guarantees.incidentalBow.arrows", amount: loot.BowArrows.highest,
                    body: "a bow user, whose hand holds " + loot.HandArrows.ToString(
                            provider: CultureInfo.InvariantCulture), range: guarantees.GetProperty(
                                    propertyName: "incidentalBow").GetProperty(propertyName: "arrows"),
                    cause: FaultCause.Relation(other: archer.GetProperty(propertyName: "arrowHandMaximum")));
        }

        foreach ((int index, QualitySettings quality) in qualities.Index())
        {
            foreach (string archetype in archetypes)
            {
                string body = archetype + " with quality " + quality.Id;
                foreach (int money in Amounts(range: quality.Money, stack: items[loot.MoneyItem].MaxStack))
                {
                    List<GridCell> used = [];
                    if (!Place(item: items[loot.MoneyItem], amount: money, pockets: pockets, used: used))
                    {
                        throw NoPlace(field: Numbered(field: "qualities", index: index) + ".money", amount: money,
                                body: body, range: root.GetProperty(propertyName: "qualities")[index].GetProperty(
                                        propertyName: "money"), cause: room);
                    }

                    int reserve = archetype is "archer" ? loot.ArcherArrows.highest - loot.HandArrows : 0;
                    if (!Place(item: items[loot.ArrowsItem], amount: reserve, pockets: pockets, used: used))
                    {
                        throw NoPlace(field: "guarantees.archer.arrows", amount: loot.ArcherArrows.highest,
                                body: money == quality.Money.highest ? body : body + FormattableString.Invariant(
                                        formattable: $" and {money} money"),
                                range: archer.GetProperty(propertyName: "arrows"), cause: room);
                    }
                }
            }
        }
    }

    /// <summary>Gives the highest amount, and the highest one of each smaller number of stacks.</summary>
    private static IEnumerable<int> Amounts((int lowest, int highest) range, int stack)
    {
        yield return range.highest;
        for (int amount = (range.highest - 1) / stack * stack; amount >= range.lowest; amount -= stack)
        {
            yield return amount;
        }
    }

    private static bool Place(ItemDefinition item, int amount, GridSize pockets, List<GridCell> used)
    {
        for (int left = amount; left > 0; left -= item.MaxStack)
        {
            GridCell? cell = InventoryCellSearch.FindCell(bounds: pockets, occupied: used, definition: item,
                    cellAt: (x, y, rotated) => RunItemTransfer.Container(definition: item, containerId: 1, x: x,
                            y: y, rotated: rotated));
            if (cell is null)
            {
                return false;
            }

            used.Add(item: cell);
        }

        return true;
    }

    /// <summary>Refuses the highest amount of a range, because the guaranteed items need too much room.</summary>
    private static InvalidDataException NoPlace(string field, int amount, string body, JsonElement range,
            FaultCause cause)
    {
        return Refuse(field: field, value: amount.ToString(provider: CultureInfo.InvariantCulture),
                reason: "does not fit an empty body: " + body, place: range[1], cause: cause);
    }

    private static string Numbered(string field, int index)
    {
        return field + "." + index.ToString(provider: CultureInfo.InvariantCulture);
    }
}

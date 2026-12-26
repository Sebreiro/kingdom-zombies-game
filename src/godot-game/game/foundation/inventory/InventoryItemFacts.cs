using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the details text of an item: the full name, the damage of a weapon, the armor of a protective piece, and
/// then the weight, the quantity, the condition and the storage. The damage and the armor come from the attack rows
/// and the armor rows of the combat document, because the item rows of the host carry neither number. It does not
/// touch the engine.
/// </summary>
internal sealed class InventoryItemFacts
{
    /// <summary>
    /// Reads the damage of every item that an attack row names and the armor in percent of every item that an armor row
    /// names. A row whose item reference is null names no item: these are the fists and the spit. A document without
    /// one of the two tables fails with INVENTORY_FACTS and the table name. A row that is no object, has no item
    /// reference, has an empty one, has no number, or names an item a second time fails with INVENTORY_FACTS, the
    /// table name and the row number from 0. The range of a number is not checked here: the core reads this document
    /// strictly when it loads the content.
    /// </summary>
    internal static InventoryItemFacts Read(JsonElement combat)
    {
        return new InventoryItemFacts(
                damage: Table(combat: combat, table: "attacks", member: "damage", scale: 1),
                armor: Table(combat: combat, table: "armor", member: "reductionFraction", scale: 100));
    }

    /// <summary>
    /// Gets the number lines of an item id: Damage and then Armor, each only when the item has it.
    /// </summary>
    internal ImmutableArray<string> Lines(string definition)
    {
        ImmutableArray<string> lines = [];
        if (_damage.TryGetValue(key: definition, value: out decimal damage))
        {
            lines = lines.Add(item: "Damage " + Exact(value: damage));
        }

        return _armor.TryGetValue(key: definition, value: out decimal armor)
                ? lines.Add(item: "Armor " + Exact(value: armor) + "%") : lines;
    }

    /// <summary>
    /// Gets the details of an item as text, the given name first and then one fact per line: Damage, Armor, Weight,
    /// Quantity, Condition, Broken and Storage, each only when the item has it. Every line but Broken is one word, one
    /// space and the value. A broken item keeps its Damage or Armor line: the line is the number of the item, and the
    /// Broken line says that it does not work now.
    /// </summary>
    internal string Details(string name, InventoryModelItem item)
    {
        string result = string.Join(separator: "\n", values: Lines(definition: item.Definition).Insert(index: 0,
                item: name));
        result += "\nWeight " + Exact(value: item.Weight * item.Quantity) + " kg";
        if (item.MaxStack > 1)
        {
            result += "\nQuantity " + item.Quantity.ToString(provider: CultureInfo.InvariantCulture)
                    + " / " + item.MaxStack.ToString(provider: CultureInfo.InvariantCulture);
        }

        if (item.Condition is { } condition && item.MaximumCondition is { } maximum)
        {
            result += "\nCondition " + Exact(value: condition) + " / " + Exact(value: maximum)
                    + (condition == 0 ? "\nBroken" : "");
        }

        if (item.StorageWidth is { } width && item.StorageHeight is { } height)
        {
            result += "\nStorage " + width.ToString(provider: CultureInfo.InvariantCulture) + " × "
                    + height.ToString(provider: CultureInfo.InvariantCulture);
        }

        return result;
    }

    private readonly FrozenDictionary<string, decimal> _damage;
    private readonly FrozenDictionary<string, decimal> _armor;

    private InventoryItemFacts(FrozenDictionary<string, decimal> damage, FrozenDictionary<string, decimal> armor)
    {
        _damage = damage;
        _armor = armor;
    }

    /// <summary>Reads one table as a map from the item id to the number of its row, times the scale.</summary>
    private static FrozenDictionary<string, decimal> Table(JsonElement combat, string table, string member,
            decimal scale)
    {
        if (combat.ValueKind is not JsonValueKind.Object
                || !combat.TryGetProperty(propertyName: table, value: out JsonElement rows)
                || rows.ValueKind is not JsonValueKind.Array)
        {
            throw new InvalidDataException(message: "INVENTORY_FACTS " + table);
        }

        var read = new Dictionary<string, decimal>(comparer: StringComparer.Ordinal);
        int index = 0;
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (Row(row: row, member: member, scale: scale) is not { } fact
                    || (fact.Item is not null && !read.TryAdd(key: fact.Item, value: fact.Amount)))
            {
                throw new InvalidDataException(message: "INVENTORY_FACTS " + table + " "
                        + index.ToString(provider: CultureInfo.InvariantCulture));
            }

            index++;
        }

        return read.ToFrozenDictionary(comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Reads one row as its item id and its scaled number. The item id is null for a row that names no item. The
    /// result is null for a row that must be refused, also when the scaled number does not fit a decimal.
    /// </summary>
    private static (string? Item, decimal Amount)? Row(JsonElement row, string member, decimal scale)
    {
        if (row.ValueKind is not JsonValueKind.Object
                || !row.TryGetProperty(propertyName: "itemRef", value: out JsonElement reference)
                || !row.TryGetProperty(propertyName: member, value: out JsonElement number)
                || number.ValueKind is not JsonValueKind.Number || !number.TryGetDecimal(value: out decimal amount)
                || Math.Abs(value: amount) > decimal.MaxValue / scale)
        {
            return null;
        }

        string? item = reference.ValueKind is JsonValueKind.String ? reference.GetString() : null;
        return reference.ValueKind is JsonValueKind.Null || item is { Length: > 0 } ? (item, amount * scale) : null;
    }

    private static string Exact(decimal value)
    {
        return value.ToString(format: "0.############################", provider: CultureInfo.InvariantCulture);
    }
}

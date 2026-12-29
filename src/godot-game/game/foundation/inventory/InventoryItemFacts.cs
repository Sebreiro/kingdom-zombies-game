using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Builds the details text of an item: the full name, the numbers of the item, and then the weight, the quantity, the
/// durability, the storage and how many items a container holds. The numbers are the damage of a weapon and the
/// stamina that one use of it costs, the armor of a protective piece, the stamina that a shield costs for each
/// thing it stops, and the health and the stamina that a food gives. They come from the attack rows, the armor rows
/// and the shield rows of the combat document and from the food rows of the food document, because the item rows of
/// the host carry none of them. It does not touch the engine.
/// </summary>
internal sealed class InventoryItemFacts
{
    /// <summary>
    /// Reads the number lines of every item that a row of a table names, in the order the details show them: the damage
    /// and the stamina cost of an attack row, the armor in percent of an armor row, the stamina cost of a shield row,
    /// the health and the stamina of a food row. An attack row with a projectile is a shot, every other one is a
    /// strike. A row whose item reference is null names no item: these are the fists and the spit. A document without
    /// one of its tables fails with INVENTORY_FACTS and the table name. A row that is no object, has no item reference,
    /// has an empty one, has no number, names an item a second time, or is an attack row whose projectile is missing or
    /// is neither null nor a name fails with INVENTORY_FACTS, the table name and the row number from 0. The range of a
    /// number is not checked here: the core reads these documents strictly when it loads the content. A new kind of
    /// number is one more table in this list, at the place of its line.
    /// </summary>
    internal static InventoryItemFacts Read(JsonElement combat, JsonElement food)
    {
        return new InventoryItemFacts(tables:
        [
            Table(document: combat, table: "attacks", member: "damage", line: (_, amount) => "Damage " + amount),
            Table(document: combat, table: "attacks", member: "staminaCost", line: (row, amount) =>
                    Use(row: row) is { } use ? "Stamina " + amount + " per " + use : null),
            Table(document: combat, table: "armor", member: "reductionFraction", line: (_, amount) =>
                    "Armor " + amount + "%", scale: 100),
            Table(document: combat, table: "shields", member: "staminaCost", line: (_, amount) =>
                    "Stamina " + amount + " per block"),
            Table(document: food, table: "food", member: "health", line: (_, amount) => "Health +" + amount),
            Table(document: food, table: "food", member: "stamina", line: (_, amount) => "Stamina +" + amount),
        ]);
    }

    /// <summary>
    /// Gets the number lines of an item id, each only when the item has it: Damage and Stamina per strike or per shot
    /// of a weapon, Armor of a protective piece, Stamina per block of a shield, Health and Stamina of a food.
    /// </summary>
    internal ImmutableArray<string> Lines(string definition)
    {
        return [.. _tables.Select(selector: table => table.GetValueOrDefault(key: definition)).OfType<string>()];
    }

    /// <summary>
    /// Gets the details of an item as text, the given name first and then one fact per line: the number lines, Weight,
    /// Quantity, Durability, Broken, Storage and Holds, each only when the item has it. Every line but Broken is one
    /// word, one space and the value. A broken item keeps its number lines: they are the numbers of the item, and the
    /// Broken line says that it does not work now. Holds tells how many items lie directly inside a container.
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
            result += "\nDurability " + Exact(value: condition) + " / " + Exact(value: maximum)
                    + (condition == 0 ? "\nBroken" : "");
        }

        if (item.StorageWidth is { } width && item.StorageHeight is { } height)
        {
            result += "\nStorage " + width.ToString(provider: CultureInfo.InvariantCulture) + " × "
                    + height.ToString(provider: CultureInfo.InvariantCulture);
        }

        return item.Contents is { } count ? result + "\nHolds " + InventoryItemLabels.Held(count: count) : result;
    }

    private readonly ImmutableArray<FrozenDictionary<string, string>> _tables;

    private InventoryItemFacts(ImmutableArray<FrozenDictionary<string, string>> tables)
    {
        _tables = tables;
    }

    /// <summary>
    /// Reads one table of a document as a map from the item id to the line of its row. The line is made from the row
    /// and its number, times the scale and without zeros at its end; a row without a line is refused.
    /// </summary>
    private static FrozenDictionary<string, string> Table(JsonElement document, string table, string member,
            Func<JsonElement, string, string?> line, decimal scale = 1)
    {
        if (document.ValueKind is not JsonValueKind.Object
                || !document.TryGetProperty(propertyName: table, value: out JsonElement rows)
                || rows.ValueKind is not JsonValueKind.Array)
        {
            throw new InvalidDataException(message: "INVENTORY_FACTS " + table);
        }

        var read = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        int index = 0;
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (Row(row: row, member: member, scale: scale) is not { } fact
                    || line(arg1: row, arg2: Exact(value: fact.Amount)) is not { } text
                    || (fact.Item is not null && !read.TryAdd(key: fact.Item, value: text)))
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

    /// <summary>
    /// Gets what one use of an attack row is: a shot when the row names a projectile, a strike when its projectile is
    /// null. The result is null for a row that must be refused.
    /// </summary>
    private static string? Use(JsonElement row)
    {
        if (!row.TryGetProperty(propertyName: "projectile", value: out JsonElement projectile))
        {
            return null;
        }

        return projectile.ValueKind switch
        {
            JsonValueKind.Null => "strike",
            JsonValueKind.String when projectile.GetString() is { Length: > 0 } => "shot",
            _ => null,
        };
    }

    private static string Exact(decimal value)
    {
        return value.ToString(format: "0.############################", provider: CultureInfo.InvariantCulture);
    }
}

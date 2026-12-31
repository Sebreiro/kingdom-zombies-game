using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Kind = KingdomZombies.Foundation.Inventory.InventoryFactKind;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Reads the numbers of the items from the attack rows and the armor rows of the combat document and from the food rows
/// of the food document. Each table is a map from the item id to its fact.
/// </summary>
internal static class InventoryFactTables
{
    /// <summary>
    /// Reads the number facts of every item that a row of a table names, in the order the details show them: the
    /// damage and the stamina cost of an attack row, the armor in percent of an armor row, the health and the stamina
    /// of a food row. An attack row with a projectile is a shot, every other one is a strike. A row whose item
    /// reference is null names no item: these are the fists and the spit. A document without one of its tables fails
    /// with INVENTORY_FACTS and the table name. A row that is no object, has no item reference, has an empty one, has
    /// no number, names an item a second time, or is an attack row whose projectile is missing or is neither null nor
    /// a name fails with INVENTORY_FACTS, the table name and the row number from 0. The range of a number is not
    /// checked here: the core reads these documents strictly when it loads the content. A new kind of number is one
    /// more table in this list, at the place of its line.
    /// </summary>
    internal static ImmutableArray<FrozenDictionary<string, InventoryFact>> Read(JsonElement combat, JsonElement food)
    {
        return
        [
            Table(document: combat, table: "attacks", member: "damage", kind: _ => Kind.Damage),
            Table(document: combat, table: "attacks", member: "staminaCost", kind: Use),
            Table(document: combat, table: "armor", member: "reductionFraction", kind: _ => Kind.Armor, scale: 100),
            Table(document: food, table: "food", member: "health", kind: _ => Kind.FoodHealth),
            Table(document: food, table: "food", member: "stamina", kind: _ => Kind.FoodStamina),
        ];
    }

    /// <summary>
    /// Reads one table of a document as a map from the item id to the fact of its row. The fact has the kind of the
    /// row and its number, times the scale; a row without a kind is refused.
    /// </summary>
    private static FrozenDictionary<string, InventoryFact> Table(JsonElement document, string table, string member,
            Func<JsonElement, Kind?> kind, decimal scale = 1)
    {
        if (document.ValueKind is not JsonValueKind.Object
                || !document.TryGetProperty(propertyName: table, value: out JsonElement rows)
                || rows.ValueKind is not JsonValueKind.Array)
        {
            throw new InvalidDataException(message: "INVENTORY_FACTS " + table);
        }

        var read = new Dictionary<string, InventoryFact>(comparer: StringComparer.Ordinal);
        int index = 0;
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (Row(row: row, member: member, scale: scale) is not { } number || kind(arg: row) is not { } known
                    || (number.Item is not null && !read.TryAdd(key: number.Item, value: new InventoryFact(kind: known,
                            value: InventoryFact.Exact(value: number.Amount)))))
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
    /// Gets what the stamina of an attack row pays: a shot when the row names a projectile, a strike when its
    /// projectile is null. The result is null for a row that must be refused.
    /// </summary>
    private static Kind? Use(JsonElement row)
    {
        if (!row.TryGetProperty(propertyName: "projectile", value: out JsonElement projectile))
        {
            return null;
        }

        return projectile.ValueKind switch
        {
            JsonValueKind.Null => Kind.StrikeStamina,
            JsonValueKind.String when projectile.GetString() is { Length: > 0 } => Kind.ShotStamina,
            _ => null,
        };
    }
}

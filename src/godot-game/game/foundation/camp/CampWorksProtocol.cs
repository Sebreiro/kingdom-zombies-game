using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Checks one row of the public collection Works on a guest. It checks names, types and ranges only. It knows no
/// site id, no kind of building and no item definition, and it never compares Inside with Places: the main building
/// may hold more people than it has places.
/// </summary>
internal static class CampWorksProtocol
{
    /// <summary>
    /// The highest count of a Works row: 10,000 finished recipes of 10,000 items each, the most that a configuration
    /// allows. No other count of a camp comes near it, and a sum of such counts stays far inside a long.
    /// </summary>
    internal const int MaximumCount = 100_000_000;

    /// <summary>Gets the fifteen members of a Works row in their fixed order.</summary>
    internal static ImmutableArray<string> Fields { get; } =
    [
        "Id", "Inside", "Places", "Alarm", "Workers", "WorkerLimit", "Working", "Wood", "WoodLimit", "Queue",
        "QueueMoves", "Products", "Progress", "StashWood", "Waiting",
    ];

    /// <summary>
    /// Gets the words for what stops the people of a sawmill or a workshop: no room for the goods, a zombie near, no
    /// free way.
    /// </summary>
    internal static ImmutableArray<string> Waitings { get; } = ["Room", "Danger", "Route"];

    /// <summary>
    /// Validates one Works row or throws an InvalidDataException: exactly the fifteen members (<c>WIRE_OBJECT</c>,
    /// <c>WIRE_SHAPE</c>), an id that is a text of 1 to 128 characters (<c>WIRE_CAMP_TEXT</c>), Inside, Places,
    /// Workers, WorkerLimit, Wood, WoodLimit, QueueMoves and StashWood each null or a whole number
    /// (<c>WIRE_CAMP_NUMBER</c>)
    /// from 0 to <see cref="MaximumCount"/> (<c>WIRE_CAMP_WORKS</c>), Alarm and Working each null, true or false
    /// (<c>WIRE_CAMP_WORKS</c>), Queue and Products each null or a list (<see cref="Queue"/>, <see cref="Products"/>),
    /// Progress null or a whole number from 0 to 100 (<c>WIRE_CAMP_WORKS</c>), and Waiting null or one of
    /// <see cref="Waitings"/> (<c>WIRE_CAMP_WORKS</c>). No member is compared with another one.
    /// </summary>
    internal static void ValidateRow(JsonElement row)
    {
        FoundationProtocol.Shape(value: row, names: [.. Fields]);
        _ = Id(value: row.GetProperty(propertyName: "Id"));
        Count(row: row, name: "Inside");
        Count(row: row, name: "Places");
        Flag(row: row, name: "Alarm");
        Count(row: row, name: "Workers");
        Count(row: row, name: "WorkerLimit");
        Flag(row: row, name: "Working");
        Count(row: row, name: "Wood");
        Count(row: row, name: "WoodLimit");
        Queue(value: row.GetProperty(propertyName: "Queue"));
        Count(row: row, name: "QueueMoves");
        Products(value: row.GetProperty(propertyName: "Products"));
        Count(row: row, name: "Progress", maximum: 100);
        Count(row: row, name: "StashWood");
        JsonElement waiting = row.GetProperty(propertyName: "Waiting");
        Require(valid: waiting.ValueKind == JsonValueKind.Null || waiting.ValueKind == JsonValueKind.String
                && Waitings.Contains(item: waiting.GetString() ?? "", equalityComparer: StringComparer.Ordinal),
                code: "WIRE_CAMP_WORKS");
    }

    private const int MaximumText = 128;

    /// <summary>The most rows of a list: buildings.json allows no longer queue and no more recipes.</summary>
    private const int MaximumList = 32;

    /// <summary>
    /// Requires null or a list of at most 32 product ids (<c>WIRE_CAMP_WORKS</c>), each a text of 1 to 128 characters
    /// (<c>WIRE_CAMP_TEXT</c>). The same id may wait twice.
    /// </summary>
    private static void Queue(JsonElement value)
    {
        if (!List(value: value))
        {
            return;
        }

        foreach (JsonElement product in value.EnumerateArray())
        {
            _ = Id(value: product);
        }
    }

    /// <summary>
    /// Requires null or a list of at most 32 objects (<c>WIRE_CAMP_WORKS</c>) with exactly a DefinitionId, a text of
    /// 1 to 128 characters (<c>WIRE_CAMP_TEXT</c>) that is there once, and a Quantity, a whole number
    /// (<c>WIRE_CAMP_NUMBER</c>) from 1 to <see cref="MaximumCount"/> (<c>WIRE_CAMP_WORKS</c>).
    /// </summary>
    private static void Products(JsonElement value)
    {
        if (!List(value: value))
        {
            return;
        }

        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement product in value.EnumerateArray())
        {
            FoundationProtocol.Shape(value: product, names: ["DefinitionId", "Quantity"]);
            string id = Id(value: product.GetProperty(propertyName: "DefinitionId"));
            Require(valid: product.GetProperty(propertyName: "Quantity").ValueKind == JsonValueKind.Number,
                    code: "WIRE_CAMP_NUMBER");
            Count(row: product, name: "Quantity", minimum: 1);
            Require(valid: seen.Add(item: id), code: "WIRE_CAMP_WORKS");
        }
    }

    /// <summary>Is true for a list of at most 32 rows and false for null; every other value is refused.</summary>
    private static bool List(JsonElement value)
    {
        Require(valid: value.ValueKind == JsonValueKind.Null
                || value.ValueKind == JsonValueKind.Array && value.GetArrayLength() <= MaximumList,
                code: "WIRE_CAMP_WORKS");
        return value.ValueKind == JsonValueKind.Array;
    }

    /// <summary>Reads an id: a text of 1 to 128 characters.</summary>
    private static string Id(JsonElement value)
    {
        string text = value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
        Require(valid: text.Length is >= 1 and <= MaximumText, code: "WIRE_CAMP_TEXT");
        return text;
    }

    /// <summary>
    /// Requires the member to be null or a whole number in the range: from 0 to the highest count when none is given.
    /// </summary>
    private static void Count(JsonElement row, string name, int minimum = 0, int maximum = MaximumCount)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        if (value.ValueKind == JsonValueKind.Null)
        {
            return;
        }

        long number = 0;
        Require(valid: value.ValueKind == JsonValueKind.Number && value.TryGetInt64(value: out number),
                code: "WIRE_CAMP_NUMBER");
        Require(valid: number >= minimum && number <= maximum, code: "WIRE_CAMP_WORKS");
    }

    /// <summary>Requires the member to be null, true or false.</summary>
    private static void Flag(JsonElement row, string name)
    {
        Require(valid: row.GetProperty(propertyName: name).ValueKind is JsonValueKind.Null or JsonValueKind.True
                or JsonValueKind.False, code: "WIRE_CAMP_WORKS");
    }

    private static void Require(bool valid, string code)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: code);
        }
    }
}

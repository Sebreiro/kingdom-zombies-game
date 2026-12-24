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
    /// <summary>Gets the eleven members of a Works row in their fixed order.</summary>
    internal static ImmutableArray<string> Fields { get; } =
    [
        "Id", "Inside", "Places", "Alarm", "Workers", "WorkerLimit", "Working", "Wood", "WoodLimit", "Queue",
        "Products",
    ];

    /// <summary>
    /// Validates one Works row or throws an InvalidDataException: exactly the eleven members (<c>WIRE_OBJECT</c>,
    /// <c>WIRE_SHAPE</c>), an id that is a text of 1 to 128 characters (<c>WIRE_CAMP_TEXT</c>), Inside and Places
    /// each null or a whole number (<c>WIRE_CAMP_NUMBER</c>) from 0 (<c>WIRE_CAMP_WORKS</c>), Alarm null, true or
    /// false on any row (<c>WIRE_CAMP_WORKS</c>), and null for every member that no building fills yet
    /// (<c>WIRE_CAMP_WORKS</c>).
    /// </summary>
    internal static void ValidateRow(JsonElement row)
    {
        FoundationProtocol.Shape(value: row, names: [.. Fields]);
        Require(valid: row.GetProperty(propertyName: "Id").ValueKind == JsonValueKind.String,
                code: "WIRE_CAMP_TEXT");
        Require(valid: FoundationProtocol.Text(value: row, name: "Id").Length is >= 1 and <= MaximumText,
                code: "WIRE_CAMP_TEXT");
        Count(row: row, name: "Inside");
        Count(row: row, name: "Places");
        Require(valid: row.GetProperty(propertyName: "Alarm").ValueKind is JsonValueKind.Null or JsonValueKind.True
                or JsonValueKind.False, code: "WIRE_CAMP_WORKS");
        foreach (string name in _later)
        {
            Require(valid: row.GetProperty(propertyName: name).ValueKind == JsonValueKind.Null,
                    code: "WIRE_CAMP_WORKS");
        }
    }

    private const int MaximumText = 128;

    /// <summary>
    /// The members that must still be null, because no building fills them yet. The sawmill and the workshop
    /// each take their names out of this list and add the check of the type to <see cref="ValidateRow"/>, as the
    /// bell did for Alarm.
    /// </summary>
    private static readonly ImmutableArray<string> _later =
            ["Workers", "WorkerLimit", "Working", "Wood", "WoodLimit", "Queue", "Products"];

    /// <summary>Requires the member to be null or a whole number from 0 to the highest int.</summary>
    private static void Count(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        if (value.ValueKind == JsonValueKind.Null)
        {
            return;
        }

        long number = -1;
        Require(valid: value.ValueKind == JsonValueKind.Number && value.TryGetInt64(value: out number),
                code: "WIRE_CAMP_NUMBER");
        Require(valid: number is >= 0 and <= int.MaxValue, code: "WIRE_CAMP_WORKS");
    }

    private static void Require(bool valid, string code)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: code);
        }
    }
}

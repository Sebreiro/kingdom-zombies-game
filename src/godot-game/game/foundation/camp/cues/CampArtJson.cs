using System.Text.Json;
using static KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using static KingdomZombies.Foundation.Camp.Cues.CampCueReadback;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>Strict field readers of the camp art documents; a missing or malformed field throws CAMP_CUE_ART.</summary>
internal static class CampArtJson
{
    internal static JsonElement ArtField(JsonElement parent, string name)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Fail(code: ArtCode, detail: name);
    }

    internal static string ArtText(JsonElement parent, string name)
    {
        JsonElement value = ArtField(parent: parent, name: name);
        return value.ValueKind is JsonValueKind.String && value.GetString() is { Length: > 0 } text ? text
                : throw Fail(code: ArtCode, detail: name);
    }

    internal static double ArtNumber(JsonElement parent, string name)
    {
        JsonElement value = ArtField(parent: parent, name: name);
        return value.ValueKind is JsonValueKind.Number && value.TryGetDouble(value: out double number)
                && double.IsFinite(d: number) ? number : throw Fail(code: ArtCode, detail: name);
    }

    internal static int ArtInteger(JsonElement value, string detail)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out int number) ? number
                : throw Fail(code: ArtCode, detail: detail);
    }

    /// <summary>
    /// Reads a reach in subunits: a whole number of units from 1 to 1000, as the host reads it. A refusal names the
    /// owner and the field, like <c>left.wall.1.interactionRadius</c>.
    /// </summary>
    internal static long ArtReach(JsonElement parent, string name, string owner)
    {
        return parent.ValueKind is JsonValueKind.Object && parent.TryGetProperty(propertyName: name,
                value: out JsonElement value) && value.ValueKind is JsonValueKind.Number
                && value.TryGetInt32(value: out int units) && units is >= 1 and <= MaximumReachUnits
                ? units * SubunitsPerUnit : throw Fail(code: ArtCode, detail: owner + "." + name);
    }

    internal static (int X, int Y) ArtPair(JsonElement value, string detail)
    {
        return value.ValueKind is JsonValueKind.Array && value.GetArrayLength() == 2
                ? (ArtInteger(value: value[0], detail: detail), ArtInteger(value: value[1], detail: detail))
                : throw Fail(code: ArtCode, detail: detail);
    }

    private const int MaximumReachUnits = 1000;
    private const long SubunitsPerUnit = 1000;
}

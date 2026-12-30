using System.Text.Json;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Checks the members of a fight in the row of a character: each one is null or has its exact shape. Their values are
/// checked when the picture reads them.
/// </summary>
internal static class ProtocolFights
{
    internal static void ValidateActor(JsonElement row)
    {
        Optional(row: row, name: "Hit", fields: ["At", "Kind", "Heavy", "Side", "Effect", "Push", "Number"]);
        Optional(row: row, name: "Fall", fields: ["At", "Until", "Side"]);
        Optional(row: row, name: "WindUp", fields: ["Hand", "At", "LandsAt"]);
    }

    private static void Optional(JsonElement row, string name, string[] fields)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        if (value.ValueKind != JsonValueKind.Null)
        {
            FoundationProtocol.Shape(value: value, names: fields);
        }
    }
}

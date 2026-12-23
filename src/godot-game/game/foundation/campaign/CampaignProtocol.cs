using System.Collections.Immutable;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Holds the fields of the public campaign rows and checks them before a view reads them. The checks look at types
/// and ranges only, never at a configuration of the guest: the host decides what is true.
/// </summary>
internal static class CampaignProtocol
{
    /// <summary>Gets the campaign collections in the order in which the host sends them.</summary>
    internal static ImmutableArray<string> Collections { get; } = ["Explored", "Portals"];

    internal static ImmutableArray<string> ExploredFields { get; } = ["Id", "Spans"];
    internal static ImmutableArray<string> PortalFields { get; } = ["Id", "X", "Health", "Maximum", "DestroyedAt"];

    /// <summary>Checks one row of a campaign collection or throws an InvalidDataException with a WIRE_ code.</summary>
    internal static void ValidateRow(string collection, JsonElement row)
    {
        switch (collection)
        {
            case "Explored":
                ValidateExplored(row: row);
                break;
            case "Portals":
                ValidatePortal(row: row);
                break;
            default:
                throw new InvalidDataException(message: "WIRE_CAMPAIGN_COLLECTION");
        }
    }

    /// <summary>
    /// Accepts any whole stage from 0. There is no upper limit, because the stage table of the host may be longer than
    /// the one of the guest.
    /// </summary>
    internal static void ValidateStage(JsonElement clock)
    {
        Require(valid: Integer(value: clock, name: "Stage") is >= 0 and <= int.MaxValue, code: "WIRE_CAMPAIGN_STAGE");
    }

    private const int MaximumText = 128;
    private const int MaximumSpans = 64;

    /// <summary>Accepts pairs of borders from left to right without a shared place. One ID allows one row.</summary>
    private static void ValidateExplored(JsonElement row)
    {
        Shape(value: row, names: ExploredFields);
        JsonElement borders = row.GetProperty(propertyName: "Spans");
        Require(valid: Id(value: row, name: "Id") is "explored" && borders.ValueKind == JsonValueKind.Array
                && borders.GetArrayLength() is >= 2 and <= 2 * MaximumSpans && borders.GetArrayLength() % 2 == 0,
                code: "WIRE_CAMPAIGN_EXPLORED");
        long? before = null;
        for (int at = 0; at < borders.GetArrayLength(); at += 2)
        {
            (long from, long to) = (Whole(number: borders[index: at]), Whole(number: borders[index: at + 1]));
            Require(valid: from <= to && !(from <= before), code: "WIRE_CAMPAIGN_EXPLORED");
            before = to;
        }
    }

    private static void ValidatePortal(JsonElement row)
    {
        Shape(value: row, names: PortalFields);
        _ = (Id(value: row, name: "Id"), Integer(value: row, name: "X"));
        decimal health = Number(value: row, name: "Health");
        decimal maximum = Number(value: row, name: "Maximum");
        long? destroyed = OptionalInteger(value: row, name: "DestroyedAt");
        Require(valid: maximum > 0 && health >= 0 && health <= maximum && (destroyed is null || destroyed >= 0
                && health == 0), code: "WIRE_CAMPAIGN_PORTAL");
    }

    private static void Shape(JsonElement value, ImmutableArray<string> names)
    {
        FoundationProtocol.Shape(value: value, names: ImmutableCollectionsMarshal.AsArray(array: names) ?? []);
    }

    private static void Require(bool valid, string code)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: code);
        }
    }

    private static string Id(JsonElement value, string name)
    {
        string text = FoundationProtocol.Text(value: value, name: name);
        Require(valid: text.Length is >= 1 and <= MaximumText, code: "WIRE_CAMPAIGN_TEXT");
        return text;
    }

    private static long Integer(JsonElement value, string name)
    {
        return Whole(number: value.GetProperty(propertyName: name));
    }

    private static long? OptionalInteger(JsonElement value, string name)
    {
        JsonElement number = value.GetProperty(propertyName: name);
        return number.ValueKind == JsonValueKind.Null ? null : Whole(number: number);
    }

    private static long Whole(JsonElement number)
    {
        long whole = 0;
        Require(valid: number.ValueKind == JsonValueKind.Number && number.TryGetInt64(value: out whole),
                code: "WIRE_CAMPAIGN_NUMBER");
        return whole;
    }

    private static decimal Number(JsonElement value, string name)
    {
        JsonElement number = value.GetProperty(propertyName: name);
        decimal amount = 0;
        Require(valid: number.ValueKind == JsonValueKind.Number && number.TryGetDecimal(value: out amount),
                code: "WIRE_CAMPAIGN_NUMBER");
        return amount;
    }
}

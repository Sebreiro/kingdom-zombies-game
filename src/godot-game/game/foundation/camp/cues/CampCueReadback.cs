using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>Reads the public world rows the camp cues and the art catalog draw from (CAMP_CUE_ROW).</summary>
internal static class CampCueReadback
{
    internal const string RowCode = "CAMP_CUE_ROW";

    internal static Dictionary<string, (decimal X, decimal Y)> Actors(JsonElement world)
    {
        var actors = new Dictionary<string, (decimal X, decimal Y)>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Rows(world: world, name: "Actors"))
        {
            _ = actors.TryAdd(key: Text(row: row, name: "Id"), value: (Decimal(row: row, name: "X"),
                    Decimal(row: row, name: "Y")));
        }

        return actors;
    }

    /// <summary>Requires the named rows' IDs to be unique strings (CAMP_CUE_ROW).</summary>
    internal static void Unique(JsonElement world, string name)
    {
        var seen = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in Rows(world: world, name: name))
        {
            if (!seen.Add(item: Text(row: row, name: "Id")))
            {
                throw Fail(code: RowCode, detail: name);
            }
        }
    }

    internal static decimal? PlantX(JsonElement world, string? id)
    {
        foreach (JsonElement row in Rows(world: world, name: "Plants"))
        {
            if (StringComparer.Ordinal.Equals(x: Text(row: row, name: "Id"), y: id))
            {
                return Decimal(row: row, name: "X");
            }
        }

        return null;
    }

    /// <summary>Gets whether a place lies outside the borders of the camp.</summary>
    internal static bool Outside(JsonElement world, decimal x)
    {
        return x < Decimal(row: world, name: "CampLeft") || x > Decimal(row: world, name: "CampRight");
    }

    internal static CampCueSite ReadSite(JsonElement row)
    {
        long tier = Whole(row: row, name: "Tier");
        long workers = Whole(row: row, name: "Workers");
        long? orderTier = Field(row: row, name: "OrderTier").ValueKind is JsonValueKind.Null ? null
                : Whole(row: row, name: "OrderTier");
        if (tier is < 0 or > 3 || orderTier is < 0 or > 3 || workers is < 0 or > int.MaxValue)
        {
            throw Fail(code: RowCode, detail: "Tier");
        }

        var site = new CampCueSite(id: Text(row: row, name: "Id"),
                kind: Name(row: row, name: "Kind", vocabulary: FoundationCampProtocol.SiteKinds) ?? "",
                side: Name(row: row, name: "Side", vocabulary: FoundationCampProtocol.Sides) ?? "",
                x: Whole(row: row, name: "X"), tier: (int)tier,
                state: Name(row: row, name: "State", vocabulary: FoundationCampProtocol.SiteStates) ?? "",
                health: Number(row: row, name: "Health"), maximum: Number(row: row, name: "Maximum"),
                order: Name(row: row, name: "Order", vocabulary: FoundationCampProtocol.OrderKinds, optional: true),
                orderTier: (int?)orderTier, workDone: Number(row: row, name: "WorkDone"),
                workTotal: Number(row: row, name: "WorkTotal"), workers: (int)workers,
                waiting: Name(row: row, name: "Waiting", vocabulary: FoundationCampProtocol.WaitingReasons,
                        optional: true));
        return Check(site: site);
    }

    internal static ImmutableArray<JsonElement> Rows(JsonElement world, string name)
    {
        if (world.ValueKind is not JsonValueKind.Object
                || !world.TryGetProperty(propertyName: name, value: out JsonElement rows))
        {
            return [];
        }

        return rows.ValueKind is JsonValueKind.Array ? [.. rows.EnumerateArray()] : throw Fail(code: RowCode,
                detail: name);
    }

    internal static JsonElement Field(JsonElement row, string name)
    {
        return row.ValueKind is JsonValueKind.Object && row.TryGetProperty(propertyName: name,
                value: out JsonElement value) ? value : throw Fail(code: RowCode, detail: name);
    }

    internal static string Text(JsonElement row, string name)
    {
        return OptionalText(row: row, name: name) ?? throw Fail(code: RowCode, detail: name);
    }

    internal static string? OptionalText(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind switch
        {
            JsonValueKind.Null => null,
            JsonValueKind.String when value.GetString() is { Length: > 0 } text => text,
            _ => throw Fail(code: RowCode, detail: name),
        };
    }

    internal static string? Name(JsonElement row, string name, ImmutableArray<string> vocabulary,
            bool optional = false)
    {
        string? text = optional ? OptionalText(row: row, name: name) : Text(row: row, name: name);
        return text is null || vocabulary.Contains(item: text, equalityComparer: StringComparer.Ordinal) ? text
                : throw Fail(code: RowCode, detail: name);
    }

    internal static long Whole(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number) ? number
                : throw Fail(code: RowCode, detail: name);
    }

    internal static decimal Decimal(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind is JsonValueKind.Number && value.TryGetDecimal(value: out decimal number) ? number
                : throw Fail(code: RowCode, detail: name);
    }

    internal static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    /// <summary>
    /// Applies the range rules a cue relies on (T-07-123): health travels with a positive maximum, an ordered
    /// site has a positive work total that the work done never exceeds, and a repair has a health reading.
    /// </summary>
    private static CampCueSite Check(CampCueSite site)
    {
        bool health = (site.Health is null) == (site.Maximum is null) && site.Maximum is null or > 0;
        bool work = site.WorkDone is not { } done || site.WorkTotal is not { } total || done <= total;
        bool order = site.Order is null || (site.Order is "Repair" ? site.Health is not null
                : site.WorkTotal is > 0 && site.WorkDone is not null);
        return health && work && order ? site : throw Fail(code: RowCode, detail: site.Id);
    }

    private static double? Number(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        if (value.ValueKind is JsonValueKind.Null)
        {
            return null;
        }

        return value.ValueKind is JsonValueKind.Number && value.TryGetDouble(value: out double number)
                && double.IsFinite(d: number) && number >= 0 ? number : throw Fail(code: RowCode, detail: name);
    }
}

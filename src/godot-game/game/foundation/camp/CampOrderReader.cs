using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Reads the public world rows of the structure-order surfaces (Sites, Actors, Ground and CampEvents) and holds the
/// typed field readers and the error builder. It keeps no state; <see cref="CampOrderLines"/> words what it returns and
/// <see cref="FoundationCampSites"/> builds the view from both. A malformed row fails here with its CAMP_SITE code.
/// </summary>
internal static class CampOrderReader
{
    internal const string RowCode = "CAMP_SITE_ROW";
    internal const string ScopeCode = "CAMP_SITE_SCOPE";

    internal static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    internal static ImmutableArray<JsonElement> Collection(JsonElement? world, string name)
    {
        if (world is not { ValueKind: JsonValueKind.Object } root
                || !root.TryGetProperty(propertyName: name, value: out JsonElement rows))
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

    internal static int Price(JsonElement value)
    {
        long price = Whole(value: value);
        return price is >= 0 and <= int.MaxValue ? (int)price : throw Fail(code: RowCode, detail: "Price");
    }

    internal static CampOrderSite ReadSite(JsonElement row)
    {
        long tier = Whole(value: Field(row: row, name: "Tier"));
        long workers = Whole(value: Field(row: row, name: "Workers"));
        long? orderTier = OptionalWhole(row: row, name: "OrderTier");
        if (tier is < 0 or > Sites.HighestTier || workers is < 0 or > int.MaxValue
                || orderTier is < 0 or > Sites.HighestTier)
        {
            throw Fail(code: RowCode, detail: "Tier");
        }

        var site = new CampOrderSite(id: Text(row: row, name: "Id"),
                kind: Name(row: row, name: "Kind", vocabulary: FoundationCampProtocol.SiteKinds, optional: false)
                        ?? "",
                side: Name(row: row, name: "Side", vocabulary: FoundationCampProtocol.Sides, optional: false) ?? "",
                x: Whole(value: Field(row: row, name: "X")), tier: (int)tier,
                state: Name(row: row, name: "State", vocabulary: FoundationCampProtocol.SiteStates, optional: false)
                        ?? "",
                health: Number(row: row, name: "Health"), maximum: Number(row: row, name: "Maximum"),
                order: Name(row: row, name: "Order", vocabulary: FoundationCampProtocol.OrderKinds, optional: true),
                orderTier: (int?)orderTier, workDone: Number(row: row, name: "WorkDone"),
                workTotal: Number(row: row, name: "WorkTotal"), workers: (int)workers,
                waiting: Name(row: row, name: "Waiting", vocabulary: FoundationCampProtocol.WaitingReasons,
                        optional: true));
        return Check(site: site);
    }

    internal static (decimal X, decimal Y)? Actor(JsonElement? world, string? survivor)
    {
        if (survivor is null)
        {
            return null;
        }

        JsonElement? row = Collection(world: world, name: "Actors").Cast<JsonElement?>().FirstOrDefault(
                predicate: item => item is { } actor && Same(left: OptionalText(row: actor, name: "Id"),
                        right: survivor));
        return row is { } found ? (Decimal(value: Field(row: found, name: "X")),
                Decimal(value: Field(row: found, name: "Y"))) : null;
    }

    internal static long? Ground(JsonElement? world)
    {
        return world is { ValueKind: JsonValueKind.Object } root
                && root.TryGetProperty(propertyName: "Ground", value: out JsonElement ground)
                ? Whole(value: ground) : null;
    }

    internal static bool Openable(CampOrderSite site, HashSet<string> targets)
    {
        bool kind = site.Kind is "Wall" or "Tower" || CampBuildingLines.Owns(kind: site.Kind)
                || site.Kind is "Clearing" && site.State is not "Completed";
        return kind && targets.Contains(item: site.Id);
    }

    internal static ImmutableArray<CampOrderEvent> Events(JsonElement world)
    {
        return [.. Collection(world: world, name: "CampEvents").Select(selector: row => new CampOrderEvent(
                id: Whole(value: Field(row: row, name: "Id")), kind: Text(row: row, name: "Kind"),
                subject: OptionalText(row: row, name: "Subject")))];
    }

    private static string? Name(JsonElement row, string name, ImmutableArray<string> vocabulary, bool optional)
    {
        string? value = optional ? OptionalText(row: row, name: name) : Text(row: row, name: name);
        return value is null || vocabulary.Contains(item: value, equalityComparer: StringComparer.Ordinal) ? value
                : throw Fail(code: RowCode, detail: name);
    }

    private static long Whole(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number) ? number
                : throw Fail(code: RowCode, detail: value.GetRawText());
    }

    private static long? OptionalWhole(JsonElement row, string name)
    {
        JsonElement value = Field(row: row, name: name);
        return value.ValueKind is JsonValueKind.Null ? null : Whole(value: value);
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

    /// <summary>
    /// Applies the range rules a view relies on (T-07-118): health and maximum travel together with a positive
    /// maximum, a work total is positive and never below the work done, an upgrade or rebuild names its target tier,
    /// and a Destroyed row names its last completed tier, which the rebuild button needs (07-20).
    /// </summary>
    private static CampOrderSite Check(CampOrderSite site)
    {
        bool health = (site.Health is null) == (site.Maximum is null) && site.Maximum is null or > 0;
        bool work = site.WorkTotal is null or > 0 && (site.WorkDone is not { } done || site.WorkTotal is not { } total
                || done <= total);
        bool tier = site.Order is not ("Upgrade" or "Rebuild") || site.OrderTier is >= 1;
        return health && work && tier && (site.State is not "Destroyed" || site.Tier >= 1) ? site
                : throw Fail(code: RowCode, detail: site.Id);
    }

    /// <summary>Reads a place of the world. A place beyond the long range, which every site has, is refused.</summary>
    private static decimal Decimal(JsonElement value)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetDecimal(value: out decimal number)
                && number is >= long.MinValue and <= long.MaxValue ? number
                : throw Fail(code: RowCode, detail: value.GetRawText());
    }
}

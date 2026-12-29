using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Reads the committed readback rows into the inventory model: the version a draw records, the nearby targets, the
/// external target, the stash deposit highlight and the items. It keeps no state and sends nothing.
/// </summary>
internal static class InventoryReadback
{
    /// <summary>
    /// Identifies every readback view except status by its scope, token and header text, then its rows: the committed
    /// row stamps with the count of the items inside a container, or the full row text for nearby. A change to the
    /// status view alone never makes a projection stale, and neither does a camp scope change alone: camp rows carry
    /// no stamp and draw nothing in the workspace.
    /// </summary>
    internal static string Version(FoundationRunReadback? readback)
    {
        return string.Join(separator: "|", values: readback?.Views.OrderBy(keySelector: pair => pair.Key,
                comparer: StringComparer.Ordinal).Where(predicate: pair => pair.Key is not ("status" or "camp")).Select(
                        selector: pair => pair.Key + pair.Value.Token.ToString(provider: CultureInfo.InvariantCulture)
                                + pair.Value.Header.GetRawText() + string.Join(separator: ",", values:
                                        pair.Value.Rows.Select(selector: row => pair.Key is "nearby"
                                                ? row.GetRawText() : Drawn(row: row)))) ?? []);
    }

    internal static ImmutableArray<(string kind, string id)> Nearby(ImmutableArray<JsonElement> rows)
    {
        return [.. rows.Select(selector: row => (Text(row: row, field: "Kind"), Text(row: row, field: "Id")))];
    }

    internal static (string kind, string id) ExternalTarget(JsonElement header)
    {
        return (Text(row: header, field: "Kind"), Text(row: header, field: "TargetId"));
    }

    internal static (ImmutableArray<(int x, int y)> cells, int more)? DepositHighlight(
            JsonElement header, (string kind, string id) target, long sequence)
    {
        JsonElement effect = header.GetProperty(propertyName: "Effect");
        if (sequence <= 0 || target.kind is not "Stash" || ExternalTarget(header: header) != target
                || effect.ValueKind != JsonValueKind.Object
                || effect.GetProperty(propertyName: "Sequence").GetInt64() != sequence
                || effect.GetProperty(propertyName: "PageNumber").GetInt32()
                        != header.GetProperty(propertyName: "Page").GetInt32())
        {
            return null;
        }

        int width = header.GetProperty(propertyName: "Width").GetInt32();
        int height = header.GetProperty(propertyName: "Height").GetInt32();
        byte[]? mask = FoundationProtocol.ReadStashEffectMask(body: header, effect: effect);
        if (mask is null)
        {
            return null;
        }

        ImmutableArray<(int x, int y)> cells = [.. Enumerable.Range(start: 0, count: width * height)
                .Where(predicate: index => (mask[index / 8] & (1 << (index % 8))) != 0)
                .Select(selector: index => (x: index % width, y: index / width))];
        return (cells, effect.GetProperty(propertyName: "MorePages").GetInt32());
    }

    internal static InventoryModelItem ReadItem(JsonElement row)
    {
        JsonElement position = row.GetProperty(propertyName: "Location");
        var location = new InventoryModelLocation(kind: Text(row: position, field: "Kind"), targetId: Text(
                row: position, field: "TargetId"), slot: Text(row: position, field: "Slot"),
                gridId: Integer(row: position, field: "GridId"), x: (int?)Integer(row: position, field: "X"),
                y: (int?)Integer(row: position, field: "Y"), rotated: Flag(row: position, field: "Rotated"),
                width: (int?)Integer(row: position, field: "Width"), height: (int?)Integer(
                        row: position, field: "Height"));
        int quantity = row.GetProperty(propertyName: "Quantity").GetInt32();
        int maximum = row.GetProperty(propertyName: "MaxStack").GetInt32();
        decimal weight = row.GetProperty(propertyName: "WeightKilograms").GetDecimal();
        int width = row.GetProperty(propertyName: "FootprintWidth").GetInt32();
        int height = row.GetProperty(propertyName: "FootprintHeight").GetInt32();
        int? storageWidth = (int?)Integer(row: row, field: "StorageWidth");
        int? storageHeight = (int?)Integer(row: row, field: "StorageHeight");
        return new InventoryModelItem(id: row.GetProperty(propertyName: "Id").GetInt64(),
                stamp: Text(row: row, field: "Stamp"),
                definition: Text(row: row, field: "DefinitionId"), name: Text(row: row, field: "Name"),
                icon: Text(row: row, field: "CanonicalIcon"), quantity: quantity, maxStack: maximum, weight: weight,
                condition: Decimal(row: row, field: "Condition"), maximumCondition: Decimal(row: row,
                        field: "MaximumCondition"), width: width, height: height, storageWidth: storageWidth,
                storageHeight: storageHeight,
                equipmentSlot: Text(row: row, field: "EquipmentSlot"), food: Flag(row: row, field: "Food"),
                rotatable: Flag(row: row, field: "Rotatable"), location: location)
        {
            Contents = (int?)Integer(row: row, field: "ContentCount"),
        };
    }

    /// <summary>
    /// Gets what a draw of an item row depends on: its stamp and, for a container, how many items lie inside it. The
    /// stamp of a container does not change when an item goes into it or out of it.
    /// </summary>
    private static string Drawn(JsonElement row)
    {
        return row.GetProperty(propertyName: "Stamp").GetString() + (Integer(row: row, field: "ContentCount")
                is { } count ? ":" + count.ToString(provider: CultureInfo.InvariantCulture) : "");
    }

    private static string Text(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value) ? value.GetString() ?? "" : "";
    }

    private static long? Integer(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number ? value.GetInt64() : null;
    }

    private static decimal? Decimal(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.Number ? value.GetDecimal() : null;
    }

    private static bool Flag(JsonElement row, string field)
    {
        return row.TryGetProperty(propertyName: field, value: out JsonElement value)
                && value.ValueKind is JsonValueKind.True;
    }
}

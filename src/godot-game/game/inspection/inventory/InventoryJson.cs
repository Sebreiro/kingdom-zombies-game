using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Inspection.Inventory;

/// <summary>Reads and compares the strict JSON values of the inventory inspection documents.</summary>
internal static class InventoryJson
{
    internal static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    internal static string Text(JsonElement value, string key)
    {
        string text = value.GetProperty(propertyName: key).GetString()
                ?? throw new InvalidDataException(message: "INVENTORY_TEXT " + key);
        if (text.Length is 0 or > 4096)
        {
            throw new InvalidDataException(message: "INVENTORY_TEXT " + key);
        }

        return text;
    }

    internal static void CheckValue(JsonElement value, ref int count)
    {
        if (++count > 100000)
        {
            throw new InvalidDataException(message: "INVENTORY_DOCUMENT_COUNT");
        }

        if (value.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (!keys.Add(item: property.Name) || property.Name is "__proto__" or "constructor" or "prototype")
                {
                    throw new InvalidDataException(message: "INVENTORY_DOCUMENT_KEY");
                }

                CheckValue(value: property.Value, count: ref count);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            if (value.GetArrayLength() > 4096)
            {
                throw new InvalidDataException(message: "INVENTORY_ARRAY_COUNT");
            }

            foreach (JsonElement child in value.EnumerateArray())
            {
                CheckValue(value: child, count: ref count);
            }
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            string text = value.GetString() ?? "";
            if (text.Length > 4096 || !text.IsNormalized(normalizationForm: NormalizationForm.FormC)
                    || text.Any(predicate: character => char.IsControl(c: character)))
            {
                throw new InvalidDataException(message: "INVENTORY_ENCODING");
            }
        }
        else if (value.ValueKind == JsonValueKind.Number && !double.IsFinite(d: value.GetDouble()))
        {
            throw new InvalidDataException(message: "INVENTORY_NUMBER");
        }
    }

    internal static JsonElement Find(JsonElement rows, string id)
    {
        JsonElement[] matches = [.. rows.EnumerateArray().Where(predicate: row =>
                Same(left: Text(value: row, key: "id"), right: id))];
        if (matches.Length != 1)
        {
            throw new InvalidDataException(message: "INVENTORY_REFERENCE " + id);
        }

        return matches[0];
    }

    internal static void Unique(JsonElement rows)
    {
        if (rows.GetArrayLength() > 256 || rows.EnumerateArray().Select(selector: row => Text(value: row, key: "id"))
                .Distinct(comparer: StringComparer.Ordinal).Count() != rows.GetArrayLength())
        {
            throw new InvalidDataException(message: "INVENTORY_DUPLICATE_ID");
        }
    }
}

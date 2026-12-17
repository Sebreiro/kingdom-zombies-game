using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Inspection.Session;

/// <summary>Reads and compares the strict JSON values of the session inspection documents.</summary>
internal static class SessionJson
{
    internal static void Require(bool condition, string code)
    {
        if (!condition)
        {
            throw new InvalidDataException(message: code);
        }
    }

    internal static string Text(JsonElement value, string key)
    {
        Require(condition: value.TryGetProperty(propertyName: key, value: out JsonElement field)
                && field.ValueKind == JsonValueKind.String, code: "SESSION_TEXT " + key);
        string text = field.GetString() ?? string.Empty;
        Require(condition: text.Length is > 0 and <= 4096 && !text.Any(predicate: char.IsControl),
                code: "SESSION_TEXT " + key);
        return text;
    }

    internal static int Number(JsonElement value, string key, int minimum, int maximum)
    {
        Require(condition: value.TryGetProperty(propertyName: key, value: out JsonElement field)
                && field.TryGetInt32(value: out int _), code: "SESSION_NUMBER " + key);
        int number = field.GetInt32();
        Require(condition: number >= minimum && number <= maximum, code: "SESSION_RANGE " + key);
        return number;
    }

    internal static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    internal static void Check(JsonElement value, ref int count)
    {
        Require(condition: ++count <= 30000, code: "SESSION_DOCUMENT_COUNT");
        if (value.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                Require(condition: keys.Add(item: property.Name), code: "SESSION_DUPLICATE_KEY " + property.Name);
                Check(value: property.Value, count: ref count);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            Require(condition: value.GetArrayLength() <= 256, code: "SESSION_ARRAY_COUNT");
            foreach (JsonElement element in value.EnumerateArray())
            {
                Check(value: element, count: ref count);
            }
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            string text = value.GetString() ?? string.Empty;
            Require(condition: text.Length <= 4096 && !text.Any(predicate: char.IsControl), code: "SESSION_STRING");
        }
        else if (value.ValueKind == JsonValueKind.Number)
        {
            Require(condition: value.TryGetDouble(value: out double number) && double.IsFinite(d: number),
                    code: "SESSION_FINITE");
        }
    }

    internal static void Unique(JsonElement rows)
    {
        Require(condition: rows.ValueKind == JsonValueKind.Array && rows.GetArrayLength() > 0,
                code: "SESSION_EMPTY_SAMPLES");
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in rows.EnumerateArray())
        {
            Require(condition: ids.Add(item: Text(value: row, key: "id")), code: "SESSION_DUPLICATE_ID");
        }
    }

    internal static JsonElement Find(JsonElement rows, string id)
    {
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (Same(left: Text(value: row, key: "id"), right: id))
            {
                return row;
            }
        }
        throw new InvalidDataException(message: "SESSION_ID " + id);
    }
}

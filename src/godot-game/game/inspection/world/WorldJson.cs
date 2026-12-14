using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Inspection.World;

/// <summary>Reads and queries the authored JSON documents of the world preview.</summary>
internal static class WorldJson
{
    internal static JsonElement Read(Func<string, byte[]?> read, string file, string id)
    {
        byte[] source = read(arg: file) ?? throw new InvalidDataException(message: "WORLD_SOURCE_MISSING " + file);
        Require(valid: source.Length is > 0 and <= 4194304, code: "WORLD_DOCUMENT_SIZE");
        using var parsed = JsonDocument.Parse(utf8Json: source, options: new JsonDocumentOptions { MaxDepth = 24 });
        int count = 0;
        ValidateValue(row: parsed.RootElement, count: ref count);
        JsonElement root = parsed.RootElement;
        Require(valid: Same(left: Text(row: root, name: "id"), right: id)
                && Number(row: root, name: "schemaVersion") == 1
                && Number(row: root, name: "version") == 1, code: "WORLD_DOCUMENT_ID");
        return root.Clone();
    }

    internal static void Require(bool valid, string code)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: code);
        }
    }

    internal static JsonElement Find(JsonElement rows, string key, string value)
    {
        foreach (JsonElement row in rows.EnumerateArray())
        {
            if (Same(left: Text(row: row, name: key), right: value))
            {
                return row;
            }
        }

        throw new InvalidDataException(message: "WORLD_REFERENCE " + value);
    }

    internal static JsonElement Part(JsonElement pack, string key)
    {
        return Find(rows: pack.GetProperty(propertyName: "parts"), key: "key", value: key);
    }

    internal static string Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString() ?? throw new InvalidDataException(message: "WORLD_TEXT");
    }

    internal static double Number(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetDouble();
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static void ValidateValue(JsonElement row, ref int count)
    {
        Require(valid: ++count <= 100000, code: "WORLD_DOCUMENT_COUNT");
        if (row.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in row.EnumerateObject())
            {
                Require(valid: keys.Add(item: property.Name), code: "WORLD_DUPLICATE_PROPERTY");
                ValidateValue(row: property.Value, count: ref count);
            }
        }
        else if (row.ValueKind == JsonValueKind.Array)
        {
            Require(valid: row.GetArrayLength() <= 8192, code: "WORLD_ARRAY_SIZE");
            foreach (JsonElement item in row.EnumerateArray())
            {
                ValidateValue(row: item, count: ref count);
            }
        }
        else if (row.ValueKind == JsonValueKind.Number)
        {
            Require(valid: row.TryGetDouble(value: out double value) && double.IsFinite(d: value),
                    code: "WORLD_NUMBER");
        }
        else if (row.ValueKind == JsonValueKind.String)
        {
            string value = row.GetString() ?? string.Empty;
            Require(valid: value.Length <= 65536 && value.IsNormalized(), code: "WORLD_TEXT");
        }
    }
}

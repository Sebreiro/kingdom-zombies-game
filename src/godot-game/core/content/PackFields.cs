using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads and checks single fields of the content pack documents: the bounded UTF-8 JSON parse, required
/// fields, bounded text, rows and integers, stable IDs, byte and hash bindings, and the diagnostic line. A failed
/// check throws a FormatException whose message becomes the diagnostic reason. The messages, exception type and
/// bounds differ from JsonFields, so the two readers stay separate.
/// </summary>
internal static class PackFields
{
    internal static JsonDocument Parse(byte[]? bytes, string path = "")
    {
        if (bytes is null || bytes.Length == 0 || bytes.Length > DocumentLimit(path: path))
        {
            throw new FormatException(message: "document missing/empty/oversized");
        }

        _ = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes: bytes);
        var parsed = JsonDocument.Parse(utf8Json: bytes, options: new JsonDocumentOptions { MaxDepth = 16 });
        try
        {
            Validate(element: parsed.RootElement, limit: ListLimit(path: path));
            return parsed;
        }
        catch
        {
            parsed.Dispose();
            throw;
        }
    }

    internal static JsonElement Required(JsonElement row, string field)
    {
        if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty(propertyName: field,
                value: out JsonElement value))
        {
            throw new FormatException(message: "missing field: " + field);
        }

        return value;
    }

    internal static string Text(JsonElement row, string field)
    {
        JsonElement value = Required(row: row, field: field);
        string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (string.IsNullOrWhiteSpace(value: text) || text.Length > 8192)
        {
            throw new FormatException(message: "nonempty bounded text required: " + field);
        }

        return text;
    }

    internal static JsonElement[] Rows(JsonElement root, string field)
    {
        JsonElement value = Required(row: root, field: field);
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > 1024)
        {
            throw new FormatException(message: "bounded array required: " + field);
        }

        return [.. value.EnumerateArray()];
    }

    internal static void Header(JsonElement root)
    {
        if (Integer(row: root, field: "schemaVersion") != 1
                || !StringComparer.Ordinal.Equals(x: Text(row: root, field: "id"), y: "kingdom-zombies.v0.1")
                || Integer(row: root, field: "version") is <= 0 or > int.MaxValue)
        {
            throw new FormatException(message: "exact pack identity/schema/version required");
        }
    }

    internal static void Stable(string id)
    {
        if (id.Length is 0 or > 128 || id[0] is < 'a' or > 'z'
                || id.Any(predicate: character => !(character is >= 'a' and <= 'z' or >= '0' and <= '9'
                        or '.' or '-')) || id.Contains(value: "..", comparisonType: StringComparison.Ordinal))
        {
            throw new FormatException(message: "canonical exact stable ID required: " + id);
        }
    }

    internal static void CheckBytes(JsonElement row, byte[]? bytes)
    {
        if (bytes is null || bytes.Length is 0 or > MaxResourceBytes
                || Integer(row: row, field: "bytes") != bytes.Length
                || !StringComparer.Ordinal.Equals(x: Text(row: row, field: "sha256"), y: Digest(bytes: bytes)))
        {
            throw new FormatException(message: "resource missing/oversized/bytes/hash mismatch");
        }
    }

    internal static string Digest(byte[]? bytes)
    {
        return bytes is null ? "missing" : Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes));
    }

    internal static long Integer(JsonElement row, string field)
    {
        JsonElement value = Required(row: row, field: field);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(value: out long number))
        {
            throw new FormatException(message: "integer required: " + field);
        }

        return number;
    }

    internal static string Identify(JsonElement row, string field)
    {
        return row.ValueKind == JsonValueKind.Object && row.TryGetProperty(propertyName: field,
                value: out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? "<missing>" : "<missing>";
    }

    internal static string Diagnostic(string id, string path, string field, string value, string reason)
    {
        return id + ": res://" + (path.StartsWith(value: "src/godot-game/", comparisonType: StringComparison.Ordinal)
                ? path["src/godot-game/".Length..] : path) + ", field " + field + ", value " + value + " — " + reason;
    }

    /// <summary>
    /// Gets the most records of one list. The two text tables hold one row for each text of the game and have a higher
    /// bound.
    /// </summary>
    private static int ListLimit(string path)
    {
        return path is "content/text/en.json" or "content/text/expanded.json" ? 4096 : 1024;
    }

    private static void Validate(JsonElement element, int limit)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (!names.Add(item: property.Name))
                {
                    throw new FormatException(message: "duplicate field: " + property.Name);
                }

                Validate(element: property.Value, limit: limit);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            if (element.GetArrayLength() > limit)
            {
                throw new FormatException(message: "collection exceeds " + limit.ToString(
                        provider: CultureInfo.InvariantCulture) + " records");
            }

            foreach (JsonElement child in element.EnumerateArray())
            {
                Validate(element: child, limit: limit);
            }
        }
        else if (element.ValueKind == JsonValueKind.Number && !double.IsFinite(d: element.GetDouble()))
        {
            throw new FormatException(message: "nonfinite number");
        }
    }
}

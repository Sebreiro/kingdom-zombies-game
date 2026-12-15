using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace KingdomZombies.Inspection.Audio;

/// <summary>Bounds, reads and compares the strict JSON values and hashes of the audio documents.</summary>
internal static class AudioJson
{
    internal static string Text(JsonElement value, string key)
    {
        return value.GetProperty(propertyName: key).GetString() ?? throw new InvalidDataException(message: key);
    }

    internal static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    internal static int Number(JsonElement value, string key)
    {
        return value.GetProperty(propertyName: key).GetInt32();
    }

    internal static string Hash(byte[] bytes)
    {
        return Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes));
    }

    internal static void Require(bool valid, string file, string field, string value, string reason)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: file + ", field " + field + ", value " + value + " — " + reason);
        }
    }

    internal static JsonElement Parse(byte[]? bytes, string file)
    {
        Require(valid: bytes is { Length: > 0 and <= 1_048_576 }, file: file, field: "bytes", value: "read",
                reason: "missing or oversized document");
        using var document = JsonDocument.Parse(utf8Json: bytes ?? [], options: new JsonDocumentOptions
        {
            MaxDepth = 32,
        });
        Unique(value: document.RootElement, file: file);
        return document.RootElement.Clone();
    }

    private static void Unique(JsonElement value, string file)
    {
        if (value.ValueKind is JsonValueKind.Object)
        {
            var names = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                Require(valid: names.Add(item: property.Name), file: file, field: property.Name,
                        value: property.Value.GetRawText(), reason: "duplicate field");
                Unique(value: property.Value, file: file);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            Require(valid: value.GetArrayLength() <= 512, file: file, field: "array", value: "count",
                    reason: "array exceeds512");
            foreach (JsonElement child in value.EnumerateArray())
            {
                Unique(value: child, file: file);
            }
        }
    }
}

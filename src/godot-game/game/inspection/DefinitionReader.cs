using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Inspection;

/// <summary>
/// Reads one content definition document from its bytes. The document must be at most one mebibyte of JSON without
/// a byte order mark, repeat no key, hold only finite numbers, and declare schema version 1, version 1 and the
/// expected id. It touches no engine state, so the hub and the game both read their definitions through it.
/// </summary>
internal static class DefinitionReader
{
    internal static JsonElement Read(byte[] bytes, string expectedId)
    {
        if (bytes.Length is 0 or > MaxBytes || bytes[0] == ByteOrderMark)
        {
            throw new InvalidDataException(message: "CHARACTER_DEFINITION_SIZE");
        }

        using var document = JsonDocument.Parse(utf8Json: bytes, options: new JsonDocumentOptions { MaxDepth = 24 });
        JsonElement root = document.RootElement;
        Validate(value: root);
        if (root.GetProperty(propertyName: "schemaVersion").GetInt32() != 1
                || root.GetProperty(propertyName: "version").GetInt32() != 1
                || !StringComparer.Ordinal.Equals(x: root.GetProperty(propertyName: "id").GetString(), y: expectedId))
        {
            throw new InvalidDataException(message: "CHARACTER_DEFINITION_ID");
        }

        return root.Clone();
    }

    private const int MaxBytes = 1048576;
    private const byte ByteOrderMark = 239;

    private static void Validate(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (!keys.Add(item: property.Name))
                {
                    throw new InvalidDataException(message: "CHARACTER_DUPLICATE_KEY");
                }

                Validate(value: property.Value);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement element in value.EnumerateArray())
            {
                Validate(value: element);
            }
        }
        else if (value.ValueKind is JsonValueKind.Number && !double.IsFinite(d: value.GetDouble()))
        {
            throw new InvalidDataException(message: "CHARACTER_NONFINITE");
        }
    }
}

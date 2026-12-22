using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace KingdomZombies.Verification.Tests;
/// <summary>Reads repository JSON objects with a size limit, strict UTF-8 and duplicate-key rejection.</summary>
internal static class BoundedJson
{
    /// <summary>The general size limit, in bytes, of every JSON file read through <see cref="Read"/>.</summary>
    internal const long SizeLimit = 4_000_000;
    /// <summary>Reads a repository-relative JSON object within its size limit (see <see cref="RequireSize"/>) and
    /// with strict parsing.</summary>
    internal static JsonObject Read(string relative)
    {
        string file = Path.Combine(path1: ProofProtocol.Root, path2: relative);
        RequireSize(relative: relative, length: new FileInfo(fileName: file).Length);
        return Parse(bytes: File.ReadAllBytes(path: file));
    }

    /// <summary>Parses strict UTF-8 JSON, rejecting duplicate property names and non-object roots.</summary>
    internal static JsonObject Parse(byte[] bytes)
    {
        string text = _strictUtf8.GetString(bytes: bytes);
        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 64 });
        CheckProperties(element: document.RootElement);
        return JsonNode.Parse(json: text) as JsonObject ?? throw new InvalidDataException(
                message: "JSON_OBJECT_REQUIRED");
    }

    /// <summary>Throws <c>JSON_SIZE_LIMIT</c> when a file of <paramref name="length"/> bytes exceeds
    /// <see cref="SizeLimit"/>.</summary>
    internal static void RequireSize(string relative, long length)
    {
        if (length > SizeLimit)
        {
            throw new InvalidDataException(message: "JSON_SIZE_LIMIT");
        }
    }

    private static readonly UTF8Encoding _strictUtf8 = new(encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);
    private static void CheckProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (!names.Add(item: property.Name))
                {
                    throw new InvalidDataException(message: "JSON_DUPLICATE: " + property.Name);
                }

                CheckProperties(element: property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in element.EnumerateArray())
            {
                CheckProperties(element: item);
            }
        }
    }
}

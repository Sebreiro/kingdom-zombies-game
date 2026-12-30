using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KingdomZombies.Core;

namespace KingdomZombies.Inspection.Data;

/// <summary>Reads, bounds and compares the strict JSON documents and text values of the data/text inspection.</summary>
internal static class DataTextJson
{
    internal static JsonElement Parse(byte[] bytes, string file)
    {
        Require(valid: bytes.Length > 0 && bytes.Length <= ContentPack.DocumentLimit(path: file) && bytes[0] != 239,
                reason: file + " bytes bound/BOM");
        string text;
        try
        {
            text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                    .GetString(bytes: bytes);
        }
        catch (DecoderFallbackException error)
        {
            throw new InvalidDataException(message: file + ", field bytes, value invalid UTF-8 — " + error.Message,
                    innerException: error);
        }
        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 24 });
        int count = 0;
        Check(value: document.RootElement, count: ref count);
        return document.RootElement.Clone();
    }

    internal static string Documentation(JsonElement value)
    {
        int expected = value.GetProperty(propertyName: "uncompressedBytes").GetInt32();
        Require(valid: expected is > 0 and <= 16777216, reason: "documentation decoded bound");
        byte[] compressed = Convert.FromBase64String(s: Text(value: value, key: "gzipBase64"));
        using var input = new MemoryStream(buffer: compressed);
        using var gzip = new GZipStream(stream: input, mode: CompressionMode.Decompress);
        using var output = new MemoryStream(capacity: expected);
        byte[] chunk = new byte[8192];
        int count;
        while ((count = gzip.Read(buffer: chunk, offset: 0, count: chunk.Length)) > 0)
        {
            Require(valid: output.Length + count <= expected, reason: "documentation expanded size");
            output.Write(buffer: chunk, offset: 0, count: count);
        }

        byte[] bytes = output.ToArray();
        Require(valid: bytes.Length == expected && Same(left: Digest(bytes: bytes),
                right: Text(value: value, key: "sha256")), reason: "documentation decoded hash/size");
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes: bytes);
    }

    internal static string Text(JsonElement value, string key)
    {
        return value.GetProperty(propertyName: key).GetString()
                ?? throw new InvalidDataException(message: "data/text string " + key);
    }

    internal static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    internal static string Digest(byte[] bytes)
    {
        return Convert.ToHexStringLower(inArray: SHA256.HashData(source: bytes));
    }

    internal static void Require(bool valid, string reason)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: reason);
        }
    }

    private static void Check(JsonElement value, ref int count)
    {
        Require(valid: ++count <= 100000, reason: "data/text node bound");
        if (value.ValueKind is JsonValueKind.Object)
        {
            var keys = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonProperty property in value.EnumerateObject())
            {
                Require(valid: keys.Add(item: property.Name) && property.Name is not "__proto__"
                        and not "constructor" and not "prototype", reason: "duplicate/unsafe field " + property.Name);
                Check(value: property.Value, count: ref count);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in value.EnumerateArray())
            {
                Check(value: item, count: ref count);
            }
        }
        else if (value.ValueKind is JsonValueKind.String)
        {
            string text = value.GetString() ?? "";
            Require(valid: text.Length <= 1048576 && text.IsNormalized(normalizationForm: NormalizationForm.FormC),
                    reason: "data/text string identity");
        }
        else if (value.ValueKind is JsonValueKind.Number)
        {
            Require(valid: value.TryGetDouble(value: out double number) && double.IsFinite(d: number),
                    reason: "data/text finite number");
        }
    }
}

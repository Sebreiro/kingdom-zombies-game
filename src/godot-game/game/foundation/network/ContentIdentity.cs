using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Makes one identity of the pictures, sounds and tables that every player of a session must have alike. The rules are
/// not in it, because the host sends its own, and the texts are not in it, because each player reads his own.
/// </summary>
internal static class ContentIdentity
{
    internal const string IndexPath = "res://content/pack-index.json";

    /// <summary>
    /// Gets the identity in lower-case hex digits. The hash goes over the path and the hash of each counted file in
    /// ordinal order. A wrong index is refused with an <see cref="InvalidDataException"/>.
    /// </summary>
    internal static string Of(ReadOnlySpan<byte> packIndex)
    {
        string[] lines = Lines(packIndex: packIndex);
        return Convert.ToHexStringLower(inArray: SHA256.HashData(source: Encoding.UTF8.GetBytes(
                s: string.Concat(values: lines.Select(selector: line => line + "\n")))));
    }

    /// <summary>Gets the line of each counted file: its path, a space and its hash.</summary>
    internal static string[] Lines(ReadOnlySpan<byte> packIndex)
    {
        try
        {
            using var document = JsonDocument.Parse(utf8Json: packIndex.ToArray());
            string[] lines = [.. document.RootElement.GetProperty(propertyName: "files").EnumerateArray()
                    .Select(selector: file => (path: FoundationProtocol.Text(value: file, name: "path"),
                            role: FoundationProtocol.Text(value: file, name: "role"),
                            hash: FoundationProtocol.Text(value: file, name: "sha256")))
                    .Where(predicate: file => file.role is "runtime" && Counts(path: file.path))
                    .Select(selector: file => file.path + " " + file.hash)
                    .Order(comparer: StringComparer.Ordinal)];
            return lines.Length > 0 ? lines : throw new InvalidDataException(message: "CONTENT_IDENTITY_EMPTY");
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException
                or System.Collections.Generic.KeyNotFoundException)
        {
            throw new InvalidDataException(message: "CONTENT_IDENTITY_INDEX", innerException: error);
        }
    }

    private const string Inspection = "src/godot-game/inspection/";
    private const string Content = "src/godot-game/content/";

    /// <summary>What else the content folder holds: rules, texts, tests and lists of the tools.</summary>
    private static readonly string[] _left =
    [
        "config/", "text/", "schema/", "fixtures/", "expected-obligations.json", "packs/text-data.json",
        "packs/delivery.json", "packs/compatibility.json",
    ];

    private static bool Counts(string path)
    {
        return !path.StartsWith(value: Inspection, comparisonType: StringComparison.Ordinal)
                && !_left.Any(predicate: name => path.StartsWith(value: Content + name,
                        comparisonType: StringComparison.Ordinal));
    }
}

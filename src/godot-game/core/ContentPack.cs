using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Text.Json;
using static KingdomZombies.Core.Content.CompletedIndexReader;
using static KingdomZombies.Core.Content.ContentCensus;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.Content.ShardIndexReader;

namespace KingdomZombies.Core;

/// <summary>Publishes detached validated pack definitions and an independent, complete required census.</summary>
public sealed class ContentPack
{
    /// <summary>Maximum accepted document bytes before parsing.</summary>
    public const int MaxDocumentBytes = 1_048_576;
    /// <summary>Maximum accepted resource bytes before hashing or native decode.</summary>
    public const int MaxResourceBytes = 16_777_216;
    /// <summary>Canonical independent packaged expectation input.</summary>
    public const string ExpectedPath = "content/expected-obligations.json";
    /// <summary>Authenticates the approved independent names, sources and complete census.</summary>
    public const string ExpectedSha256 = "a4d9243bda1b512b59c189a3bdc48a7cccc8171a218bbfc5ae16b00274f2fda5";

    /// <summary>Immutable definitions keyed by exact output identity with explicit obligation mappings.</summary>
    public IReadOnlyDictionary<string, JsonElement> Entries { get; }
    /// <summary>All180 required IDs, with authenticated names or an explicit unavailable-metadata reason.</summary>
    public IReadOnlyDictionary<string, string> Expected { get; }
    /// <summary>Ordered file, field, value and reason diagnostics outside metadata disclosure.</summary>
    public IReadOnlyList<string> Diagnostics { get; }
    /// <summary>Completion requires separate current native, listening and judgment acceptance.</summary>
    public string Status { get; } = "Pack incomplete — acceptance pending 04-32/04-33";

    /// <summary>
    /// Gets the most bytes that one document may have. Two documents that carry more than their own table have a
    /// higher bound: the common pack and the presentation numbers, which hold their own field documentation.
    /// </summary>
    public static int DocumentLimit(string path)
    {
        return path is "content/packs/common.json" or "content/config/presentation.json"
                ? 2_097_152 : MaxDocumentBytes;
    }

    /// <summary>Translates only the exact authored project prefix into a canonical portable resource key.</summary>
    public static string ResourcePath(string path)
    {
        ArgumentNullException.ThrowIfNull(argument: path);
        const string Prefix = "src/godot-game/";
        if (!path.StartsWith(value: Prefix, comparisonType: StringComparison.Ordinal))
        {
            throw new FormatException(message: "path requires exact src/godot-game/ prefix: " + path);
        }

        string relative = path[Prefix.Length..];
        string[] canonical = ["assets/ui/LiberationSans.ttf", "assets/ui/Fallback.ttf",
            "assets/ui/PerfectDOSVGA437.ttf", "assets/ui/InspectionTheme.tres",
            "inspection/ItemsWeaponsPreview.tscn", "inspection/ItemsWearablesPreview.tscn"];
        if (canonical.Contains(value: relative, comparer: StringComparer.Ordinal))
        {
            return relative;
        }

        if (canonical.Contains(value: relative, comparer: StringComparer.OrdinalIgnoreCase))
        {
            throw new FormatException(message: "exact ordinal canonical resource identity required: " + path);
        }

        if (relative.Length is 0 or > 240 || relative.Any(predicate: character =>
                !(character is >= 'a' and <= 'z' or >= '0' and <= '9' or '/' or '.' or '-' or '_'))
                || relative.Split(separator: '/').Any(predicate: part => part.Length == 0 || part is "." or ".."
                        || part.EndsWith(value: '.')))
        {
            throw new FormatException(message: "canonical relative path required: " + path);
        }

        return relative;
    }

    /// <summary>Enumerates canonical declared reads; invalid rows remain diagnostic loader inputs.</summary>
    public static IReadOnlyList<string> Paths(byte[]? index)
    {
        var paths = new SortedSet<string>(comparer: StringComparer.Ordinal);
        try
        {
            using JsonDocument parsed = Parse(bytes: index);
            JsonElement root = parsed.RootElement;
            Header(root: root);
            if (root.TryGetProperty(propertyName: "model", value: out JsonElement model)
                    && model.ValueKind is JsonValueKind.String && model.GetString() is "completed-shards-v1")
            {
                return [.. Rows(root: root, field: "files").Where(predicate: row =>
                        Text(row: row, field: "role") is "runtime").Select(selector: row =>
                                ResourcePath(path: Text(row: row, field: "path")))
                        .Distinct(comparer: StringComparer.Ordinal).Order(comparer: StringComparer.Ordinal)];
            }

            foreach (JsonElement row in Rows(root: root, field: "shards").Concat(
                    second: Rows(root: root, field: "outputs")))
            {
                try
                {
                    paths.Add(item: ResourcePath(path: Text(row: row, field: "path")));
                }
                catch (FormatException)
                {
                    continue;
                }
            }
        }
        catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
        {
            return [];
        }

        return [.. paths];
    }

    /// <summary>Validates independent inputs without allowing one bad shard to suppress another valid output.</summary>
    public static ContentPack Load(byte[]? index, byte[]? expectations, Func<string, byte[]?> read)
    {
        ArgumentNullException.ThrowIfNull(argument: read);
        var entries = new Dictionary<string, JsonElement>(comparer: StringComparer.Ordinal);
        Dictionary<string, string> expected = Census();
        var errors = new List<string>();
        ReadExpected(bytes: expectations, expected: expected, errors: errors);
        try
        {
            using JsonDocument parsed = Parse(bytes: index);
            JsonElement root = parsed.RootElement;
            Header(root: root);
            CheckExpectedReference(root: root, errors: errors);
            if (root.TryGetProperty(propertyName: "model", value: out JsonElement model)
                    && model.ValueKind is JsonValueKind.String && model.GetString() is "completed-shards-v1")
            {
                ReadCompleted(root: root, read: read, entries: entries, expected: expected, errors: errors);
            }
            else
            {
                Dictionary<string, JsonElement> shards = ReadShards(root: root, read: read, errors: errors);
                ReadOutputs(root: root, shards: shards, read: read, entries: entries, expected: expected,
                        errors: errors);
            }
        }
        catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
        {
            errors.Add(item: Diagnostic(id: "pack", path: "content/pack-index.json", field: "$",
                    value: "index", reason: error.Message));
        }

        foreach (string id in expected.Keys)
        {
            errors.Add(item: Diagnostic(id: id, path: ExpectedPath, field: "acceptance", value: id,
                    reason: "Incomplete obligation; current production/native/listening/judgment evidence required"));
        }

        return new ContentPack(entries: entries, expected: expected, errors: errors);
    }

    /// <summary>Returns zero/one/many output IDs matching category, status and ordinal search.</summary>
    public IReadOnlyList<string> Search(string query, string category, string status)
    {
        return [.. Entries.Where(predicate: pair => (category.Length == 0 || Mappings(entry: pair.Value)
                .Any(predicate: id => StringComparer.Ordinal.Equals(x: Category(id: id), y: category)))
                && (status.Length == 0 || StringComparer.Ordinal.Equals(x: status, y: "Partial"))
                && (pair.Key.Contains(value: query, comparisonType: StringComparison.OrdinalIgnoreCase)
                        || Text(row: pair.Value, field: "name").Contains(value: query,
                                comparisonType: StringComparison.OrdinalIgnoreCase)))
                .Select(selector: pair => pair.Key).Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Maps required IDs to the six common inspection categories without renaming identities.</summary>
    public static string Category(string id)
    {
        return id.Split(separator: '-')[0] switch
        {
            "CH" or "AN" => "Characters",
            "IT" => "Items",
            "BL" or "EN" or "FX" => "Buildings/world",
            "UI" => "UI",
            "AU" => "Audio",
            "DT" or "TXT" => "Data/text",
            _ => "Unknown",
        };
    }

    /// <summary>Reads explicit shared obligation mappings, preserving each distinct obligation identity.</summary>
    public static IReadOnlyList<string> Mappings(JsonElement entry)
    {
        return [.. Rows(root: entry, field: "obligations").Select(selector: row => Text(row: row, field: "id"))];
    }

    private ContentPack(Dictionary<string, JsonElement> entries, Dictionary<string, string> expected,
            List<string> errors)
    {
        Entries = new ReadOnlyDictionary<string, JsonElement>(dictionary: entries);
        Expected = new ReadOnlyDictionary<string, string>(dictionary: expected);
        Diagnostics = Array.AsReadOnly(array: errors.Distinct(comparer: StringComparer.Ordinal)
                .Order(comparer: StringComparer.Ordinal).ToArray());
    }
}

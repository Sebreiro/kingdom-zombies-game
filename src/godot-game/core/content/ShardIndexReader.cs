using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Reads the shard model of the pack index: each declared shard document, then each output definition with
/// its shard resource binding and obligation mappings. A bad shard or output becomes a diagnostic and hides no
/// other.
/// </summary>
internal static class ShardIndexReader
{
    internal static Dictionary<string, JsonElement> ReadShards(JsonElement root, Func<string, byte[]?> read,
            List<string> errors)
    {
        var result = new Dictionary<string, JsonElement>(comparer: StringComparer.Ordinal);
        JsonElement[] rows = Rows(root: root, field: "shards");
        string[] duplicates = [.. rows.GroupBy(keySelector: row => Identify(row: row, field: "id"),
                comparer: StringComparer.Ordinal).Where(predicate: group => group.Count() > 1)
                .Select(selector: group => group.Key)];
        foreach (JsonElement row in rows.OrderBy(keySelector: row => Identify(row: row, field: "id"),
                comparer: StringComparer.Ordinal))
        {
            string id = Identify(row: row, field: "id"), path = Identify(row: row, field: "path");
            try
            {
                Stable(id: id);
                if (duplicates.Contains(value: id, comparer: StringComparer.Ordinal))
                {
                    throw new FormatException(message: "duplicate shard ID");
                }

                string key = ResourcePath(path: path);
                if (!key.StartsWith(value: "content/packs/", comparisonType: StringComparison.Ordinal))
                {
                    throw new FormatException(message: "declared shard must be in content/packs/");
                }

                byte[]? bytes = read(arg: key);
                CheckBytes(row: row, bytes: bytes);
                using JsonDocument parsed = Parse(bytes: bytes, path: key);
                JsonElement shard = parsed.RootElement;
                if (!StringComparer.Ordinal.Equals(x: Text(row: shard, field: "id"), y: id)
                        || Integer(row: shard, field: "schemaVersion") != 1)
                {
                    throw new FormatException(message: "shard identity/schema mismatch");
                }

                result.Add(key: id, value: shard.Clone());
            }
            catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
            {
                errors.Add(item: Diagnostic(id: id, path: path, field: "shards", value: row.GetRawText(),
                        reason: error.Message));
            }
        }

        return result;
    }

    internal static void ReadOutputs(JsonElement root, Dictionary<string, JsonElement> shards,
            Func<string, byte[]?> read, Dictionary<string, JsonElement> entries,
            Dictionary<string, string> expected, List<string> errors)
    {
        JsonElement[] rows = Rows(root: root, field: "outputs");
        string[] duplicates = [.. rows.GroupBy(keySelector: row => Identify(row: row, field: "id"),
                comparer: StringComparer.Ordinal).Where(predicate: group => group.Count() > 1)
                .Select(selector: group => group.Key)];
        foreach (JsonElement row in rows.OrderBy(keySelector: row => Identify(row: row, field: "id"),
                comparer: StringComparer.Ordinal))
        {
            string id = Identify(row: row, field: "id"), path = Identify(row: row, field: "path");
            try
            {
                Stable(id: id);
                string key = ResourcePath(path: path);
                if (duplicates.Contains(value: id, comparer: StringComparer.Ordinal)
                        || !shards.TryGetValue(key: Text(row: row, field: "shard"), value: out JsonElement shard))
                {
                    throw new FormatException(message: "duplicate output ID or unavailable declared shard");
                }

                string[] mappings = [.. Mappings(entry: row)];
                if (mappings.Length == 0 || mappings.Distinct(comparer: StringComparer.Ordinal).Count()
                        != mappings.Length || mappings.Any(predicate: mapped => !expected.ContainsKey(key: mapped)))
                {
                    throw new FormatException(message: "unknown/duplicate/empty obligation ID mapping");
                }

                JsonElement[] resources = Rows(root: shard, field: "resources");
                JsonElement[] matches = [.. resources.Where(predicate: item => StringComparer.Ordinal.Equals(
                        x: Identify(row: item, field: "id"), y: id))];
                if (matches.Length != 1 || !StringComparer.Ordinal.Equals(x: Text(row: matches[0], field: "path"),
                        y: key) || !StringComparer.Ordinal.Equals(x: Text(row: matches[0], field: "sha256"),
                                y: Text(row: row, field: "sha256")))
                {
                    throw new FormatException(message: "exact independent shard resource binding required");
                }

                CheckBytes(row: row, bytes: read(arg: key));
                entries.Add(key: id, value: row.Clone());
            }
            catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
            {
                errors.Add(item: Diagnostic(id: id, path: path, field: "outputs", value: row.GetRawText(),
                        reason: error.Message));
            }
        }
    }
}

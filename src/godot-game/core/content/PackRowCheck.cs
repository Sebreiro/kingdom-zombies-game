using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using static KingdomZombies.Core.Content.CompletedIndexReader;
using static KingdomZombies.Core.Content.ObligationContracts;
using static KingdomZombies.Core.Content.ObligationSelectors;
using static KingdomZombies.Core.Content.ObligationSources;
using static KingdomZombies.Core.Content.PackFields;
using static KingdomZombies.Core.Content.PackLinkCheck;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Checks each output row of the completed pack index against its definition document: obligation
/// identity, version, typed source contract, ordered definition selectors and the dependency closure.
/// </summary>
internal static class PackRowCheck
{
    internal static void CompletedRows(JsonElement root, Dictionary<string, JsonElement> files,
            Dictionary<string, JsonElement> documents, Dictionary<string, JsonElement> entries,
            Dictionary<string, string> expected, List<string> errors)
    {
        var closures = new Dictionary<string, HashSet<string>>(comparer: StringComparer.Ordinal);
        JsonElement[] outputs = Rows(root: root, field: "outputs");
        string[] duplicates = [.. outputs.GroupBy(keySelector: row => Identify(row: row, field: "id"),
                comparer: StringComparer.Ordinal).Where(predicate: group => group.Count() > 1)
                .Select(selector: group => group.Key)];
        foreach (JsonElement row in outputs.OrderBy(keySelector: row => Identify(row: row, field: "id"),
                comparer: StringComparer.Ordinal))
        {
            string id = Identify(row: row, field: "id");
            try
            {
                if (!expected.ContainsKey(key: id) || duplicates.Contains(value: id, comparer: StringComparer.Ordinal)
                        || !Mappings(entry: row).SequenceEqual(second: new[] { id }, comparer: StringComparer.Ordinal))
                {
                    throw new FormatException(message: "exact independent unique obligation identity required");
                }

                CompletedVersion(row: row);
                string file = Text(row: row, field: "file");
                if (!files.TryGetValue(key: file, value: out JsonElement reference)
                        || !documents.TryGetValue(key: file, value: out JsonElement definition))
                {
                    throw new FormatException(message: "actual named completed definition unavailable");
                }

                CompletedDefinition(row: row, definition: definition, reference: reference);
                CompletedDependencies(row: row, files: files, documents: documents, closures: closures);
                var detached = row.EnumerateObject().ToDictionary(keySelector: property => property.Name,
                        elementSelector: property => (object)property.Value.Clone(), comparer: StringComparer.Ordinal);
                detached["path"] = Text(row: reference, field: "path");
                detached["sha256"] = Text(row: reference, field: "sha256");
                detached["sourceStatus"] = "runtime-definition-validated; authoring source proof separate";
                entries.Add(key: id, value: JsonSerializer.SerializeToElement(value: detached));
            }
            catch (Exception error) when (error is FormatException or JsonException or DecoderFallbackException)
            {
                errors.Add(item: Diagnostic(id: id, path: "content/pack-index.json", field: "outputs",
                        value: row.GetRawText(), reason: error.Message));
            }
        }
    }

    private static void CompletedDependencies(JsonElement row, Dictionary<string, JsonElement> files,
            Dictionary<string, JsonElement> documents, Dictionary<string, HashSet<string>> closures)
    {
        JsonElement[] values = Rows(root: row, field: "dependencies");
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement value in values)
        {
            string id = value.ValueKind is JsonValueKind.String ? value.GetString() ?? "" : "";
            if (!ids.Add(item: id) || !files.ContainsKey(key: id))
            {
                throw new FormatException(message: "duplicate or unavailable exact completed dependency");
            }
        }

        string shared = Text(row: row, field: "sharedFileId");
        if (!ids.Contains(item: Text(row: row, field: "file")) || !StringComparer.Ordinal.Equals(x: shared,
                y: "shared." + Text(row: row, field: "file")))
        {
            throw new FormatException(message: "explicit shared completed file identity required");
        }

        string primary = Text(row: row, field: "file");
        if (!closures.TryGetValue(key: primary, value: out HashSet<string>? closure))
        {
            closure = CompletedClosure(file: primary, files: files, documents: documents);
            closures.Add(key: primary, value: closure);
        }

        var required = new HashSet<string>(collection: closure, comparer: StringComparer.Ordinal);
        string owner = Text(row: row, field: "id");
        foreach (JsonElement file in files.Values)
        {
            if (CompletedLibrary(id: owner, file: file))
            {
                required.Add(item: Text(row: file, field: "id"));
            }
        }

        if (!ids.SetEquals(other: required) || !values.Select(selector: value => value.GetString() ?? "")
                .SequenceEqual(second: required.Order(comparer: StringComparer.Ordinal),
                        comparer: StringComparer.Ordinal))
        {
            throw new FormatException(message: "exact ordered actual source dependency closure required");
        }

        JsonElement acceptance = Required(row: row, field: "acceptance");
        if (Required(row: acceptance, field: "accepted").ValueKind is not JsonValueKind.False
                || Text(row: acceptance, field: "native") is not "pending"
                || Text(row: acceptance, field: "judgment") is not "pending"
                || Text(row: acceptance, field: "listening") is not "pending" and not "not-applicable")
        {
            throw new FormatException(message: "source model cannot confer future acceptance");
        }
    }

    private static HashSet<string> CompletedClosure(string file, Dictionary<string, JsonElement> files,
            Dictionary<string, JsonElement> documents)
    {
        var required = new HashSet<string>(comparer: StringComparer.Ordinal);
        var pending = new Queue<string>();
        var paths = files.Values.ToDictionary(keySelector: row => Text(row: row, field: "path"),
                elementSelector: row => Text(row: row, field: "id"), comparer: StringComparer.Ordinal);
        pending.Enqueue(item: file);
        while (pending.TryDequeue(result: out string? current))
        {
            if (!required.Add(item: current) || !documents.TryGetValue(key: current, value: out JsonElement value))
            {
                continue;
            }

            var references = new HashSet<string>(comparer: StringComparer.Ordinal);
            CompletedReferencedFiles(value: value, paths: paths, references: references);
            foreach (string reference in references)
            {
                pending.Enqueue(item: reference);
            }
        }

        return required;
    }

    private static void CompletedReferencedFiles(JsonElement value, Dictionary<string, string> paths,
            HashSet<string> references)
    {
        if (value.ValueKind is JsonValueKind.String)
        {
            string path = CompletedBoundPath(path: value.GetString() ?? "");
            if (!path.StartsWith(value: "src/godot-game/", comparisonType: StringComparison.Ordinal)
                    && !path.StartsWith(value: "production/phase4/", comparisonType: StringComparison.Ordinal)
                    && !path.StartsWith(value: "docs/content/", comparisonType: StringComparison.Ordinal)
                    && !path.StartsWith(value: "tools/phase4/", comparisonType: StringComparison.Ordinal))
            {
                return;
            }

            if (paths.TryGetValue(key: path, value: out string? id))
            {
                references.Add(item: id);
            }
            else
            {
                foreach ((string candidate, string identity) in paths)
                {
                    if (path.StartsWith(value: candidate + "/", comparisonType: StringComparison.Ordinal)
                            || path.StartsWith(value: candidate + "#", comparisonType: StringComparison.Ordinal))
                    {
                        references.Add(item: identity);
                    }
                }
            }
        }
        else if (value.ValueKind is JsonValueKind.Object)
        {
            foreach (JsonProperty child in value.EnumerateObject())
            {
                CompletedReferencedFiles(value: child.Value, paths: paths, references: references);
            }
        }
        else if (value.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement child in value.EnumerateArray())
            {
                CompletedReferencedFiles(value: child, paths: paths, references: references);
            }
        }
    }

    private static bool CompletedLibrary(string id, JsonElement file)
    {
        string path = Text(row: file, field: "path");
        return id switch
        {
            "DT-19" => Text(row: file, field: "role") is not "runtime",
            "DT-20" => path.Contains(value: "/animation/", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/bodies-", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/corpses-wildlife", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/guards", comparisonType: StringComparison.Ordinal),
            "DT-21" => path.Contains(value: "/world/", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/main-buildings", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/defenses", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/guards", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/camp-access", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/world", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/effects-portals", comparisonType: StringComparison.Ordinal),
            "DT-22" => path.Contains(value: "/ui/", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/ui-", comparisonType: StringComparison.Ordinal),
            "DT-23" => path.Contains(value: "/audio/", comparisonType: StringComparison.Ordinal)
                    || path.Contains(value: "/packs/audio-", comparisonType: StringComparison.Ordinal),
            _ => false,
        };
    }

    private static void CompletedDefinition(JsonElement row, JsonElement definition, JsonElement reference)
    {
        if (Integer(row: row, field: "version") != Integer(row: reference, field: "version"))
        {
            throw new FormatException(message: "definition and publication content versions disagree");
        }

        string id = Text(row: row, field: "id"), contract = Text(row: row, field: "contract");
        string path = CompletedPrimary(id: id), kind = CompletedKind(id: id);
        if (!StringComparer.Ordinal.Equals(x: Text(row: reference, field: "path"), y: "src/godot-game/" + path)
                || !StringComparer.Ordinal.Equals(x: contract, y: kind))
        {
            throw new FormatException(message: "exact typed obligation source contract required");
        }

        JsonElement[] pointers = Rows(root: row, field: "definitionPointers");
        if (!pointers.Select(selector: pointer => pointer.ValueKind is JsonValueKind.String
                ? pointer.GetString() ?? "invalid" : "invalid").SequenceEqual(
                        second: CompletedSelectors(id: id), comparer: StringComparer.Ordinal))
        {
            throw new FormatException(message: "exact independent ordered definition selectors required");
        }

        foreach (JsonElement pointer in pointers)
        {
            JsonElement selected = CompletedPointer(value: definition, pointer: pointer.GetString() ?? "invalid");
            if (selected.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
                    || selected.ValueKind is JsonValueKind.Array && selected.GetArrayLength() == 0)
            {
                throw new FormatException(message: "actual nonempty completed resource required");
            }

            CompletedSelectedIdentity(pointer: pointer.GetString() ?? "invalid",
                    selected: selected, id: id);
            if (contract is "body-parts-v1" or "item-parts-v1" or "structure-parts-v1"
                    && !StringComparer.Ordinal.Equals(x: Text(row: selected, field: "id"), y: id))
            {
                throw new FormatException(message: "actual selected body/item/tier identity mismatch");
            }
        }
    }

    private static void CompletedSelectedIdentity(string pointer, JsonElement selected, string id)
    {
        bool obligation = pointer.StartsWith(value: "/obligations/", comparisonType: StringComparison.Ordinal);
        if (!obligation)
        {
            return;
        }

        if (selected.ValueKind is not JsonValueKind.String)
        {
            throw new FormatException(message: "actual selected resource identity mismatch");
        }

        string actual = selected.GetString() ?? "";
        if (!StringComparer.Ordinal.Equals(x: actual, y: id))
        {
            throw new FormatException(message: "actual selected resource identity mismatch");
        }
    }

    private static JsonElement CompletedPointer(JsonElement value, string pointer)
    {
        if (pointer.Length > 1024 || pointer.Length > 0 && !pointer.StartsWith(value: '/'))
        {
            throw new FormatException(message: "exact bounded JSON selector required");
        }

        foreach (string encoded in pointer.Split(separator: '/').Skip(count: 1))
        {
            string key = encoded.Replace(oldValue: "~1", newValue: "/", comparisonType: StringComparison.Ordinal)
                    .Replace(oldValue: "~0", newValue: "~", comparisonType: StringComparison.Ordinal);
            if (value.ValueKind is JsonValueKind.Array)
            {
                if (!int.TryParse(s: key, style: NumberStyles.None, provider: CultureInfo.InvariantCulture,
                        result: out int index) || index < 0 || index >= value.GetArrayLength())
                {
                    throw new FormatException(message: "actual definition array selector unavailable");
                }

                value = value[index];
            }
            else
            {
                value = Required(row: value, field: key);
            }
        }

        return value;
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Inspection.Data;

/// <summary>Loads and validates the documents of a data/text definition and composes its detail text.</summary>
internal sealed class DataTextSource
{
    internal const string PackPath = "content/packs/text-data.json";
    internal const string CompatibilityPath = "content/compatibility/appearance-layout.json";

    internal DataTextSource(Func<string, byte[]?> read, string id)
    {
        _read = read;
        _id = id;
    }

    internal Dictionary<string, JsonElement> Documents => _documents;

    internal List<(string File, JsonElement Data)> Libraries => _libraries;

    internal List<(string File, JsonElement Field)> FieldRows => _fields;

    internal string Documentation => _documentation;

    internal bool Expanded => _expanded;

    internal long FieldIndex => _fieldIndex;

    internal JsonElement Read(string file)
    {
        string safe = WorldPreview.InspectorResourcePath(path: file);
        byte[] value = _read(safe) ?? throw new InvalidDataException(message: "Missing definition " + _id
                + ": " + safe + ", field bytes; choose Recheck resources");
        return DataTextJson.Parse(bytes: value, file: safe);
    }

    internal void Load()
    {
        JsonElement pack = Read(file: PackPath);
        DataTextJson.Require(valid: DataTextJson.Text(value: pack, key: "id") is "text-data",
                reason: PackPath + " /id");
        foreach (JsonElement binding in pack.GetProperty(propertyName: "bindings").EnumerateArray())
        {
            string file = WorldPreview.InspectorResourcePath(path: DataTextJson.Text(value: binding, key: "path"));
            byte[] value = _read(file) ?? throw new InvalidDataException(message: "Missing definition " + _id
                    + ": " + file + ", field bytes; choose Recheck resources");
            DataTextJson.Require(valid: DataTextJson.Same(left: DataTextJson.Digest(bytes: value),
                    right: DataTextJson.Text(value: binding, key: "sha256")),
                    reason: file + ", field sha256, value current bytes — hash mismatch");
            _documents.Add(key: file, value: DataTextJson.Parse(bytes: value, file: file));
        }

        _documentation = DataTextJson.Documentation(value: pack.GetProperty(propertyName: "documentation"));
        foreach ((string file, JsonElement data) in _documents)
        {
            if (file.Contains(value: "/schema/", comparisonType: StringComparison.Ordinal))
            {
                Fields(schema: data);
            }
            else if (data.TryGetProperty(propertyName: "fieldDocumentation", value: out JsonElement schema))
            {
                Fields(schema: schema);
            }
        }

        LoadMessages(expanded: _id is "TXT-02");
        int fieldIndex = _fields.FindIndex(match: field => _documents.TryGetValue(
                key: field.File["src/godot-game/".Length..], value: out JsonElement definition)
                && DataTextJson.Same(left: DataTextJson.Text(value: definition, key: "id"), right: _id));
        _fieldIndex = Math.Max(val1: 0, val2: fieldIndex);
        if (_id is "DT-24")
        {
            Compatibility();
        }

        if (_id is "DT-26" or "DT-27")
        {
            var support = new DataTextSupport(read: _read, id: _id);
            _support = support.Compose(delivery: Read(file: "content/packs/delivery.json"),
                    documentation: _documentation);
        }
        LoadLibraries();
    }

    internal void LoadMessages(bool expanded)
    {
        _expanded = expanded;
        _messages.Clear();
        string file = expanded ? "content/text/expanded.json" : "content/text/en.json";
        foreach (JsonElement row in _documents[file].GetProperty(propertyName: "rows").EnumerateArray())
        {
            DataTextJson.Require(valid: _messages.TryAdd(key: DataTextJson.Text(value: row, key: "id"), value: row),
                    reason: file + " duplicate message ID");
        }
    }

    internal string Current(long fieldIndex, long sampleIndex)
    {
        if (_libraries.Count > 0)
        {
            (string libraryFile, JsonElement libraryData) = _libraries[(int)fieldIndex];
            return _id + " · Authenticated current resource library\nSource: " + libraryFile
                    + "\nRead-only source records; export, platform and judgment acceptance remain pending.\n"
                    + libraryData.GetRawText();
        }
        if (_id is "DT-26" or "DT-27")
        {
            return _support;
        }

        string authority = "Host balance — shared by the run\nLocal preferences — this player only; "
                + "DT-25 never overrides host balance.\nRead-only inspection.\n";
        if (_id is "DT-18")
        {
            return authority + _documentation;
        }

        if (_id is "TXT-01" or "TXT-02")
        {
            return authority + string.Join(separator: "\n\n", values: _messages.Select(selector: pair =>
                    pair.Key + ": " + pair.Value.GetRawText())) + "\nCurrent binding example: "
                    + Format(id: "binding.interact", count: 1);
        }

        (string file, JsonElement field) = _fields[(int)fieldIndex];
        return authority + "Source: " + file + "\nMeaning / unit / shipped default / allowed / dependencies "
                + "/ source refs:\n" + field.GetRawText() + "\n" + Format(id: "data.read-only", count: 1)
                + "\nIndependently editable progression: "
                + "content/config/zombie-progression.json\n" + _documents["content/config/zombie-progression.json"]
                        .GetRawText() + (_id is "DT-24" ? "\nSaved/current layout:\n" + _documents[CompatibilityPath]
                                .GetProperty(propertyName: "samples")[(int)sampleIndex].GetRawText() : "");
    }

    internal string Counts()
    {
        return string.Join(separator: "\n", values: _counts.Select(selector: count =>
                Format(id: "count.items", count: count))) + "\n" + Format(id: "binding.interact", count: 1);
    }

    internal string LongText()
    {
        JsonElement fixtures = _documents["content/text/expanded.json"].GetProperty(propertyName: "fixtures");
        return "Élodie · Jérôme · İpek · Zoë\n" + DataTextJson.Text(value: fixtures, key: "multiline") + "\n"
                + DataTextJson.Text(value: fixtures, key: "longId") + "\n"
                + DataTextJson.Text(value: fixtures, key: "glyphStatus");
    }

    private static readonly int[] _counts = [0, 1, 240];
    private readonly Func<string, byte[]?> _read;
    private readonly string _id;
    private readonly Dictionary<string, JsonElement> _documents = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, JsonElement> _messages = new(comparer: StringComparer.Ordinal);
    private readonly List<(string File, JsonElement Field)> _fields = [];
    private readonly List<(string File, JsonElement Data)> _libraries = [];
    private string _documentation = "";
    private string _support = "";
    private bool _expanded;
    private long _fieldIndex;

    private void LoadLibraries()
    {
        string[] files = _id switch
        {
            "DT-19" => ["content/packs/delivery.json", "content/packs/compatibility.json"],
            "DT-20" => ["content/animation/locomotion-melee.json", "content/animation/bow.json",
                "content/animation/work-special.json", "content/animation/fits-a.json",
                "content/animation/fits-b.json", "content/animation/fits-c.json"],
            "DT-21" => ["content/world/map.json", "content/world/main-assemblies.json",
                "content/world/defense-assemblies.json", "content/world/portal-assemblies.json"],
            "DT-22" => ["content/packs/ui-kit.json", "content/packs/ui-identity.json",
                "content/packs/ui-inventory.json", "content/packs/ui-legacy-stash.json",
                "content/packs/ui-camp.json", "content/packs/ui-map-warnings.json",
                "content/packs/ui-session.json", "content/packs/ui-settings.json"],
            "DT-23" => ["content/audio/events.json", "content/packs/audio-actions.json",
                "content/packs/audio-interface-ambience.json"],
            _ => [],
        };
        foreach (string file in files)
        {
            _libraries.Add(item: (file, Read(file: file)));
        }
        if (_libraries.Count > 0)
        {
            _fieldIndex = 0;
        }
    }

    private void Fields(JsonElement schema)
    {
        foreach (JsonElement file in schema.GetProperty(propertyName: "files").EnumerateArray())
        {
            foreach (JsonElement field in file.GetProperty(propertyName: "fields").EnumerateArray())
            {
                _fields.Add(item: (DataTextJson.Text(value: file, key: "path"), field));
            }
        }
    }

    private void Compatibility()
    {
        JsonElement pack = Read(file: "content/packs/compatibility.json");
        foreach (JsonElement binding in pack.GetProperty(propertyName: "bindings").EnumerateArray())
        {
            string file = DataTextJson.Text(value: binding, key: "path");
            byte[] bytes = _read(WorldPreview.InspectorResourcePath(path: file))
                    ?? throw new InvalidDataException(message: "Missing definition DT-24: " + file + ", field bytes");
            DataTextJson.Require(valid: DataTextJson.Same(left: DataTextJson.Digest(bytes: bytes),
                    right: DataTextJson.Text(value: binding, key: "sha256")),
                    reason: file + " field sha256 — mismatch");
            if (!_documents.ContainsKey(key: file))
            {
                _documents.Add(key: file, value: DataTextJson.Parse(bytes: bytes, file: file));
            }
        }

        DataTextJson.Require(valid: DataTextJson.Text(value: _documents[CompatibilityPath], key: "id") is "DT-24",
                reason: CompatibilityPath + " /id");
    }

    private string Format(string id, int count)
    {
        DataTextJson.Require(valid: count >= 0 && _messages.TryGetValue(key: id, value: out _),
                reason: "Missing definition " + id + ": content/text/en.json, field /rows");
        JsonElement row = _messages[id];
        string text = DataTextJson.Text(value: row, key: "text");
        if (row.TryGetProperty(propertyName: "plural", value: out JsonElement plural))
        {
            text = DataTextJson.Text(value: plural, key: count == 0 ? "zero" : count == 1 ? "one" : "other");
        }

        text = text.Replace(oldValue: "{count}", newValue: count.ToString(provider: CultureInfo.InvariantCulture),
                comparisonType: StringComparison.Ordinal);
        if (row.TryGetProperty(propertyName: "bindingRef", value: out JsonElement action))
        {
            JsonElement binding = _documents["content/config/local-preferences.json"]
                    .GetProperty(propertyName: "bindings").EnumerateArray().Single(predicate: value =>
                            DataTextJson.Same(left: DataTextJson.Text(value: value, key: "action"),
                                    right: action.GetString() ?? ""));
            text = text.Replace(oldValue: "{binding}", newValue: string.Join(separator: " / ",
                    values: binding.GetProperty(propertyName: "defaults").EnumerateArray().Select(
                            selector: value => value.GetString() ?? "")), comparisonType: StringComparison.Ordinal);
        }

        return text;
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Population;
using KingdomZombies.Inspection.Data;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns bounded read-only text, field and quiet saved-appearance inspection.</summary>
internal sealed class DataTextPreview : IDisposable
{
    /// <summary>Revokes this preview before the shell retires its native controls.</summary>
    public void Dispose()
    {
        Close();
    }

    internal const string Unknown = "Unavailable resource; choose a listed ID";
    internal const string Shared = "\nExplicit shared mappings: ";

    internal DataTextPreview(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read, string id)
    {
        _root = root;
        _gateway = gateway;
        _gateway.RequireThread();
        _read = read;
        _id = id;
        _source = new DataTextSource(read: read, id: id);
        _fields = _source.FieldRows;
        try
        {
            _source.Load();
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException
                or IOException or KeyNotFoundException or InvalidOperationException)
        {
            _failure = error.Message;
        }

        _fieldIndex = _source.FieldIndex;
        Build();
        Project();
    }

    internal string Status => _failure.Length > 0 ? "Unavailable — " + _failure
            : "Partial — read-only data/text; actual readability acceptance pending";

    internal static string[] Ids(string category)
    {
        return category is "Data/text" or "" ? ["TXT-01", "TXT-02", "DT-18", "DT-24", "DT-25", "DT-26", "DT-27",
            .. Enumerable.Range(start: 1, count: 17).Select(selector: number => "DT-"
                    + number.ToString(format: "00", provider: CultureInfo.InvariantCulture)),
            "DT-19", "DT-20", "DT-21", "DT-22", "DT-23"] : [];
    }

    internal static bool Handles(string id)
    {
        return Ids(category: "Data/text").Contains(value: id, comparer: StringComparer.Ordinal);
    }

    internal static JsonElement UiKitDocument(byte[] bytes)
    {
        JsonElement data = Parse(bytes: bytes, file: "content/packs/ui-kit.json");
        DataTextJson.Require(valid: DataTextJson.Text(value: data, key: "id") is "ui-kit"
                && data.GetProperty(propertyName: "schemaVersion").GetInt32() == 1
                && data.GetProperty(propertyName: "version").TryGetInt32(value: out int version) && version > 0,
                reason: "ui-kit document identity");
        return data;
    }

    internal static DataTextPreview? Open(InspectionShell? shell, MainThreadGateway gateway,
            Func<string, byte[]?> read, string id, Node2D owner)
    {
        gateway.RequireThread();
        if (!Handles(id: id))
        {
            return null;
        }

        if (shell is null)
        {
            throw new InvalidOperationException(message: "Data/text requires an attached inspection shell");
        }

        var root = new Node2D { Name = "DataText" };
        shell.Install(preview: root);
        var preview = new DataTextPreview(root: root, gateway: gateway, read: read, id: id);
        owner.GetNode<Label>(path: "Summary/Status").Text = preview.Status;
        return preview;
    }

    internal void Close()
    {
        _gateway.RequireThread();
        if (_closed)
        {
            return;
        }

        _closed = true;
        if (_body is not null)
        {
            foreach ((string name, OptionButton.ItemSelectedEventHandler handler) in _selectors)
            {
                _body.GetNode<OptionButton>(path: "Choices/" + name).ItemSelected -= handler;
            }
        }
        _selectors.Clear();
        _audio?.Close();
        _audio = null;
        _world?.Close();
        _world = null;
        _building?.Detach();
        _building = null;
        _appearance?.Reset();
        _appearance = null;
    }

    internal void Tick(double delta)
    {
        _gateway.RequireThread();
        if (!_closed)
        {
            _audio?.Tick(delta: delta);
            _world?.Advance(elapsedSeconds: delta);
            _building?.Tick(delta: delta);
        }
    }

    internal static JsonElement Parse(byte[] bytes, string file)
    {
        return DataTextJson.Parse(bytes: bytes, file: file);
    }

    internal static string Documentation(JsonElement value)
    {
        return DataTextJson.Documentation(value: value);
    }

    private static readonly string[] _states = ["empty", "loading", "error", "populated", "partial",
        "overflow", "zero-one-many", "long-text"];
    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<string, byte[]?> _read;
    private readonly string _id;
    private readonly DataTextSource _source;
    private readonly List<(string File, JsonElement Field)> _fields;
    private readonly Dictionary<string, OptionButton.ItemSelectedEventHandler> _selectors =
            new(comparer: StringComparer.Ordinal);
    private string _failure = "";
    private string _state = "populated";
    private bool _closed;
    private long _fieldIndex;
    private long _sampleIndex;
    private VBoxContainer? _body;
    private TextEdit? _detail;
    private Label? _identity;
    private AppearanceState? _appearance;
    private WorldPreview? _world;
    private BuildingPreview? _building;
    private AudioPreview? _audio;

    private void Build()
    {
        _gateway.RequireThread();
        _body = new VBoxContainer
        {
            Name = "Body",
            Position = new Vector2(x: 8, y: 8),
            Size = new Vector2(x: 820, y: 430)
        };
        _root.AddChild(node: _body);
        _identity = new Label { Name = "Identity", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _body.AddChild(node: _identity);
        var choices = new HFlowContainer { Name = "Choices" };
        _body.AddChild(node: choices);
        Selector(parent: choices, name: "State", items: _states, selected: 3, changed: State);
        Selector(parent: choices, name: "TextLength", items: ["English", "Expanded replacement"],
                selected: _source.Expanded ? 1 : 0, changed: TextLength);
        string[] fields = _source.Libraries.Count > 0 ? [.. _source.Libraries.Select(selector: row => row.File)]
                : [.. _fields.Select(selector: field => field.File.Split(separator: '/')[^1]
                        + " " + DataTextJson.Text(value: field.Field, key: "path"))];
        Selector(parent: choices, name: "Field", items: fields.Length > 0 ? fields : ["Unavailable fields"],
                selected: (int)_fieldIndex, changed: Field);
        if (_id is "DT-24" && _failure.Length == 0)
        {
            Selector(parent: choices, name: "Sample", items: [.. _source.Documents[DataTextSource.CompatibilityPath]
                    .GetProperty(propertyName: "samples").EnumerateArray().Select(selector: row =>
                            DataTextJson.Text(value: row, key: "id"))], selected: 0, changed: Sample);
        }

        _detail = new TextEdit
        {
            Name = "Detail",
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(x: 780, y: 280),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };
        _body.AddChild(node: _detail);
    }

    private void Selector(Node parent, string name, string[] items, int selected,
            OptionButton.ItemSelectedEventHandler changed)
    {
        _gateway.RequireThread();
        var control = new OptionButton
        {
            Name = name,
            CustomMinimumSize = new Vector2(x: 180, y: 48),
            ClipText = true
        };
        foreach (string item in items)
        {
            control.AddItem(label: item);
        }

        control.Select(idx: selected);
        parent.AddChild(node: control);
        control.ItemSelected += changed;
        _selectors.Add(key: name, value: changed);
    }

    private void State(long index)
    {
        _gateway.RequireThread();
        if (!_closed && index >= 0 && index < _states.Length)
        {
            _state = _states[index];
            Project();
        }
    }

    private void TextLength(long index)
    {
        _gateway.RequireThread();
        if (!_closed && _failure.Length == 0)
        {
            _source.LoadMessages(expanded: index == 1);
            Project();
        }
    }

    private void Field(long index)
    {
        _gateway.RequireThread();
        if (!_closed && index >= 0 && index < (_source.Libraries.Count > 0 ? _source.Libraries.Count : _fields.Count))
        {
            _fieldIndex = index;
            Project();
        }
    }

    private void Sample(long index)
    {
        _gateway.RequireThread();
        if (!_closed && _id is "DT-24" && index >= 0 && index < _source.Documents[DataTextSource.CompatibilityPath]
                .GetProperty(propertyName: "samples").GetArrayLength())
        {
            _sampleIndex = index;
            Project();
        }
    }

    private void Project()
    {
        _gateway.RequireThread();
        if (_closed || _detail is null || _identity is null)
        {
            return;
        }

        _identity.Text = _id + " · " + _state + " · " + Status;
        ProjectLibrary();
        if (_failure.Length > 0)
        {
            _detail.Text = _failure + "\nRestore the exact definition, then choose Recheck resources.";
            return;
        }

        _detail.WrapMode = _state is "overflow" ? TextEdit.LineWrappingMode.None
                : TextEdit.LineWrappingMode.Boundary;
        _detail.Text = _state switch
        {
            "empty" => "No fields available. Choose another definition.\n0 results",
            "loading" => "Loading " + _id + "…\nPrevious candidate is not current.",
            "error" => "Missing definition TXT-unknown: content/text/en.json, field /rows/TXT-unknown. "
                    + "No substitute is used. Restore the exact definition, then choose Recheck resources.",
            "partial" => "Partial data: available definitions remain usable.\nMissing definition TXT-unknown: "
                    + "content/text/en.json, field /rows/TXT-unknown.\n"
                    + _source.Current(fieldIndex: _fieldIndex, sampleIndex: _sampleIndex),
            "zero-one-many" => _source.Counts(),
            "long-text" => _source.LongText(),
            "overflow" => _source.Documentation + "\n" + new string(c: 'x', count: 2048),
            _ => _source.Current(fieldIndex: _fieldIndex, sampleIndex: _sampleIndex),
        };
        if (_id is "DT-24" && _state is "populated")
        {
            Restore();
        }
    }

    private void ProjectLibrary()
    {
        _gateway.RequireThread();
        if (_source.Libraries.Count > 0)
        {
            (string file, JsonElement data) = _source.Libraries[(int)_fieldIndex];
            _root.SetMeta(name: "data_library", value: JsonSerializer.Serialize(value: new
            {
                id = _id,
                source = file,
                sources = _source.Libraries.Select(selector: row => row.File).ToArray(),
                sourceId = DataTextJson.Text(value: data, key: "id"),
                readOnly = true,
            }));
        }
    }

    private void Restore()
    {
        _gateway.RequireThread();
        TextEdit detail = _detail ?? throw new InvalidOperationException(message: "data/text not attached");
        JsonElement sample = _source.Documents[DataTextSource.CompatibilityPath]
                .GetProperty(propertyName: "samples")[(int)_sampleIndex];
        try
        {
            _appearance ??= new AppearanceState(definition: _read("content/packs/corpses-wildlife.json")
                    ?? throw new InvalidDataException(message: "content/packs/corpses-wildlife.json field bytes"));
            _appearance.Restore(body: DataTextJson.Text(value: sample, key: "body"),
                    kind: DataTextJson.Text(value: sample, key: "kind"),
                    equipment: sample.GetProperty(propertyName: "equipment"), selected: true);
            RestoreOwners(sample: sample);
            Geometry(sample: sample);
            detail.Text += "\nQuiet AppearanceState: " + _appearance.Snapshot.GetRawText()
                    + "\nWorld current sample: " + _world?.Sample + "; historical events: "
                    + _world?.EventCount.ToString(provider: CultureInfo.InvariantCulture)
                    + "; work/payment/queues/exploration retained exactly; current loops restored muted.";
        }
        catch (InvalidDataException error)
        {
            string item = sample.GetProperty(propertyName: "equipment").EnumerateObject().First().Value
                    .GetString() ?? "";
            detail.Text += "\nMissing definition " + item + ": " + DataTextSource.CompatibilityPath
                    + ", field /samples/"
                    + _sampleIndex.ToString(provider: CultureInfo.InvariantCulture)
                    + "/equipment — " + error.Message + "; no substitute; restore exact definition.";
        }
    }

    private void RestoreOwners(JsonElement sample)
    {
        _gateway.RequireThread();
        if (_world is null)
        {
            var root = new Node2D { Name = "CurrentWorld", Visible = false };
            _root.AddChild(node: root);
            _world = WorldPreview.Open(root: root, gateway: _gateway, read: _read);
            _world.Attach();
        }

        _world.Restore(sample: "portal.ruins");
        if (_audio is null)
        {
            var root = new Node2D { Name = "CurrentLoops", Visible = false };
            _root.AddChild(node: root);
            _audio = new AudioPreview(root: root, gateway: _gateway, read: _read, category: "AU-28");
            root.GetNode<CheckButton>(path: "Audio/Content/Mute").ButtonPressed = true;
        }

        _audio.Restore(routes: [.. sample.GetProperty(propertyName: "loops").EnumerateArray()
                .Select(selector: value => value.GetString() ?? "")]);
        RestoreBuilding(sample: sample);
    }

    private void RestoreBuilding(JsonElement sample)
    {
        _gateway.RequireThread();
        if (_building is null)
        {
            var root = new Node2D { Name = "CurrentWork", Visible = false };
            _root.AddChild(node: root);
            _building = new BuildingPreview(root: root, gateway: _gateway,
                    art: _source.Read(file: "content/packs/main-buildings.json"),
                    assemblies: _source.Read(file: "content/world/main-assemblies.json"),
                    access: _source.Read(file: "content/packs/camp-access.json"), identity: "DT-24");
            _building.Attach();
        }

        JsonElement work = sample.GetProperty(propertyName: "work");
        _building.Restore(completedTier: work.GetProperty(propertyName: "completedTier").GetInt32(),
                requestedTier: work.GetProperty(propertyName: "requestedTier").GetInt32(),
                progress: work.GetProperty(propertyName: "progressSeconds").GetDouble()
                        / work.GetProperty(propertyName: "requiredSeconds").GetDouble(), defeated: false);
    }

    private void Geometry(JsonElement sample)
    {
        _gateway.RequireThread();
        VBoxContainer body = _body ?? throw new InvalidOperationException(message: "data/text not attached");
        if (body.GetNodeOrNull<Control>(path: "Geometry") is Control previous)
        {
            body.RemoveChild(node: previous);
            previous.Free();
        }

        var row = new HBoxContainer { Name = "Geometry" };
        body.AddChild(node: row);
        Grid(parent: row, data: sample.GetProperty(propertyName: "saved"), name: "Saved");
        Grid(parent: row, data: sample.GetProperty(propertyName: "currentDestination"), name: "Destination");
    }

    private void Grid(Node parent, JsonElement data, string name)
    {
        _gateway.RequireThread();
        int columns = data.GetProperty(propertyName: "columns").GetInt32();
        int rows = data.GetProperty(propertyName: "rows").GetInt32();
        DataTextJson.Require(valid: columns is > 0 and <= 32 && rows is > 0 and <= 32, reason: "saved grid bounds");
        var grid = new Control { Name = name, CustomMinimumSize = new Vector2(x: columns * 24, y: rows * 24) };
        parent.AddChild(node: grid);
        foreach (JsonElement item in data.GetProperty(propertyName: "items").EnumerateArray())
        {
            int x = item.GetProperty(propertyName: "x").GetInt32();
            int y = item.GetProperty(propertyName: "y").GetInt32();
            JsonElement footprint = item.GetProperty(propertyName: "savedFootprint");
            bool rotated = item.GetProperty(propertyName: "rotated").GetBoolean();
            int width = footprint[rotated ? 1 : 0].GetInt32();
            int height = footprint[rotated ? 0 : 1].GetInt32();
            var control = new Panel
            {
                Name = DataTextJson.Text(value: item, key: "id"),
                Position = new Vector2(x: x * 24, y: y * 24),
                Size = new Vector2(x: width * 24, y: height * 24),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            var label = new Label
            {
                Text = DataTextJson.Text(value: item, key: "definition") + " ×"
                        + item.GetProperty(propertyName: "quantity").GetInt32().ToString(
                                provider: CultureInfo.InvariantCulture),
                Size = control.Size,
                ClipText = true,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            control.AddChild(node: label);
            grid.AddChild(node: control);
        }
    }
}

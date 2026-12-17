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
        _gateway = gateway;
        _gateway.RequireThread();
        _view = new DataTextView();
        var source = new DataTextSource(read: read, id: id);
        _fields = source.FieldRows;
        try
        {
            source.Load();
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException
                or IOException or KeyNotFoundException or InvalidOperationException)
        {
            _view.Failure = error.Message;
        }

        _fieldIndex = source.FieldIndex;
        var restore = new DataTextRestore(gateway: gateway, root: root, read: read, source: source, view: _view);
        var pane = new DataTextPane(gateway: gateway, root: root, id: id, view: _view, source: source,
                fields: _fields, fieldIndex: () => _fieldIndex, chooseField: index => _fieldIndex = index,
                restore: () => restore.Restore(appearance: ref _appearance, world: ref _world, audio: ref _audio,
                        building: ref _building));
        pane.Build();
        pane.Project();
    }

    internal string Status => _view.Status;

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
        if (_view.Closed)
        {
            return;
        }

        _view.Closed = true;
        if (_view.Body is not null)
        {
            foreach ((string name, OptionButton.ItemSelectedEventHandler handler) in _view.Selectors)
            {
                _view.Body.GetNode<OptionButton>(path: "Choices/" + name).ItemSelected -= handler;
            }
        }
        _view.Selectors.Clear();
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
        if (!_view.Closed)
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

    private readonly MainThreadGateway _gateway;
    private readonly DataTextView _view;
    private readonly List<(string File, JsonElement Field)> _fields;
    private long _fieldIndex;
    private AppearanceState? _appearance;
    private WorldPreview? _world;
    private BuildingPreview? _building;
    private AudioPreview? _audio;
}

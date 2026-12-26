using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Identity;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Viewer;

/// <summary>Owns the source-bound library preview of one resource view.</summary>
internal sealed class ResourceLibrary
{
    internal ResourceLibrary(MainThreadGateway gateway, string id, ResourceControls controls,
            Func<string, byte[]> uiBytes, Func<string, JsonElement> readJson, Action requireActive)
    {
        _gateway = gateway;
        _id = id;
        _controls = controls;
        _widgets = new ResourceGallery(gateway: gateway, id: id, controls: controls, uiBytes: uiBytes);
        _uiBytes = uiBytes;
        _readJson = readJson;
        _requireActive = requireActive;
    }

    internal string Source => _uiSource;

    internal void BuildUi(Node2D art, float artLeft, float gutter)
    {
        _gateway.RequireThread();
        _uiSource = "content/packs/" + (_id switch
        {
            "UI-01" or "UI-02" => "ui-kit",
            "UI-03" or "UI-04" or "UI-07" or "UI-08" => "ui-identity",
            "UI-05" or "UI-12" or "UI-13" => "ui-inventory",
            "UI-06" or "UI-14" or "UI-15" => "ui-legacy-stash",
            "UI-16" or "UI-17" or "UI-18" or "UI-19" => "ui-camp",
            "UI-20" or "UI-21" or "UI-26" => "ui-map-warnings",
            "UI-09" or "UI-10" or "UI-11" or "UI-22" or "UI-23" or "UI-24" => "ui-session",
            "UI-25" or "UI-27" => "ui-settings",
            _ => throw new InvalidDataException(message: "RESOURCE_UI_ID " + _id),
        }) + ".json";
        _uiDefinition = _uiSource is "content/packs/ui-kit.json"
                ? DataTextPreview.UiKitDocument(bytes: _uiBytes(arg: _uiSource)) : _readJson(arg: _uiSource);
        _ = _uiBytes(arg: "assets/ui/InspectionTheme.tres");
        art.Position = new Vector2(x: artLeft, y: gutter);
        var scroll = new ScrollContainer { Name = "LibraryScroll", Size = new Vector2(x: 400, y: 280) };
        art.AddChild(node: scroll);
        var surface = new Control
        {
            Name = "Surface",
            CustomMinimumSize = new Vector2(x: 1280, y: 720),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        _surface = surface;
        scroll.AddChild(node: surface);
        _widgets.Attach(surface: surface, definition: _uiDefinition);
        if (_id is "UI-01" or "UI-02")
        {
            foreach (JsonElement state in _uiDefinition.GetProperty(propertyName: "states").EnumerateArray())
            {
                _controls.AddState(state: state.GetString()
                        ?? throw new InvalidDataException(message: "RESOURCE_UI_STATE"));
            }
        }
        else if (_id is "UI-03" or "UI-04" or "UI-07")
        {
            BuildIdentityGallery();
        }
        else if (_id is "UI-08")
        {
            _controls.AddState(state: IdentityJson.Text(value: _uiDefinition.GetProperty(propertyName: "desktop"),
                    name: "title"));
        }
        else
        {
            BuildUiLayout();
        }
    }

    internal void SelectUi()
    {
        _gateway.RequireThread();
        _requireActive();
        if (_inventory is not null)
        {
            _inventory.Open(id: _controls.State);
        }
        else if (_camp is not null)
        {
            _camp.Open(id: _controls.State);
        }
        else if (_session is not null)
        {
            _session.Open(id: _controls.State);
        }
        else if (_gallery is not null)
        {
            _gallery.Project(snapshot: IdentitySnapshot());
            foreach (string name in new[] { "Bindings", "Statuses", "Players", "Items" })
            {
                Surface.GetNode<Control>(path: "Scroll/Content/" + name).Visible = _id switch
                {
                    "UI-03" => name is "Bindings",
                    "UI-04" => name is "Statuses",
                    "UI-07" => name is "Players",
                    _ => false,
                };
            }
            if (_id is "UI-03")
            {
                _widgets.ProjectUiSymbol(parent: Surface, key: "interaction-cursor");
            }
        }
        else
        {
            _widgets.SelectUiGallery();
        }
        Surface.SetMeta(name: "ui_library", value: JsonSerializer.Serialize(value: new
        {
            id = _id,
            state = _controls.State,
            source = _uiSource,
            epoch = _controls.Epoch,
            controller = _inventory is not null ? "InventoryLayouts" : _camp is not null ? "CampLayouts"
                    : _session is not null ? "SessionLayouts"
                            : _gallery is not null ? "IdentityKit" : "Native gallery",
            fixture = _uiData.ValueKind is JsonValueKind.Object ? IdentityJson.Text(value: _uiData, name: "id")
                    : IdentityJson.Text(value: _uiDefinition, name: "id"),
        }));
    }

    internal void Close()
    {
        _gateway.RequireThread();
        _inventory?.Close();
        _camp?.Close();
        _session?.Close();
        _gallery?.Close();
        _widgets.Close();
    }

    private readonly MainThreadGateway _gateway;
    private readonly string _id;
    private readonly ResourceControls _controls;
    private readonly ResourceGallery _widgets;
    private readonly Func<string, byte[]> _uiBytes;
    private readonly Func<string, JsonElement> _readJson;
    private readonly Action _requireActive;
    private InventoryLayouts? _inventory;
    private CampLayouts? _camp;
    private SessionLayouts? _session;
    private IdentityKit? _gallery;
    private Control? _surface;
    private JsonElement _uiDefinition;
    private JsonElement _uiData;
    private string _uiSource = "";

    private Control Surface => _surface ?? throw new InvalidOperationException(message: "RESOURCE_UI_SURFACE");

    private byte[] UiBinding(JsonElement binding)
    {
        string path = IdentityJson.Text(value: binding, name: "path");
        byte[] value = _uiBytes(arg: path);
        if (!IdentityJson.Same(left: Convert.ToHexStringLower(inArray: SHA256.HashData(source: value)),
                right: IdentityJson.Text(value: binding, name: "sha256")))
        {
            throw new InvalidDataException(message: "RESOURCE_UI_BINDING " + path);
        }
        return value;
    }

    private void BuildUiLayout()
    {
        _gateway.RequireThread();
        byte[][] inputs = [.. _uiDefinition.GetProperty(propertyName: "bindings").EnumerateArray()
                .Select(selector: binding => UiBinding(binding: binding))];
        byte[] pack = _uiBytes(arg: _uiSource);
        if (_uiSource.EndsWith(value: "/ui-inventory.json", comparisonType: StringComparison.Ordinal)
                || _uiSource.EndsWith(value: "/ui-legacy-stash.json", comparisonType: StringComparison.Ordinal))
        {
            _uiData = InventoryLayouts.Read(bytes: inputs[0]);
            _inventory = new InventoryLayouts(root: Surface, gateway: _gateway, pack: pack, inputs: inputs);
        }
        else if (_uiSource.EndsWith(value: "/ui-camp.json", comparisonType: StringComparison.Ordinal))
        {
            _uiData = CampLayouts.Read(bytes: inputs[0]);
            _camp = new CampLayouts(root: Surface, gateway: _gateway, pack: pack, inputs: inputs);
        }
        else if (_uiSource.EndsWith(value: "/ui-map-warnings.json", comparisonType: StringComparison.Ordinal))
        {
            _uiData = CampLayouts.Read(bytes: inputs[0]);
            _camp = new CampLayouts(root: Surface, gateway: _gateway, pack: pack,
                    inputs: inputs, mapWarnings: true)
            {
                InPanel = true
            };
        }
        else
        {
            _uiData = SessionLayouts.Read(bytes: inputs[0]);
            _session = new SessionLayouts(root: Surface, gateway: _gateway, pack: pack, inputs: inputs);
        }
        foreach (JsonElement sample in _uiData.GetProperty(propertyName: "samples").EnumerateArray()
                .Where(predicate: sample => UiSampleMatches(sample: sample)).OrderByDescending(
                        keySelector: sample => _id is "UI-12" && IdentityJson.Text(value: sample, name: "id")
                                is "inventory.broken"))
        {
            _controls.AddState(state: IdentityJson.Text(value: sample, name: "id"));
        }
    }

    private bool UiSampleMatches(JsonElement sample)
    {
        string id = IdentityJson.Text(value: sample, name: "id");
        string surface = sample.TryGetProperty(propertyName: "surface", value: out JsonElement value)
                ? value.GetString() ?? "" : "";
        return _id switch
        {
            "UI-06" => id.StartsWith(value: "legacy.", comparisonType: StringComparison.Ordinal),
            "UI-14" => id.StartsWith(value: "stash.", comparisonType: StringComparison.Ordinal),
            "UI-15" => id.StartsWith(value: "target.", comparisonType: StringComparison.Ordinal),
            "UI-16" => surface is "people",
            "UI-17" => surface is "sale",
            "UI-18" => surface is "site",
            "UI-19" => surface is "rally",
            "UI-20" => id.StartsWith(value: "map.", comparisonType: StringComparison.Ordinal),
            "UI-21" => id.StartsWith(value: "spectator.", comparisonType: StringComparison.Ordinal),
            "UI-26" => id.StartsWith(value: "warning.", comparisonType: StringComparison.Ordinal),
            "UI-09" => surface is "main" or "solo",
            "UI-10" => surface is "host" or "browser" or "manual" or "lobby",
            "UI-11" => surface is "join",
            "UI-22" => surface is "saves",
            "UI-23" => surface is "host-exit" or "guest-leave",
            "UI-24" => surface is "victory" or "defeat",
            "UI-25" => surface is "settings",
            "UI-27" => surface is "diagnostics",
            _ => _id is "UI-05" or "UI-12" or "UI-13",
        };
    }

    private void BuildIdentityGallery()
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer { Name = "Scroll", Size = new Vector2(x: 1280, y: 720) };
        Surface.AddChild(node: scroll);
        var content = new VBoxContainer { Name = "Content", CustomMinimumSize = new Vector2(x: 1100, y: 0) };
        scroll.AddChild(node: content);
        foreach (string name in new[] { "Bindings", "Statuses", "Players", "Items" })
        {
            content.AddChild(node: new VBoxContainer { Name = name });
        }
        _gallery = new IdentityKit(root: Surface, gateway: _gateway, identity: _uiBytes(arg: _uiSource),
                definitions: _uiBytes(arg: "content/config/items.json"),
                weapons: _uiBytes(arg: "content/packs/items-01-10.json"),
                clothing: _uiBytes(arg: "content/packs/items-11-24.json"));
        _controls.AddState(state: "Authored snapshot");
        if (_id is "UI-07")
        {
            foreach (JsonElement state in _uiDefinition.GetProperty(propertyName: "playerStates").EnumerateArray())
            {
                _controls.AddState(state: state.GetString()
                        ?? throw new InvalidDataException(message: "RESOURCE_UI_STATE"));
            }
        }
    }

    private byte[] IdentitySnapshot()
    {
        return JsonSerializer.SerializeToUtf8Bytes(value: new
        {
            bindings = _uiDefinition.GetProperty(propertyName: "bindings"),
            statuses = _uiDefinition.GetProperty(propertyName: "statuses").EnumerateArray().Select(
                    selector: row => new
                    {
                        id = IdentityJson.Text(value: row, name: "id"),
                        value = IdentityJson.Text(value: row, name: "label")
                    }),
            players = _uiDefinition.GetProperty(propertyName: "players").EnumerateArray().Select(
                    selector: row => new
                    {
                        id = IdentityJson.Text(value: row, name: "id"),
                        number = IdentityJson.Text(value: row, name: "number"),
                        name = IdentityJson.Text(value: row, name: "name"),
                        shape = IdentityJson.Text(value: row, name: "shape"),
                        color = IdentityJson.Text(value: row, name: "color"),
                        state = _id is "UI-07" && _controls.State is not "Authored snapshot"
                                ? _controls.State : IdentityJson.Text(value: row, name: "state"),
                    }),
            conditions = _uiDefinition.GetProperty(propertyName: "items").EnumerateArray().Select(
                    selector: row => new
                    {
                        id = IdentityJson.Text(value: row, name: "id"),
                        current = row.GetProperty(propertyName: "maximum")
                    }),
        });
    }
}

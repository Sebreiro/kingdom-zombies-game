using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Identity;
using KingdomZombies.Inspection.Viewer;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns exact existing character, corpse, identity and environment inspection presenters.</summary>
internal sealed class ResourceView : IDisposable
{
    /// <summary>Revokes the current presenter before its shell retires owned native nodes.</summary>
    public void Dispose()
    {
        Close();
    }

    internal ResourceView(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read, string id)
    {
        _root = root;
        _gateway = gateway;
        _read = read;
        _id = id;
        _controls = new ResourceControls(gateway: gateway, id: id, requireActive: RequireActive,
                selectState: SelectState);
        _widgets = new ResourceGallery(gateway: gateway, id: id, controls: _controls, uiBytes: UiBytes);
    }

    internal string Status => _status;

    internal static bool Handles(string id)
    {
        return UiHandles(id: id) || id is "CH-10" or "CH-11" or "CH-12" or "CH-13" or "AN-09" or "AN-17"
                or "EN-01" or "EN-02" or "EN-03" or "EN-04" or "EN-05" or "EN-06" or "EN-07"
                or "EN-08" or "EN-09" or "EN-10" or "EN-11";
    }

    internal static ResourceView Open(InspectionShell? shell, MainThreadGateway gateway,
            Func<string, byte[]?> read, string id)
    {
        gateway.RequireThread();
        if (shell is null || !Handles(id: id))
        {
            throw new InvalidDataException(message: "RESOURCE_VIEW_ID " + id);
        }

        var root = new Node2D { Name = "ResourcePreview", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        shell.Install(preview: root);
        var result = new ResourceView(root: root, gateway: gateway, read: read, id: id);
        try
        {
            result.Build();
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException
                or IOException or KeyNotFoundException)
        {
            result.Close();
            shell.Retire();
            var failure = new Node2D { Name = "ResourceError" };
            failure.AddChild(node: new Label { Text = id + " — " + error.Message });
            shell.Install(preview: failure);
            result._status = "Error — " + id + " — " + error.Message;
        }

        return result;
    }

    internal void Tick(double delta)
    {
        _gateway.RequireThread();
        if (!_closed && _controls.Running)
        {
            _controls.Clock.Value = Math.Min(val1: 60, val2: _controls.Clock.Value + delta);
        }
    }

    internal void Close()
    {
        _gateway.RequireThread();
        if (_closed)
        {
            return;
        }

        _closed = true;
        _controls.Disconnect();
        _scenes?.Close();
        _inventory?.Close();
        _camp?.Close();
        _session?.Close();
        _gallery?.Close();
        _widgets.Close();
        _root.SetMeta(name: "closed", value: true);
    }

    /// <summary>Margin around the control column inside the clipped preview surface.</summary>
    private const float Gutter = 8;
    /// <summary>Fixed control column width; the 1280×720 preview surface is about 697×290 pixels.</summary>
    private const float ColumnWidth = 264;
    /// <summary>Left edge of the art and library area, right of the control column.</summary>
    private const float ArtLeft = Gutter + ColumnWidth + Gutter;
    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<string, byte[]?> _read;
    private readonly string _id;
    private readonly ResourceControls _controls;
    private readonly ResourceGallery _widgets;
    private InventoryLayouts? _inventory;
    private CampLayouts? _camp;
    private SessionLayouts? _session;
    private IdentityKit? _gallery;
    private Control? _surface;
    private JsonElement _uiDefinition;
    private JsonElement _uiData;
    private string _uiSource = "";
    private string _status = "Partial — actual source-bound preview; acceptance pending";
    private bool _closed;
    private Node2D? _art;
    private ResourceScenes? _scenes;

    private Node2D Art => _art ?? throw new InvalidOperationException(message: "RESOURCE_ART_MISSING");
    private ResourceScenes Scenes => _scenes ?? throw new InvalidOperationException(message: "RESOURCE_SCENES_MISSING");
    private Control Surface => _surface ?? throw new InvalidOperationException(message: "RESOURCE_UI_SURFACE");

    private void RequireActive()
    {
        _gateway.RequireThread();
        if (_closed || !_root.IsInsideTree())
        {
            throw new InvalidOperationException(message: "RESOURCE_VIEW_CLOSED " + _id);
        }
    }

    private JsonElement Read(string path)
    {
        byte[] value = _read(arg: path) ?? throw new InvalidDataException(message: "RESOURCE_VIEW_MISSING " + path);
        return IdentityKit.Read(bytes: value);
    }

    private void Build()
    {
        _gateway.RequireThread();
        RequireActive();
        _art = new Node2D { Name = "Art", Position = new Vector2(x: ArtLeft, y: 150) };
        _root.AddChild(node: _art);
        _scenes = new ResourceScenes(gateway: _gateway, id: _id, art: _art, artLeft: ArtLeft, read: _read,
                readJson: Read, controls: _controls);
        var column = new VBoxContainer
        {
            Name = "Controls",
            Position = new Vector2(x: Gutter, y: Gutter),
            CustomMinimumSize = new Vector2(x: ColumnWidth, y: 0)
        };
        _root.AddChild(node: column);
        var identity = new Label
        {
            Name = "Identity",
            Text = _id + " · Source-bound existing presentation",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        column.AddChild(node: identity);
        var choices = new OptionButton
        {
            Name = "State",
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            CustomMinimumSize = new Vector2(x: ColumnWidth, y: 48)
        };
        column.AddChild(node: choices);
        var time = new HSlider
        {
            Name = "Time",
            MinValue = 0,
            MaxValue = 60,
            Step = 0.125,
            CustomMinimumSize = new Vector2(x: ColumnWidth, y: 32)
        };
        column.AddChild(node: time);
        var play = new CheckButton { Name = "Play", Text = "Play explicit preview" };
        column.AddChild(node: play);
        var step = new Button { Name = "Step", Text = "Step 0.125s" };
        column.AddChild(node: step);
        _controls.Attach(choices: choices, time: time, play: play, step: step);
        if (UiHandles(id: _id)) { BuildUi(); }
        else if (_id.StartsWith(value: "EN-", comparisonType: StringComparison.Ordinal)) { Scenes.BuildWorld(); }
        else if (_id is "CH-10" or "CH-11" or "CH-12" or "AN-17") { Scenes.BuildCrowd(); }
        else { Scenes.BuildCorpse(); }

        if (_controls.Count == 0)
        {
            throw new InvalidDataException(message: "RESOURCE_VIEW_EMPTY " + _id);
        }
        _controls.Connect();
        SelectState();
    }

    private static bool UiHandles(string id)
    {
        return Enumerable.Range(start: 1, count: 27).Any(predicate: number => IdentityJson.Same(left: id,
                right: "UI-" + number.ToString(format: "00", provider: CultureInfo.InvariantCulture)));
    }

    private void BuildUi()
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
                ? DataTextPreview.UiKitDocument(bytes: UiBytes(path: _uiSource)) : Read(path: _uiSource);
        _ = UiBytes(path: "assets/ui/InspectionTheme.tres");
        Art.Position = new Vector2(x: ArtLeft, y: Gutter);
        var scroll = new ScrollContainer { Name = "LibraryScroll", Size = new Vector2(x: 400, y: 280) };
        Art.AddChild(node: scroll);
        _surface = new Control
        {
            Name = "Surface",
            CustomMinimumSize = new Vector2(x: 1280, y: 720),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        scroll.AddChild(node: _surface);
        _widgets.Attach(surface: _surface, definition: _uiDefinition);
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

    private byte[] UiBytes(string path)
    {
        byte[] value = _read(arg: path)
                ?? throw new InvalidDataException(message: "RESOURCE_UI_MISSING " + path);
        if (value.Length is 0 or > 16777216)
        {
            throw new InvalidDataException(message: "RESOURCE_UI_BYTES " + path);
        }
        return value;
    }

    private byte[] UiBinding(JsonElement binding)
    {
        string path = IdentityJson.Text(value: binding, name: "path");
        byte[] value = UiBytes(path: path);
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
        byte[] pack = UiBytes(path: _uiSource);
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
                    inputs: inputs, mapWarnings: true);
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
        _gallery = new IdentityKit(root: Surface, gateway: _gateway, identity: UiBytes(path: _uiSource),
                definitions: UiBytes(path: "content/config/items.json"),
                weapons: UiBytes(path: "content/packs/items-01-10.json"),
                clothing: UiBytes(path: "content/packs/items-11-24.json"));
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

    private void SelectUi()
    {
        _gateway.RequireThread();
        RequireActive();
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

    private void SelectState()
    {
        _gateway.RequireThread();
        RequireActive();
        _controls.Commit();
        if (UiHandles(id: _id))
        {
            SelectUi();
        }
        else
        {
            Scenes.Select();
        }

        _root.SetMeta(name: "resource_view", value: JsonSerializer.Serialize(value: new
        {
            id = _id,
            state = _controls.State,
            epoch = _controls.Epoch,
            closed = _closed,
            time = _controls.Clock.Value,
            controller = UiHandles(id: _id) ? "Source-bound UI presenter" : Scenes.Controller,
            corpse = _scenes?.CorpseSnapshot,
            crowd = _scenes?.CrowdSnapshot,
            source = UiHandles(id: _id) ? _uiSource : Scenes.Source,
        }));
        _root.GetNode<Label>(path: "Controls/Identity").Text = _id + " · " + _controls.State + " · " + _status;
    }
}

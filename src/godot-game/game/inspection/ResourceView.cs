using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Identity;
using KingdomZombies.Inspection.Viewer;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns exact existing character, corpse, guard, identity and environment inspection presenters.</summary>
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
        _library = new ResourceLibrary(gateway: gateway, id: id, controls: _controls, uiBytes: UiBytes,
                readJson: Read, requireActive: RequireActive);
    }

    internal string Status => _status;

    internal static bool Handles(string id)
    {
        return UiHandles(id: id) || id is "CH-09" or "CH-10" or "CH-11" or "CH-12" or "CH-13" or "AN-09"
                or "AN-17" or "AN-18"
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
        _library.Close();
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
    private readonly ResourceLibrary _library;
    private string _status = "Partial — actual source-bound preview; acceptance pending";
    private bool _closed;
    private Node2D? _art;
    private ResourceScenes? _scenes;

    private Node2D Art => _art ?? throw new InvalidOperationException(message: "RESOURCE_ART_MISSING");
    private ResourceScenes Scenes => _scenes ?? throw new InvalidOperationException(message: "RESOURCE_SCENES_MISSING");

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
        if (UiHandles(id: _id)) { _library.BuildUi(art: Art, artLeft: ArtLeft, gutter: Gutter); }
        else if (_id.StartsWith(value: "EN-", comparisonType: StringComparison.Ordinal)) { Scenes.BuildWorld(); }
        else if (_id is "CH-10" or "CH-11" or "CH-12" or "AN-17") { Scenes.BuildCrowd(); }
        else if (_id is "CH-09" or "AN-18") { Scenes.BuildGuard(); }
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

    private void SelectState()
    {
        _gateway.RequireThread();
        RequireActive();
        _controls.Commit();
        if (UiHandles(id: _id))
        {
            _library.SelectUi();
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
            source = UiHandles(id: _id) ? _library.Source : Scenes.Source,
        }));
        _root.GetNode<Label>(path: "Controls/Identity").Text = _id + " · " + _controls.State + " · " + _status;
    }
}

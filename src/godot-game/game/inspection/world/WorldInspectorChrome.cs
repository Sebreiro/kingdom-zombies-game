using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Builds, reads out and removes the controls and the art of a world inspector.</summary>
internal sealed class WorldInspectorChrome
{
    internal const string InspectorBody = "InspectorScroll/Body/";

    internal WorldInspectorChrome(MainThreadGateway gateway, Node2D root, WorldInspectorState state,
            WorldInspectorViews host)
    {
        _gateway = gateway;
        _root = root;
        _state = state;
        _host = host;
    }

    internal void TransformInspectorArt()
    {
        _gateway.RequireThread();
        if (_state.Item is not null)
        {
            AnimationPlayer player = _state.Item.GetNode<AnimationPlayer>(path: "ZoomPlayer");
            player.Play(name: "zoom" + _state.Zoom.ToString(provider: CultureInfo.InvariantCulture));
            player.Seek(seconds: 0, update: true);
            player.Pause();
            InspectorArt().Position = new Vector2(x: -_state.Pan * _state.Zoom, y: 0);
        }
        else if (_state.Building is not null)
        {
            OptionButton control = _root.GetNode<OptionButton>(path: InspectorBody + "Art/Content/Controls/Zoom");
            control.Select(idx: (int)Math.Log2(x: _state.Zoom));
            control.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)control.Selected);
            InspectorArt().Position = new Vector2(x: (50 - _state.Pan) * _state.Zoom, y: 20 * _state.Zoom);
        }
        else if (_state.View is not null)
        {
            Node2D content = InspectorArt();
            content.Position = new Vector2(x: 280 - _state.Pan * _state.Zoom, y: 280);
            content.Scale = new Vector2(x: _state.Zoom, y: _state.Zoom);
        }
    }

    internal void AttachInspector()
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = "InspectorScroll",
            FollowFocus = true,
            Position = new Vector2(x: 0, y: 0),
            Size = new Vector2(x: 720, y: 360)
        };
        _root.AddChild(node: scroll);
        var body = new VBoxContainer { Name = "Body", CustomMinimumSize = new Vector2(x: 680, y: 0) };
        scroll.AddChild(node: body);
        var identity = new TextEdit
        {
            Name = "Identity",
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(x: 640, y: 96)
        };
        body.AddChild(node: identity);
        var choices = new HFlowContainer { Name = "Choices" };
        body.AddChild(node: choices);
        AddInspectorChoice(parent: choices, name: "CurrentState", values: []);
        AddInspectorChoice(parent: choices, name: "Portal", values: ["All portals", "left.portal.1", "left.portal.2",
            "left.portal.3", "right.portal.1", "right.portal.2", "right.portal.3"]);
        AddInspectorChoice(parent: choices, name: "Light", values: ["Day", "Night", "Firelight"]);
        AddInspectorChoice(parent: choices, name: "Zoom", values: ["1x", "2x", "4x", "8x"]);
        var pan = new HSlider
        {
            Name = "Pan",
            MinValue = -2560,
            MaxValue = 2560,
            Step = 8,
            CustomMinimumSize = new Vector2(x: 320, y: 48)
        };
        choices.AddChild(node: pan);
        pan.ValueChanged += PanInspector;
        var reset = new Button
        {
            Name = "Reset",
            Text = "Reset current preview",
            CustomMinimumSize = new Vector2(x: 0, y: 48)
        };
        choices.AddChild(node: reset);
        reset.Pressed += _host.ResetInspector;
        var step = new Button { Name = "Step", Text = "Advance 0.125s", CustomMinimumSize = new Vector2(x: 0, y: 48) };
        choices.AddChild(node: step);
        step.Pressed += StepInspector;
        var art = new ScrollContainer
        {
            Name = "Art",
            FollowFocus = true,
            CustomMinimumSize = new Vector2(x: 680, y: 420)
        };
        body.AddChild(node: art);
    }

    internal void CloseInspector()
    {
        _gateway.RequireThread();
        _state.SelectionEpoch++;
        Node choices = _root.GetNode(path: InspectorBody + "Choices");
        foreach (string name in new[] { "CurrentState", "Portal", "Light", "Zoom" })
        {
            choices.GetNode<OptionButton>(path: name).ItemSelected -= name switch
            {
                "CurrentState" => _host.StateInspector,
                "Portal" => PortalInspector,
                "Light" => LightInspector,
                _ => ZoomInspector,
            };
        }
        choices.GetNode<HSlider>(path: "Pan").ValueChanged -= PanInspector;
        choices.GetNode<Button>(path: "Reset").Pressed -= _host.ResetInspector;
        choices.GetNode<Button>(path: "Step").Pressed -= StepInspector;
        RetireInspector();
        _root.SetMeta(name: "closed", value: true);
    }

    internal byte[] InspectorBytes(string file)
    {
        JsonElement binding = WorldJson.Find(rows: _state.Fixture.GetProperty(propertyName: "bindings"), key: "file",
                value: file);
        byte[] value = _state.Read(arg: file)
                ?? throw new InvalidDataException(message: "WORLD_INSPECTOR_MISSING " + file);
        WorldJson.Require(valid: value.Length is > 0 and <= 4194304 && WorldJson.Same(left: Convert.ToHexStringLower(
                inArray: SHA256.HashData(source: value)), right: WorldJson.Text(row: binding, name: "sha256")),
                code: "WORLD_INSPECTOR_HASH " + file);
        return value;
    }

    internal JsonElement InspectorDocument(string file, string id)
    {
        return WorldJson.Read(read: InspectorBytes, file: file, id: id);
    }

    internal void LightInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index is >= 0 and <= 2, code: "WORLD_INSPECTOR_LIGHT");
        _state.Choices[_state.ActiveId + ".light"] = index.ToString(provider: CultureInfo.InvariantCulture);
        _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Light").Select(idx: (int)index);
        ApplyInspectorLight();
        ShowInspector();
    }

    internal void ApplyInspectorLight()
    {
        _gateway.RequireThread();
        int index = int.Parse(s: _state.Choices.GetValueOrDefault(key: _state.ActiveId + ".light", defaultValue: "0"),
                provider: CultureInfo.InvariantCulture);
        if (_state.View is not null)
        {
            _state.View.ViewLight = index;
            _state.View.Project();
            _host.Library.FilterLibraryWorld(state: _state.Choices.GetValueOrDefault(key: _state.ActiveId + ".state",
                    defaultValue: ""));
        }

        if (_state.Building is not null)
        {
            OptionButton control = _root.GetNode<OptionButton>(path: InspectorBody + "Art/Content/Controls/Light");
            control.Select(idx: index == 1 ? 1 : 0);
            control.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)control.Selected);
        }

        if (_state.View is not null || _state.Building is not null || _state.Item is not null)
        {
            InspectorArt().Modulate = index switch
            {
                1 => new Color(r: 0.55f, g: 0.65f, b: 0.82f),
                2 => new Color(r: 0.95f, g: 0.82f, b: 0.62f),
                _ => Colors.White,
            };
        }
    }

    internal void ShowInspector()
    {
        _gateway.RequireThread();
        _root.GetNode<TextEdit>(path: InspectorBody + "Identity").Text = _state.ActiveId + "\n" + _state.InspectorStatus
                + "\n" + _state.Choices.GetValueOrDefault(key: _state.ActiveId + ".state",
                        defaultValue: "Choose current state");
        _root.GetNode<TextEdit>(path: InspectorBody + "Identity").Text += "\nView light: "
                + _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Light").Text;
    }

    internal void RetireInspector()
    {
        _gateway.RequireThread();
        _state.View?.Close();
        _state.View = null;
        _state.Building?.Detach();
        _state.Building = null;
        foreach (Node child in _root.GetNode(path: InspectorBody + "Art").GetChildren())
        {
            _root.GetNode(path: InspectorBody + "Art").RemoveChild(node: child);
            child.Free();
        }

        _state.Item = null;
    }

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly WorldInspectorState _state;
    private readonly WorldInspectorViews _host;

    private void AddInspectorChoice(Node parent, string name, IEnumerable<string> values)
    {
        _gateway.RequireThread();
        var choice = new OptionButton
        {
            Name = name,
            CustomMinimumSize = new Vector2(x: 120, y: 48),
            TooltipText = name
        };
        parent.AddChild(node: choice);
        foreach (string value in values)
        {
            choice.AddItem(label: value);
        }

        choice.ItemSelected += name switch
        {
            "CurrentState" => _host.StateInspector,
            "Portal" => PortalInspector,
            "Light" => LightInspector,
            _ => ZoomInspector,
        };
    }

    private void PortalInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index is >= 0 and <= 6, code: "WORLD_INSPECTOR_PORTAL");
        float pan = index == 0 ? 0 : (index <= 3 ? -1 : 1) * new[] { 800, 1520, 2240 }[(index - 1) % 3];
        _state.Choices[_state.ActiveId + ".portal"] = index.ToString(provider: CultureInfo.InvariantCulture);
        _host.TransformInspector(pan: pan, zoom: _state.Zoom);
    }

    private void ZoomInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index is >= 0 and <= 3, code: "WORLD_VIEW_TRANSFORM");
        _host.TransformInspector(pan: _state.Pan, zoom: 1 << (int)index);
    }

    private void PanInspector(double value)
    {
        _gateway.RequireThread();
        _host.TransformInspector(pan: (float)value, zoom: _state.Zoom);
    }

    private Node2D InspectorArt()
    {
        _gateway.RequireThread();
        return _state.Item is not null ? _state.Item.GetNode<Node2D>(path: "Groups/"
                + _state.ActiveId.Replace(oldChar: '-', newChar: '_') + "/ArtScroll/Canvas/Art")
                : _root.GetNode<Node2D>(path: InspectorBody + "Art/Content"
                        + (_state.Building is null ? "" : "/ArtScroll/Content/Art"));
    }

    private void StepInspector()
    {
        _gateway.RequireThread();
        _state.View?.Advance(elapsedSeconds: 0.125);
        _state.Building?.Tick(delta: 0.125);
        _host.Library.FilterLibraryWorld(state: _state.Choices.GetValueOrDefault(key: _state.ActiveId + ".state",
                defaultValue: ""));
    }
}

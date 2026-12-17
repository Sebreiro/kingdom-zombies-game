using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Audio;

/// <summary>Builds the audition panel of one audio preview and keeps its status and details current.</summary>
internal sealed class AudioPanel
{
    internal AudioPanel(MainThreadGateway gateway, Node2D root, AudioState state, AudioPlayback playback)
    {
        _gateway = gateway;
        _root = root;
        _state = state;
        _playback = playback;
    }

    internal void Build()
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = "Audio",
            CustomMinimumSize = new Vector2(x: 650, y: 500),
            FollowFocus = true
        };
        _root.AddChild(node: scroll);
        _state.Panel = new VBoxContainer { Name = "Content", CustomMinimumSize = new Vector2(x: 620, y: 900) };
        scroll.AddChild(node: _state.Panel);
        _state.Selector = new OptionButton { Name = "Event" };
        _state.Panel.AddChild(node: _state.Selector);
        foreach (string id in _state.Visible.Where(predicate: id => _state.Routes.ContainsKey(key: id))
                .Order(comparer: StringComparer.Ordinal))
        {
            _state.Selector.AddItem(label: id);
        }

        _state.Selector.ItemSelected += Select;
        _state.Loop = new CheckButton { Name = "Loop", Text = "Loop explicitly" };
        _state.Panel.AddChild(node: _state.Loop);
        _state.Mute = new CheckButton { Name = "Mute", Text = "Mute" };
        _state.Panel.AddChild(node: _state.Mute);
        _state.Mute.Toggled += Muted;
        var states = new OptionButton { Name = "CurrentState" };
        _state.Panel.AddChild(node: states);
        IEnumerable<JsonElement> examples = _state.Definition.ValueKind is JsonValueKind.Object
                ? _state.Definition.GetProperty(propertyName: "states").EnumerateArray() : [];
        foreach (JsonElement state in examples)
        {
            states.AddItem(label: AudioJson.Text(value: state, key: "id"));
        }

        states.ItemSelected += _playback.RestoreSelection;
        Button(text: "Play", action: _playback.Play);
        Button(text: "Stop", action: _playback.StopAudition);
        Button(text: "Stop all", action: _playback.StopAll);
        _state.Status = new Label { Name = "Status" };
        _state.Panel.AddChild(node: _state.Status);
        _state.Details = new TextEdit
        {
            Name = "Details",
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(x: 600, y: 320)
        };
        _state.Panel.AddChild(node: _state.Details);
        Volume(name: "Master", value: _state.Master);
        Volume(name: "Effects", value: _state.Effects);
        Volume(name: "Ambience", value: _state.Ambience);
        Limits();
        Refresh();
    }

    internal void Refresh()
    {
        _gateway.RequireThread();
        if (_state.Closed || _state.Panel is null || _state.Status is null || _state.Details is null
                || _state.Selector is null)
        {
            return;
        }

        foreach ((AudioStreamPlayer player, _, string route, _, _, _) in _state.Players.Values)
        {
            _playback.ApplyVolume(player: player, route: _state.Routes[route]);
        }

        bool muted = CurrentMuted();
        _state.Status.Text = (muted ? "Muted · Sound muted" : _state.Players.Count > 0 ? "Playing" : "Stopped")
                + " · time " + _state.Time.ToString(format: "F2", provider: CultureInfo.InvariantCulture) + "s";
        _state.Panel.SetMeta(name: "epoch", value: _state.Epoch);
        _state.Panel.SetMeta(name: "one_shots", value: _state.OneShots);
        _state.Panel.SetMeta(name: "players", value: _state.Players.Count);
        _state.Panel.SetMeta(name: "loops", value: string.Join(separator: ",", values: _state.Players.Values
                .Where(predicate: value => value.State).Select(selector: value => value.Route)
                .Order(comparer: StringComparer.Ordinal)));
        string details = string.Join(separator: "\n", values: _state.Errors);
        if (_state.Selector.ItemCount > 0)
        {
            JsonElement route = _state.Routes[_state.Selector.GetItemText(idx: _state.Selector.Selected)];
            details += "\n" + route.GetRawText();
            foreach (JsonElement variant in route.GetProperty(propertyName: "variants").EnumerateArray())
            {
                (JsonElement sample, JsonElement bank, string source) = _state.Samples[variant.GetString() ?? ""];
                details += "\n" + bank.GetRawText() + "\n" + sample.GetRawText() + "\nSource " + source;
            }

            if (route.GetProperty(propertyName: "warningsVisibleWhenMuted").GetBoolean())
            {
                string id = AudioJson.Text(value: route, key: "id");
                string warning = _state.Definition.GetProperty(propertyName: "warnings").TryGetProperty(
                        propertyName: id, value: out JsonElement message) ? message.GetString() ?? id : id;
                _state.Status.Text += "\nCritical visual warning: " + warning + " · " + string.Join(
                        separator: "; ", values: route
                                .GetProperty(propertyName: "visualPairs").EnumerateArray().Select(
                                        selector: value => value.GetString() ?? ""));
            }
        }

        _state.Details.Text = details + "\nSource/headless playback and lifetime only. New27 variants Not auditioned; "
                + "listening, loop seams and final mix remain04-32/33.";
    }

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly AudioState _state;
    private readonly AudioPlayback _playback;

    private void Button(string text, Action action)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = text.Replace(oldValue: " ", newValue: ""),
            Text = text,
            Disabled = text is "Play" && !_state.Visible.Any(predicate: id => _state.Routes.ContainsKey(key: id))
        };
        _state.Panel?.AddChild(node: button);
        button.Pressed += action;
    }

    private void Volume(string name, double value)
    {
        _gateway.RequireThread();
        var label = new Label { Text = name + " volume (%)" };
        _state.Panel?.AddChild(node: label);
        var slider = new HSlider { Name = name, MinValue = 0, MaxValue = 100, Step = 1, Value = value };
        _state.Panel?.AddChild(node: slider);
        slider.ValueChanged += amount => SetVolume(name: name, value: amount);
    }

    private void Limits()
    {
        _gateway.RequireThread();
        foreach (string name in new[] { "gameplayConcurrentLimit", "repeatedEffectLimit" })
        {
            var label = new Label { Text = name };
            _state.Panel?.AddChild(node: label);
            var input = new SpinBox
            {
                Name = name,
                MinValue = 1,
                MaxValue = name is "gameplayConcurrentLimit"
                        ? 128 : 24,
                Step = 1,
                Value = name is "gameplayConcurrentLimit" ? 24 : 4
            };
            _state.Panel?.AddChild(node: input);
            input.ValueChanged += _ => _playback.ReconcileLimits();
        }
    }

    private void SetVolume(string name, double value)
    {
        _gateway.RequireThread();
        if (_state.Closed)
        {
            return;
        }

        if (name is "Master")
        {
            _state.Master = value;
        }
        else if (name is "Effects")
        {
            _state.Effects = value;
        }
        else
        {
            _state.Ambience = value;
        }

        Refresh();
    }

    private void Muted(bool muted)
    {
        _gateway.RequireThread();
        if (!_state.Closed)
        {
            Refresh();
        }
    }

    private void Select(long index)
    {
        _gateway.RequireThread();
        if (!_state.Closed)
        {
            _playback.StopAudition();
            Refresh();
        }
    }

    private bool CurrentMuted()
    {
        _gateway.RequireThread();
        double channel = _state.Selector is not null && _state.Selector.ItemCount > 0
                && AudioJson.Text(value: _state.Routes[_state.Selector.GetItemText(idx: _state.Selector.Selected)],
                        key: "bus")
                is "Ambience"
                ? _state.Ambience : _state.Effects;
        return AudioPreview.IsMuted(muted: _state.Mute?.ButtonPressed ?? false, master: _state.Master,
                channel: channel);
    }
}

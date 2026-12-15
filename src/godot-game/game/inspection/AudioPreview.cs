using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Godot;
using KingdomZombies.Inspection.Audio;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns explicit audio auditions and the current state's native loop set.</summary>
internal sealed class AudioPreview : IDisposable
{
    /// <summary>Closes acceptance and releases the native players owned by this preview.</summary>
    public void Dispose()
    {
        Close();
    }

    internal AudioPreview(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read, string category)
    {
        _root = root;
        _gateway = gateway;
        _gateway.RequireThread();
        _state = new AudioState();
        _playback = new AudioPlayback(gateway: gateway, root: root, state: _state, trigger: Trigger, restore: Restore,
                refresh: Refresh);
        _state.Epoch = NextEpoch();
        Load(read: read, category: category);
        Build();
    }

    internal long Epoch => _state.Epoch;

    internal string Status => !_state.Visible.Any(predicate: id => _state.Routes.ContainsKey(key: id))
            ? "Unavailable — audio data; choose Recheck resources"
            : "Partial — audio audition ready; listening/mix acceptance pending";

    internal static long NextEpoch()
    {
        return Interlocked.Increment(location: ref _nextEpoch);
    }

    internal static bool Accepts(long completion, long current, bool accepting)
    {
        return accepting && completion == current;
    }

    internal static bool IsMuted(bool muted, double master, double channel)
    {
        return muted || master == 0 || channel == 0;
    }

    internal static int VariantIndex(int count, int previous, uint draw)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value: count);
        if (count == 1)
        {
            return 0;
        }

        int selected = (int)(draw % (uint)(previous >= 0 ? count - 1 : count));
        return previous >= 0 && selected >= previous ? selected + 1 : selected;
    }

    internal static string[] Ids(string category)
    {
        return category is "Audio" or "" ? [.. Enumerable.Range(start: 1, count: 30).Select(selector: number =>
                "AU-" + number.ToString(format: "00", provider: CultureInfo.InvariantCulture))] : [];
    }

    internal static bool Handles(string id)
    {
        return Ids(category: "Audio").Contains(value: id, comparer: StringComparer.Ordinal);
    }

    internal static AudioPreview Open(InspectionShell? shell, MainThreadGateway gateway,
            Func<string, byte[]?> read, string category)
    {
        gateway.RequireThread();
        var root = new Node2D { Name = "AudioPreview" };
        var preview = new AudioPreview(root: root, gateway: gateway, read: read, category: category);
        shell?.Install(preview: root);
        return preview;
    }

    internal static string ResolveSource(JsonElement pack, JsonElement sample, JsonElement actions)
    {
        string id = AudioSources.SourceText(owner: sample, field: "id", id: "sample");
        if (sample.TryGetProperty(propertyName: "source", value: out JsonElement original))
        {
            AudioSources.ValidateOriginal(source: original, id: id);
            return original.GetRawText();
        }

        string reference = AudioSources.SourceText(owner: sample, field: "sourceId", id: id);
        return reference switch
        {
            "generated-food-crunch" => AudioSources.GeneratedSource(pack: pack, sample: sample, id: id),
            "action.2790.full" => AudioSources.SharedSource(pack: pack, sample: sample, actions: actions, id: id),
            _ => AudioSources.DonorSource(pack: pack, sample: sample, id: id, reference: reference),
        };
    }

    internal void Tick(double delta)
    {
        _gateway.RequireThread();
        if (_state.Closed)
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(value: delta);
        _state.Time += double.IsFinite(d: delta) ? delta : 0;
        var completed = new List<long>();
        foreach ((long id, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route, string Sample, int Priority,
                bool State) player) in _state.Players)
        {
            if (!player.Player.Playing)
            {
                completed.Add(item: id);
            }
        }
        foreach (long id in completed)
        {
            _playback.Remove(id: id);
        }

        Refresh();
    }

    internal void Close()
    {
        _gateway.RequireThread();
        _state.Closed = true;
        _state.Epoch = NextEpoch();
        _playback.StopAll();
        _state.Routes.Clear();
        _state.Samples.Clear();
        _state.Banks.Clear();
        if (_state.Panel is not null)
        {
            Node scroll = _state.Panel.GetParent();
            _root.RemoveChild(node: scroll);
            scroll.Free();
        }

        _state.Panel = null;
        _state.Selector = null;
        _state.Status = null;
        _state.Details = null;
        _state.Loop = null;
        _state.Mute = null;
    }

    internal bool Trigger(string routeId, string eventId, long epoch, bool loop, bool restoring)
    {
        _gateway.RequireThread();
        if (!Accepts(completion: epoch, current: _state.Epoch, accepting: !_state.Closed)
                || !_state.Routes.TryGetValue(key: routeId, value: out JsonElement route))
        {
            return false;
        }

        if (restoring && AudioJson.Text(value: route.GetProperty(propertyName: "lifecycle"), key: "mode")
                is not "current-state-loop")
        {
            return false;
        }

        if (!restoring && (_committed.Contains(item: eventId) || _last.TryGetValue(key: routeId,
                value: out double last)
                && (_state.Time - last) * 1000 < AudioJson.Number(value: route, key: "cooldownMilliseconds")))
        {
            return false;
        }

        if (!_playback.Admit(routeId: routeId, route: route))
        {
            return false;
        }

        string[] variants = [.. route.GetProperty(propertyName: "variants").EnumerateArray()
                .Select(selector: value => value.GetString() ?? "")];
        int previous = _variants.GetValueOrDefault(key: routeId, defaultValue: -1);
        int choices = previous >= 0 && variants.Length > 1 ? variants.Length - 1 : variants.Length;
        int next = VariantIndex(count: variants.Length, previous: previous,
                draw: _playback.DrawVariant(choices: choices));
        string sample = variants[next];
        _variants[routeId] = next;
        _playback.Start(routeId: routeId, sampleId: sample, route: route, loop: loop, restoring: restoring);
        if (!restoring)
        {
            _last[routeId] = _state.Time;
            _committed.Add(item: eventId);
            _state.OneShots++;
        }

        Refresh();
        return true;
    }

    internal void Restore(string[] routes)
    {
        _gateway.RequireThread();
        if (_state.Closed)
        {
            return;
        }

        string[] wanted = [.. routes.Distinct(comparer: StringComparer.Ordinal).Where(predicate: id =>
                _state.Routes.TryGetValue(key: id, value: out JsonElement route)
                        && AudioJson.Text(value: route.GetProperty(propertyName: "lifecycle"), key: "mode")
                        is "current-state-loop")];
        foreach (long id in _state.Players.Where(predicate: pair => !pair.Value.State
                || !wanted.Contains(value: pair.Value.Route, comparer: StringComparer.Ordinal))
                .Select(selector: pair => pair.Key).ToArray())
        {
            _playback.Remove(id: id);
        }

        foreach (string id in wanted)
        {
            if (!_state.Players.Values.Any(predicate: value => value.State
                    && AudioJson.Same(left: value.Route, right: id)))
            {
                Trigger(routeId: id, eventId: "", epoch: _state.Epoch, loop: true, restoring: true);
            }
        }

        Refresh();
    }

    private const string Fixture = "content/fixtures/audio-states.json";
    private const string Events = "content/audio/events.json";
    private static long _nextEpoch;
    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly AudioState _state;
    private readonly AudioPlayback _playback;
    private readonly Dictionary<string, double> _last = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, int> _variants = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<string> _committed = new(comparer: StringComparer.Ordinal);

    private void Load(Func<string, byte[]?> read, string category)
    {
        try
        {
            _state.Definition = AudioJson.Parse(bytes: read(arg: Fixture), file: Fixture);
            _state.VariantState = _state.Definition.GetProperty(propertyName: "variantSeed").GetUInt32();
            AudioJson.Require(valid: _state.VariantState > 0, file: Fixture, field: "variantSeed", value: "0",
                    reason: "owned replayable variant seed must be nonzero");
            _state.Catalog = Bound(read: read, file: Events);
            foreach (string pack in new[] { "content/packs/audio-actions.json",
                    "content/packs/audio-interface-ambience.json" })
            {
                LoadPack(read: read, file: pack);
            }

            foreach (JsonElement entry in _state.Catalog.GetProperty(propertyName: "events").EnumerateArray())
            {
                foreach (JsonElement route in entry.GetProperty(propertyName: "routes").EnumerateArray())
                {
                    LoadRoute(route: route);
                    if (AudioJson.Same(left: AudioJson.Text(value: entry, key: "category"), right: category))
                    {
                        _state.Visible.Add(item: AudioJson.Text(value: route, key: "id"));
                    }
                }
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException
                or InvalidOperationException or KeyNotFoundException or ArgumentException)
        {
            _state.Errors.Add(item: error.Message);
        }
    }

    private JsonElement Bound(Func<string, byte[]?> read, string file)
    {
        byte[]? bytes = read(arg: file);
        JsonElement binding = _state.Definition.GetProperty(propertyName: "bindings").EnumerateArray()
                .Single(predicate: value => AudioJson.Same(left: AudioJson.Text(value: value, key: "file"),
                        right: file));
        AudioJson.Require(valid: bytes is not null
                && AudioJson.Same(left: AudioJson.Hash(bytes: bytes),
                        right: AudioJson.Text(value: binding, key: "sha256")),
                file: file,
                field: "sha256", value: AudioJson.Text(value: binding, key: "sha256"),
                reason: "current binding hash mismatch");
        return AudioJson.Parse(bytes: bytes, file: file);
    }

    private void LoadPack(Func<string, byte[]?> read, string file)
    {
        try
        {
            JsonElement pack = Bound(read: read, file: file);
            JsonElement bank = pack.GetProperty(propertyName: "bank");
            string path = AudioJson.Text(value: bank, key: "path");
            AudioJson.Require(valid: path is "assets/audio/actions.wav" or "assets/audio/interface-ambience.wav",
                    file: file,
                    field: "bank.path", value: path, reason: "noncanonical audio bank");
            byte[]? bytes = read(arg: path);
            AudioJson.Require(valid: bytes is not null, file: path, field: "bytes", value: "read",
                    reason: "missing PCM bank");
            foreach (JsonElement sample in pack.GetProperty(propertyName: "samples").EnumerateArray())
            {
                try
                {
                    AudioSources.ExtractPcm(bytes: bytes ?? [], bank: bank, sample: sample);
                    string id = AudioJson.Text(value: sample, key: "id");
                    bool shared = sample.TryGetProperty(propertyName: "sourceId", value: out JsonElement reference)
                            && reference.GetString() is "action.2790.full";
                    JsonElement actions = shared ? Bound(read: read, file: "content/packs/audio-actions.json")
                            : default;
                    string source = ResolveSource(pack: pack, sample: sample, actions: actions);
                    _state.Samples.Add(key: id, value: (sample, bank, source));
                    _state.Banks[path] = bytes ?? [];
                }
                catch (Exception error) when (error is InvalidDataException or InvalidOperationException
                        or KeyNotFoundException or ArgumentException)
                {
                    _state.Errors.Add(item: file + ", field samples, value " + sample.GetRawText() + " — "
                            + error.Message);
                }
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or InvalidOperationException
                or KeyNotFoundException or ArgumentException)
        {
            _state.Errors.Add(item: file + ", field pack, value read — " + error.Message);
        }
    }

    private void LoadRoute(JsonElement route)
    {
        string id = AudioJson.Text(value: route, key: "id");
        try
        {
            JsonElement variants = route.GetProperty(propertyName: "variants");
            AudioJson.Require(valid: variants.GetArrayLength() is > 0 and <= 64 && variants.EnumerateArray().All(
                    predicate: variant => _state.Samples.ContainsKey(key: variant.GetString() ?? "")), file: Events,
                    field: "variants", value: id, reason: "missing or invalid sample binding");
            double gain = route.GetProperty(propertyName: "gainLinear").GetDouble();
            AudioJson.Require(valid: double.IsFinite(d: gain) && gain is >= 0 and <= 1
                    && AudioJson.Number(value: route, key: "priority") is >= 0 and <= 100
                    && AudioJson.Number(value: route, key: "cooldownMilliseconds") is >= 0 and <= 60000
                    && AudioJson.Text(value: route, key: "bus") is "Effects" or "Ambience", file: Events, field: "mix",
                    value: id, reason: "invalid gain/bus/priority/cooldown");
            _state.Routes.Add(key: id, value: route);
        }
        catch (Exception error) when (error is InvalidDataException or InvalidOperationException
                or KeyNotFoundException or ArgumentException)
        {
            _state.Errors.Add(item: Events + ", field routes, value " + id + " — " + error.Message);
        }
    }

    private void Build()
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

    private void Refresh()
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

    private bool CurrentMuted()
    {
        _gateway.RequireThread();
        double channel = _state.Selector is not null && _state.Selector.ItemCount > 0
                && AudioJson.Text(value: _state.Routes[_state.Selector.GetItemText(idx: _state.Selector.Selected)],
                        key: "bus")
                is "Ambience"
                ? _state.Ambience : _state.Effects;
        return IsMuted(muted: _state.Mute?.ButtonPressed ?? false, master: _state.Master, channel: channel);
    }
}

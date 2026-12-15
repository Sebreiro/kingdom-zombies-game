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
        _epoch = NextEpoch();
        Load(read: read, category: category);
        Build();
    }

    internal long Epoch => _epoch;

    internal string Status => !_visible.Any(predicate: id => _routes.ContainsKey(key: id))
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
        if (_closed)
        {
            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(value: delta);
        _time += double.IsFinite(d: delta) ? delta : 0;
        var completed = new List<long>();
        foreach ((long id, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route, string Sample, int Priority,
                bool State) player) in _players)
        {
            if (!player.Player.Playing)
            {
                completed.Add(item: id);
            }
        }
        foreach (long id in completed)
        {
            Remove(id: id);
        }

        Refresh();
    }

    internal void Close()
    {
        _gateway.RequireThread();
        _closed = true;
        _epoch = NextEpoch();
        StopAll();
        _routes.Clear();
        _samples.Clear();
        _banks.Clear();
        if (_panel is not null)
        {
            Node scroll = _panel.GetParent();
            _root.RemoveChild(node: scroll);
            scroll.Free();
        }

        _panel = null;
        _selector = null;
        _status = null;
        _details = null;
        _loop = null;
        _mute = null;
    }

    internal bool Trigger(string routeId, string eventId, long epoch, bool loop, bool restoring)
    {
        _gateway.RequireThread();
        if (!Accepts(completion: epoch, current: _epoch, accepting: !_closed)
                || !_routes.TryGetValue(key: routeId, value: out JsonElement route))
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
                && (_time - last) * 1000 < AudioJson.Number(value: route, key: "cooldownMilliseconds")))
        {
            return false;
        }

        if (!Admit(routeId: routeId, route: route))
        {
            return false;
        }

        string[] variants = [.. route.GetProperty(propertyName: "variants").EnumerateArray()
                .Select(selector: value => value.GetString() ?? "")];
        int previous = _variants.GetValueOrDefault(key: routeId, defaultValue: -1);
        int choices = previous >= 0 && variants.Length > 1 ? variants.Length - 1 : variants.Length;
        int next = VariantIndex(count: variants.Length, previous: previous,
                draw: DrawVariant(choices: choices));
        string sample = variants[next];
        _variants[routeId] = next;
        Start(routeId: routeId, sampleId: sample, route: route, loop: loop, restoring: restoring);
        if (!restoring)
        {
            _last[routeId] = _time;
            _committed.Add(item: eventId);
            _oneShots++;
        }

        Refresh();
        return true;
    }

    internal void Restore(string[] routes)
    {
        _gateway.RequireThread();
        if (_closed)
        {
            return;
        }

        string[] wanted = [.. routes.Distinct(comparer: StringComparer.Ordinal).Where(predicate: id =>
                _routes.TryGetValue(key: id, value: out JsonElement route) && AudioJson.Text(value: route.GetProperty(
                        propertyName: "lifecycle"), key: "mode") is "current-state-loop")];
        foreach (long id in _players.Where(predicate: pair => !pair.Value.State
                || !wanted.Contains(value: pair.Value.Route, comparer: StringComparer.Ordinal))
                .Select(selector: pair => pair.Key).ToArray())
        {
            Remove(id: id);
        }

        foreach (string id in wanted)
        {
            if (!_players.Values.Any(predicate: value => value.State && AudioJson.Same(left: value.Route, right: id)))
            {
                Trigger(routeId: id, eventId: "", epoch: _epoch, loop: true, restoring: true);
            }
        }

        Refresh();
    }

    private const string Fixture = "content/fixtures/audio-states.json";
    private const string Events = "content/audio/events.json";
    private static long _nextEpoch;
    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly Dictionary<string, JsonElement> _routes = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, (JsonElement Sample, JsonElement Bank, string Source)> _samples = new(
            comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> _banks = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<long, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route,
        string Sample, int Priority, bool State)> _players = [];
    private readonly Dictionary<string, double> _last = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, int> _variants = new(comparer: StringComparer.Ordinal);
    private readonly HashSet<string> _committed = new(comparer: StringComparer.Ordinal);
    private readonly List<string> _errors = [];
    private readonly List<string> _visible = [];
    private JsonElement _definition;
    private JsonElement _catalog;
    private VBoxContainer? _panel;
    private OptionButton? _selector;
    private Label? _status;
    private TextEdit? _details;
    private CheckButton? _loop;
    private CheckButton? _mute;
    private long _epoch;
    private long _serial;
    private int _oneShots;
    private double _time;
    private double _master = 80;
    private double _effects = 80;
    private double _ambience = 60;
    private bool _closed;
    private uint _variantState = 290029;

    private void Load(Func<string, byte[]?> read, string category)
    {
        try
        {
            _definition = AudioJson.Parse(bytes: read(arg: Fixture), file: Fixture);
            _variantState = _definition.GetProperty(propertyName: "variantSeed").GetUInt32();
            AudioJson.Require(valid: _variantState > 0, file: Fixture, field: "variantSeed", value: "0",
                    reason: "owned replayable variant seed must be nonzero");
            _catalog = Bound(read: read, file: Events);
            foreach (string pack in new[] { "content/packs/audio-actions.json",
                    "content/packs/audio-interface-ambience.json" })
            {
                LoadPack(read: read, file: pack);
            }

            foreach (JsonElement entry in _catalog.GetProperty(propertyName: "events").EnumerateArray())
            {
                foreach (JsonElement route in entry.GetProperty(propertyName: "routes").EnumerateArray())
                {
                    LoadRoute(route: route);
                    if (AudioJson.Same(left: AudioJson.Text(value: entry, key: "category"), right: category))
                    {
                        _visible.Add(item: AudioJson.Text(value: route, key: "id"));
                    }
                }
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException
                or InvalidOperationException or KeyNotFoundException or ArgumentException)
        {
            _errors.Add(item: error.Message);
        }
    }

    private JsonElement Bound(Func<string, byte[]?> read, string file)
    {
        byte[]? bytes = read(arg: file);
        JsonElement binding = _definition.GetProperty(propertyName: "bindings").EnumerateArray()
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
                    _samples.Add(key: id, value: (sample, bank, source));
                    _banks[path] = bytes ?? [];
                }
                catch (Exception error) when (error is InvalidDataException or InvalidOperationException
                        or KeyNotFoundException or ArgumentException)
                {
                    _errors.Add(item: file + ", field samples, value " + sample.GetRawText() + " — " + error.Message);
                }
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or InvalidOperationException
                or KeyNotFoundException or ArgumentException)
        {
            _errors.Add(item: file + ", field pack, value read — " + error.Message);
        }
    }

    private void LoadRoute(JsonElement route)
    {
        string id = AudioJson.Text(value: route, key: "id");
        try
        {
            JsonElement variants = route.GetProperty(propertyName: "variants");
            AudioJson.Require(valid: variants.GetArrayLength() is > 0 and <= 64 && variants.EnumerateArray().All(
                    predicate: variant => _samples.ContainsKey(key: variant.GetString() ?? "")), file: Events,
                    field: "variants", value: id, reason: "missing or invalid sample binding");
            double gain = route.GetProperty(propertyName: "gainLinear").GetDouble();
            AudioJson.Require(valid: double.IsFinite(d: gain) && gain is >= 0 and <= 1
                    && AudioJson.Number(value: route, key: "priority") is >= 0 and <= 100
                    && AudioJson.Number(value: route, key: "cooldownMilliseconds") is >= 0 and <= 60000
                    && AudioJson.Text(value: route, key: "bus") is "Effects" or "Ambience", file: Events, field: "mix",
                    value: id, reason: "invalid gain/bus/priority/cooldown");
            _routes.Add(key: id, value: route);
        }
        catch (Exception error) when (error is InvalidDataException or InvalidOperationException
                or KeyNotFoundException or ArgumentException)
        {
            _errors.Add(item: Events + ", field routes, value " + id + " — " + error.Message);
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
        _panel = new VBoxContainer { Name = "Content", CustomMinimumSize = new Vector2(x: 620, y: 900) };
        scroll.AddChild(node: _panel);
        _selector = new OptionButton { Name = "Event" };
        _panel.AddChild(node: _selector);
        foreach (string id in _visible.Where(predicate: id => _routes.ContainsKey(key: id))
                .Order(comparer: StringComparer.Ordinal))
        {
            _selector.AddItem(label: id);
        }

        _selector.ItemSelected += Select;
        _loop = new CheckButton { Name = "Loop", Text = "Loop explicitly" };
        _panel.AddChild(node: _loop);
        _mute = new CheckButton { Name = "Mute", Text = "Mute" };
        _panel.AddChild(node: _mute);
        _mute.Toggled += Muted;
        var states = new OptionButton { Name = "CurrentState" };
        _panel.AddChild(node: states);
        IEnumerable<JsonElement> examples = _definition.ValueKind is JsonValueKind.Object
                ? _definition.GetProperty(propertyName: "states").EnumerateArray() : [];
        foreach (JsonElement state in examples)
        {
            states.AddItem(label: AudioJson.Text(value: state, key: "id"));
        }

        states.ItemSelected += RestoreSelection;
        Button(text: "Play", action: Play);
        Button(text: "Stop", action: StopAudition);
        Button(text: "Stop all", action: StopAll);
        _status = new Label { Name = "Status" };
        _panel.AddChild(node: _status);
        _details = new TextEdit
        {
            Name = "Details",
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(x: 600, y: 320)
        };
        _panel.AddChild(node: _details);
        Volume(name: "Master", value: _master);
        Volume(name: "Effects", value: _effects);
        Volume(name: "Ambience", value: _ambience);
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
            Disabled = text is "Play" && !_visible.Any(predicate: id => _routes.ContainsKey(key: id))
        };
        _panel?.AddChild(node: button);
        button.Pressed += action;
    }

    private void Volume(string name, double value)
    {
        _gateway.RequireThread();
        var label = new Label { Text = name + " volume (%)" };
        _panel?.AddChild(node: label);
        var slider = new HSlider { Name = name, MinValue = 0, MaxValue = 100, Step = 1, Value = value };
        _panel?.AddChild(node: slider);
        slider.ValueChanged += amount => SetVolume(name: name, value: amount);
    }

    private void Limits()
    {
        _gateway.RequireThread();
        foreach (string name in new[] { "gameplayConcurrentLimit", "repeatedEffectLimit" })
        {
            var label = new Label { Text = name };
            _panel?.AddChild(node: label);
            var input = new SpinBox
            {
                Name = name,
                MinValue = 1,
                MaxValue = name is "gameplayConcurrentLimit"
                        ? 128 : 24,
                Step = 1,
                Value = name is "gameplayConcurrentLimit" ? 24 : 4
            };
            _panel?.AddChild(node: input);
            input.ValueChanged += _ => ReconcileLimits();
        }
    }

    private void SetVolume(string name, double value)
    {
        _gateway.RequireThread();
        if (_closed)
        {
            return;
        }

        if (name is "Master")
        {
            _master = value;
        }
        else if (name is "Effects")
        {
            _effects = value;
        }
        else
        {
            _ambience = value;
        }

        Refresh();
    }

    private void Muted(bool muted)
    {
        _gateway.RequireThread();
        if (!_closed)
        {
            Refresh();
        }
    }

    private void Select(long index)
    {
        _gateway.RequireThread();
        if (!_closed)
        {
            StopAudition();
            Refresh();
        }
    }

    // Retain admitted streams at Play time because short one-shots may retire before the post-draw observation.
    private void Play()
    {
        _gateway.RequireThread();
        if (_closed || _selector is null || _selector.ItemCount == 0)
        {
            return;
        }

        StopAudition();
        if (!Trigger(routeId: _selector.GetItemText(idx: _selector.Selected), eventId: "audition."
                + (++_serial).ToString(provider: CultureInfo.InvariantCulture), epoch: _epoch,
                loop: _loop?.ButtonPressed ?? false, restoring: false))
        {
            return;
        }

        var overlap = new List<object>();
        object? cue = null;
        foreach ((long id, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route, string Sample, int Priority,
                bool State) active) in _players.OrderBy(keySelector: pair => pair.Value.Route,
                        comparer: StringComparer.Ordinal))
        {
            bool playing = active.Player.Playing;
            if (id != _serial && (!active.State || !playing))
            {
                continue;
            }

            object binding = PlaybackBinding(routeId: active.Route, sampleId: active.Sample,
                    volumeDb: active.Player.VolumeDb, playing: playing, state: active.State,
                    loopFrames: active.Stream.LoopMode == AudioStreamWav.LoopModeEnum.Forward
                            ? [active.Stream.LoopBegin, active.Stream.LoopEnd] : null);
            if (id == _serial)
            {
                cue = binding;
            }
            else
            {
                overlap.Add(item: binding);
            }
        }

        var receipt = new
        {
            epoch = _epoch,
            serial = _serial,
            oneShots = _oneShots,
            catalogVersion = AudioJson.Number(value: _catalog, key: "version"),
            masterPercent = _master,
            effectsPercent = _effects,
            ambiencePercent = _ambience,
            muted = _mute?.ButtonPressed ?? false,
            cue,
            overlap,
        };
        _panel?.SetMeta(name: "audition", value: JsonSerializer.Serialize(value: receipt));
    }

    private object PlaybackBinding(string routeId, string sampleId, float volumeDb, bool playing, bool state,
            int[]? loopFrames)
    {
        JsonElement route = _routes[routeId];
        (JsonElement sample, _, _) = _samples[sampleId];
        return new
        {
            route = routeId,
            variant = sampleId,
            version = AudioJson.Number(value: sample, key: "version"),
            wavSha256 = AudioJson.Text(value: sample, key: "sha256"),
            pcmSha256 = AudioJson.Text(value: sample, key: "pcmSha256"),
            bus = AudioJson.Text(value: route, key: "bus"),
            gainLinear = route.GetProperty(propertyName: "gainLinear").GetDouble(),
            volumeDb,
            playing,
            stateLoop = state,
            loopFrames,
        };
    }

    private void RestoreSelection(long index)
    {
        _gateway.RequireThread();
        if (!_closed)
        {
            Restore(routes: [.. _definition.GetProperty(propertyName: "states")[(int)index]
                    .GetProperty(propertyName: "loops").EnumerateArray().Select(selector: value => value.GetString()
                            ?? "")]);
        }
    }

    private bool Admit(string routeId, JsonElement route)
    {
        _gateway.RequireThread();
        int global = (int)(_panel?.GetNode<SpinBox>(path: "gameplayConcurrentLimit").Value ?? 24);
        int effect = (int)(_panel?.GetNode<SpinBox>(path: "repeatedEffectLimit").Value ?? 4);
        effect = Math.Min(val1: effect, val2: AudioJson.Number(value: route.GetProperty(propertyName: "repetition"),
                key: "maximumOverlap"));
        while (_players.Count >= global || _players.Values.Count(predicate: value => AudioJson.Same(
                left: value.Route, right: routeId)) >= effect)
        {
            bool repeated = _players.Values.Count(predicate: value => AudioJson.Same(left: value.Route,
                    right: routeId)) >= effect;
            KeyValuePair<long, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route,
                string Sample, int Priority, bool State)>[] candidates = [.. _players.Where(predicate: pair =>
                        (!repeated || AudioJson.Same(left: pair.Value.Route, right: routeId))
                                && pair.Value.Priority <= AudioJson.Number(value: route, key: "priority"))
                        .OrderBy(keySelector: pair => pair.Value.Priority).ThenBy(keySelector: pair => pair.Key)];
            if (candidates.Length == 0)
            {
                return false;
            }

            Remove(id: candidates[0].Key);
        }

        return true;
    }

    private void ReconcileLimits()
    {
        _gateway.RequireThread();
        if (_closed || _panel is null)
        {
            return;
        }

        int global = (int)_panel.GetNode<SpinBox>(path: "gameplayConcurrentLimit").Value;
        int effect = (int)_panel.GetNode<SpinBox>(path: "repeatedEffectLimit").Value;
        foreach (long id in _players.OrderByDescending(keySelector: pair => pair.Value.Priority)
                .ThenByDescending(keySelector: pair => pair.Key).Skip(count: global)
                .Select(selector: pair => pair.Key).ToArray())
        {
            Remove(id: id);
        }

        foreach (string route in _players.Values.Select(selector: value => value.Route).Distinct(
                comparer: StringComparer.Ordinal).ToArray())
        {
            foreach (long id in _players.Where(predicate: pair => AudioJson.Same(left: pair.Value.Route, right: route))
                    .OrderByDescending(keySelector: pair => pair.Key).Skip(count: effect)
                    .Select(selector: pair => pair.Key).ToArray())
            {
                Remove(id: id);
            }
        }

        Refresh();
    }

    private void Start(string routeId, string sampleId, JsonElement route, bool loop, bool restoring)
    {
        _gateway.RequireThread();
        (JsonElement sample, JsonElement bank, _) = _samples[sampleId];
        byte[] pcm = AudioSources.ExtractPcm(bytes: _banks[AudioJson.Text(value: bank, key: "path")], bank: bank,
                sample: sample);
        var stream = new AudioStreamWav
        {
            Data = pcm,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = 44100,
            Stereo = true,
            LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward
                    : AudioStreamWav.LoopModeEnum.Disabled,
            LoopBegin = 0,
            LoopEnd = AudioJson.Number(value: sample, key: "frames")
        };
        var player = new AudioStreamPlayer
        {
            Name = "Player" + (++_serial).ToString(
                    provider: CultureInfo.InvariantCulture),
            Stream = stream,
            MaxPolyphony = 1
        };
        player.SetMeta(name: "route", value: routeId);
        player.SetMeta(name: "sample", value: sampleId);
        player.SetMeta(name: "epoch", value: _epoch);
        player.SetMeta(name: "state_loop", value: restoring);
        _root.AddChild(node: player);
        _players.Add(key: _serial, value: (player, stream, routeId, sampleId,
                AudioJson.Number(value: route, key: "priority"), restoring));
        ApplyVolume(player: player, route: route);
        player.Play(fromPosition: 0);
    }

    private uint DrawVariant(int choices)
    {
        uint maximum = uint.MaxValue - (uint.MaxValue % (uint)choices);
        do
        {
            _variantState ^= _variantState << 13;
            _variantState ^= _variantState >> 17;
            _variantState ^= _variantState << 5;
        }
        while (_variantState > maximum);
        return (_variantState - 1) % (uint)choices;
    }

    private void ApplyVolume(AudioStreamPlayer player, JsonElement route)
    {
        _gateway.RequireThread();
        double volume = (_mute?.ButtonPressed ?? false) ? 0 : _master / 100 * (AudioJson.Text(value: route, key: "bus")
                is "Ambience" ? _ambience : _effects) / 100 * route.GetProperty(propertyName: "gainLinear").GetDouble();
        player.VolumeDb = volume <= 0 ? -80 : (float)(20 * Math.Log10(d: volume));
    }

    private void Remove(long id)
    {
        _gateway.RequireThread();
        (AudioStreamPlayer player, AudioStreamWav stream, _, _, _, _) = _players[id];
        _players.Remove(key: id);
        player.Stop();
        player.Stream = null;
        _root.RemoveChild(node: player);
        player.Free();
        stream.Dispose();
    }

    private void StopAudition()
    {
        _gateway.RequireThread();
        foreach (long id in _players.Where(predicate: pair => !pair.Value.State)
                .Select(selector: pair => pair.Key).ToArray())
        {
            Remove(id: id);
        }

        if (!_closed)
        {
            Refresh();
        }
    }

    private void StopAll()
    {
        _gateway.RequireThread();
        foreach (long id in _players.Keys.ToArray())
        {
            Remove(id: id);
        }

        if (!_closed)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        _gateway.RequireThread();
        if (_closed || _panel is null || _status is null || _details is null || _selector is null)
        {
            return;
        }

        foreach ((AudioStreamPlayer player, _, string route, _, _, _) in _players.Values)
        {
            ApplyVolume(player: player, route: _routes[route]);
        }

        bool muted = CurrentMuted();
        _status.Text = (muted ? "Muted · Sound muted" : _players.Count > 0 ? "Playing" : "Stopped")
                + " · time " + _time.ToString(format: "F2", provider: CultureInfo.InvariantCulture) + "s";
        _panel.SetMeta(name: "epoch", value: _epoch);
        _panel.SetMeta(name: "one_shots", value: _oneShots);
        _panel.SetMeta(name: "players", value: _players.Count);
        _panel.SetMeta(name: "loops", value: string.Join(separator: ",", values: _players.Values
                .Where(predicate: value => value.State).Select(selector: value => value.Route)
                .Order(comparer: StringComparer.Ordinal)));
        string details = string.Join(separator: "\n", values: _errors);
        if (_selector.ItemCount > 0)
        {
            JsonElement route = _routes[_selector.GetItemText(idx: _selector.Selected)];
            details += "\n" + route.GetRawText();
            foreach (JsonElement variant in route.GetProperty(propertyName: "variants").EnumerateArray())
            {
                (JsonElement sample, JsonElement bank, string source) = _samples[variant.GetString() ?? ""];
                details += "\n" + bank.GetRawText() + "\n" + sample.GetRawText() + "\nSource " + source;
            }

            if (route.GetProperty(propertyName: "warningsVisibleWhenMuted").GetBoolean())
            {
                string id = AudioJson.Text(value: route, key: "id");
                string warning = _definition.GetProperty(propertyName: "warnings").TryGetProperty(
                        propertyName: id, value: out JsonElement message) ? message.GetString() ?? id : id;
                _status.Text += "\nCritical visual warning: " + warning + " · " + string.Join(
                        separator: "; ", values: route
                                .GetProperty(propertyName: "visualPairs").EnumerateArray().Select(
                                        selector: value => value.GetString() ?? ""));
            }
        }

        _details.Text = details + "\nSource/headless playback and lifetime only. New27 variants Not auditioned; "
                + "listening, loop seams and final mix remain04-32/33.";
    }

    private bool CurrentMuted()
    {
        _gateway.RequireThread();
        double channel = _selector is not null && _selector.ItemCount > 0
                && AudioJson.Text(value: _routes[_selector.GetItemText(idx: _selector.Selected)], key: "bus")
                is "Ambience"
                ? _ambience : _effects;
        return IsMuted(muted: _mute?.ButtonPressed ?? false, master: _master, channel: channel);
    }
}

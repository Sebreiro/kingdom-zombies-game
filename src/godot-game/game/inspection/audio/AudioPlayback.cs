using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Audio;

/// <summary>Owns the native players of one audio preview: audition, admission, volume and retirement.</summary>
internal sealed class AudioPlayback
{
    internal AudioPlayback(MainThreadGateway gateway, Node2D root, AudioState state,
            Func<string, string, long, bool, bool, bool> trigger, Action<string[]> restore, Action refresh)
    {
        _gateway = gateway;
        _root = root;
        _state = state;
        _trigger = trigger;
        _restore = restore;
        _refresh = refresh;
    }

    // Retain admitted streams at Play time because short one-shots may retire before the post-draw observation.
    internal void Play()
    {
        _gateway.RequireThread();
        if (_state.Closed || _state.Selector is null || _state.Selector.ItemCount == 0)
        {
            return;
        }

        StopAudition();
        if (!_trigger(arg1: _state.Selector.GetItemText(idx: _state.Selector.Selected), arg2: "audition."
                + (++_serial).ToString(provider: CultureInfo.InvariantCulture), arg3: _state.Epoch,
                arg4: _state.Loop?.ButtonPressed ?? false, arg5: false))
        {
            return;
        }

        var overlap = new List<object>();
        object? cue = null;
        foreach ((long id, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route, string Sample, int Priority,
                bool State) active) in _state.Players.OrderBy(keySelector: pair => pair.Value.Route,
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
            epoch = _state.Epoch,
            serial = _serial,
            oneShots = _state.OneShots,
            catalogVersion = AudioJson.Number(value: _state.Catalog, key: "version"),
            masterPercent = _state.Master,
            effectsPercent = _state.Effects,
            ambiencePercent = _state.Ambience,
            muted = _state.Mute?.ButtonPressed ?? false,
            cue,
            overlap,
        };
        _state.Panel?.SetMeta(name: "audition", value: JsonSerializer.Serialize(value: receipt));
    }

    internal void RestoreSelection(long index)
    {
        _gateway.RequireThread();
        if (!_state.Closed)
        {
            _restore(obj: [.. _state.Definition.GetProperty(propertyName: "states")[(int)index]
                    .GetProperty(propertyName: "loops").EnumerateArray().Select(selector: value => value.GetString()
                            ?? "")]);
        }
    }

    internal bool Admit(string routeId, JsonElement route)
    {
        _gateway.RequireThread();
        int global = (int)(_state.Panel?.GetNode<SpinBox>(path: "gameplayConcurrentLimit").Value ?? 24);
        int effect = (int)(_state.Panel?.GetNode<SpinBox>(path: "repeatedEffectLimit").Value ?? 4);
        effect = Math.Min(val1: effect, val2: AudioJson.Number(value: route.GetProperty(propertyName: "repetition"),
                key: "maximumOverlap"));
        while (_state.Players.Count >= global || _state.Players.Values.Count(predicate: value => AudioJson.Same(
                left: value.Route, right: routeId)) >= effect)
        {
            bool repeated = _state.Players.Values.Count(predicate: value => AudioJson.Same(left: value.Route,
                    right: routeId)) >= effect;
            KeyValuePair<long, (AudioStreamPlayer Player, AudioStreamWav Stream, string Route,
                string Sample, int Priority, bool State)>[] candidates = [.. _state.Players.Where(predicate: pair =>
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

    internal void ReconcileLimits()
    {
        _gateway.RequireThread();
        if (_state.Closed || _state.Panel is null)
        {
            return;
        }

        int global = (int)_state.Panel.GetNode<SpinBox>(path: "gameplayConcurrentLimit").Value;
        int effect = (int)_state.Panel.GetNode<SpinBox>(path: "repeatedEffectLimit").Value;
        foreach (long id in _state.Players.OrderByDescending(keySelector: pair => pair.Value.Priority)
                .ThenByDescending(keySelector: pair => pair.Key).Skip(count: global)
                .Select(selector: pair => pair.Key).ToArray())
        {
            Remove(id: id);
        }

        foreach (string route in _state.Players.Values.Select(selector: value => value.Route).Distinct(
                comparer: StringComparer.Ordinal).ToArray())
        {
            foreach (long id in _state.Players
                    .Where(predicate: pair => AudioJson.Same(left: pair.Value.Route, right: route))
                    .OrderByDescending(keySelector: pair => pair.Key).Skip(count: effect)
                    .Select(selector: pair => pair.Key).ToArray())
            {
                Remove(id: id);
            }
        }

        _refresh();
    }

    internal void Start(string routeId, string sampleId, JsonElement route, bool loop, bool restoring)
    {
        _gateway.RequireThread();
        (JsonElement sample, JsonElement bank, _) = _state.Samples[sampleId];
        byte[] pcm = AudioSources.ExtractPcm(bytes: _state.Banks[AudioJson.Text(value: bank, key: "path")], bank: bank,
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
        player.SetMeta(name: "epoch", value: _state.Epoch);
        player.SetMeta(name: "state_loop", value: restoring);
        _root.AddChild(node: player);
        _state.Players.Add(key: _serial, value: (player, stream, routeId, sampleId,
                AudioJson.Number(value: route, key: "priority"), restoring));
        ApplyVolume(player: player, route: route);
        player.Play(fromPosition: 0);
    }

    internal uint DrawVariant(int choices)
    {
        uint maximum = uint.MaxValue - (uint.MaxValue % (uint)choices);
        do
        {
            _state.VariantState ^= _state.VariantState << 13;
            _state.VariantState ^= _state.VariantState >> 17;
            _state.VariantState ^= _state.VariantState << 5;
        }
        while (_state.VariantState > maximum);
        return (_state.VariantState - 1) % (uint)choices;
    }

    internal void ApplyVolume(AudioStreamPlayer player, JsonElement route)
    {
        _gateway.RequireThread();
        double volume = (_state.Mute?.ButtonPressed ?? false) ? 0
                : _state.Master / 100 * (AudioJson.Text(value: route, key: "bus")
                        is "Ambience" ? _state.Ambience : _state.Effects) / 100
                        * route.GetProperty(propertyName: "gainLinear").GetDouble();
        player.VolumeDb = volume <= 0 ? -80 : (float)(20 * Math.Log10(d: volume));
    }

    internal void Remove(long id)
    {
        _gateway.RequireThread();
        (AudioStreamPlayer player, AudioStreamWav stream, _, _, _, _) = _state.Players[id];
        _state.Players.Remove(key: id);
        player.Stop();
        player.Stream = null;
        _root.RemoveChild(node: player);
        player.Free();
        stream.Dispose();
    }

    internal void StopAudition()
    {
        _gateway.RequireThread();
        foreach (long id in _state.Players.Where(predicate: pair => !pair.Value.State)
                .Select(selector: pair => pair.Key).ToArray())
        {
            Remove(id: id);
        }

        if (!_state.Closed)
        {
            _refresh();
        }
    }

    internal void StopAll()
    {
        _gateway.RequireThread();
        foreach (long id in _state.Players.Keys.ToArray())
        {
            Remove(id: id);
        }

        if (!_state.Closed)
        {
            _refresh();
        }
    }

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly AudioState _state;
    private readonly Func<string, string, long, bool, bool, bool> _trigger;
    private readonly Action<string[]> _restore;
    private readonly Action _refresh;
    private long _serial;

    private object PlaybackBinding(string routeId, string sampleId, float volumeDb, bool playing, bool state,
            int[]? loopFrames)
    {
        JsonElement route = _state.Routes[routeId];
        (JsonElement sample, _, _) = _state.Samples[sampleId];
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
}

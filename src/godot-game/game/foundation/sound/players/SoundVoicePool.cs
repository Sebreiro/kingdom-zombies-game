using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Sound.Players;

/// <summary>
/// Plays the character sounds on 24 reused positional players of the Effects bus. The engine only pans: the volume at
/// a distance comes from <see cref="SoundSpace"/>, because the listener is the middle of the view and the engine's own
/// fall-off would depend on the zoom. A sound of a living character moves with it.
/// </summary>
internal sealed class SoundVoicePool : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Stop();
        _container?.QueueFree();
        _container = null;
        _pool.Clear();
    }

    internal SoundVoicePool(MainThreadGateway gateway, SoundBank bank)
    {
        _gateway = gateway;
        _bank = bank;
    }

    /// <summary>Gets how many sounds play now.</summary>
    internal int Playing => _voices.Count;

    /// <summary>Gets how many sounds started since the last reset.</summary>
    internal long Started { get; private set; }

    /// <summary>Gets the newest starts as <c>{cue}:{actor}</c>, oldest first.</summary>
    internal IReadOnlyList<string> Played => _played;

    /// <summary>
    /// Moves, fades and ends what plays, under a limit that leaves room for the camp's own cues: its warnings are
    /// never held back by the sounds of the characters.
    /// </summary>
    internal void Move(EquipmentProjectionFrame? frame, (double x, double y) listener, Vector2 view, double now,
            int limit)
    {
        _gateway.RequireThread();
        while (_voices.Excess(limit: limit) is { } slot)
        {
            End(slot: slot);
        }

        for (int slot = 0; slot < _pool.Count; slot++)
        {
            SoundVoice voice = _pool[slot];
            if (voice.Play is not { } play)
            {
                continue;
            }

            if (now >= voice.End || voice.FadeFrom + FadeMilliseconds <= now)
            {
                End(slot: slot);
                continue;
            }

            if (play.Follows)
            {
                voice.At = Find(frame: frame, id: play.Source)?.At ?? voice.At;
            }

            Place(voice: voice, play: play, listener: listener, view: view, now: now);
        }
    }

    /// <summary>Starts a sound when the limits and the more important sounds leave it a place.</summary>
    internal void Start(SoundPlay play, (double x, double y) listener, Vector2 view, double now, int limit,
            Node parent)
    {
        _gateway.RequireThread();
        double loudness = play.Level * SoundSpace.Loudness(distance: SoundSpace.Distance(from: play.At, to: listener),
                reach: play.Reach, own: play.Own);
        if (_voices.Admit(cue: play.Cue, rank: play.Rank, loudness: loudness, now: now, limit: limit) is not { } slot)
        {
            return;
        }

        SoundVoice voice = Voice(slot: slot, parent: parent);
        voice.Player.Stop();
        voice.Play = play;
        voice.At = play.At;
        voice.End = now + (play.Sample.Seconds - play.Skip) * 1_000 / play.Pitch + TailMilliseconds;
        voice.FadeFrom = null;
        voice.Player.Stream = _bank.Effect(sample: play.Sample);
        voice.Player.PitchScale = (float)play.Pitch;
        voice.Player.PanningStrength = play.Own ? 0 : Panning;
        Place(voice: voice, play: play, listener: listener, view: view, now: now);
        voice.Player.Play(fromPosition: (float)play.Skip);
        Started++;
        _played.Add(item: play.Cue + ":" + play.Source);
        if (_played.Count > Kept)
        {
            _played.RemoveAt(index: 0);
        }
    }

    /// <summary>Lets the sounds with a tag fade out quickly instead of cutting them.</summary>
    internal void Fade(string tag, double now)
    {
        _gateway.RequireThread();
        foreach (SoundVoice voice in _pool)
        {
            if (StringComparer.Ordinal.Equals(x: voice.Play?.Tag, y: tag))
            {
                voice.FadeFrom ??= now;
            }
        }
    }

    /// <summary>Ends every sound and forgets what was played.</summary>
    internal void Stop()
    {
        _gateway.RequireThread();
        for (int slot = 0; slot < _pool.Count; slot++)
        {
            if (_pool[slot].Play is not null)
            {
                End(slot: slot);
            }
        }

        _played.Clear();
        Started = 0;
    }

    private const int Kept = 32;
    private const double FadeMilliseconds = 30;
    private const double TailMilliseconds = 20;
    private const float Panning = 2.4f;

    private readonly MainThreadGateway _gateway;
    private readonly SoundBank _bank;
    private readonly SoundVoices _voices = new();
    private readonly List<SoundVoice> _pool = [];
    private readonly List<string> _played = [];
    private Node? _container;

    private static EquipmentProjectionSubject? Find(EquipmentProjectionFrame? frame, string id)
    {
        if (frame is not null)
        {
            foreach (EquipmentProjectionSubject actor in frame.Actors)
            {
                if (StringComparer.Ordinal.Equals(x: actor.Id, y: id))
                {
                    return actor;
                }
            }
        }

        return null;
    }

    private void Place(SoundVoice voice, SoundPlay play, (double x, double y) listener, Vector2 view, double now)
    {
        _gateway.RequireThread();
        double loudness = SoundSpace.Loudness(distance: SoundSpace.Distance(from: voice.At, to: listener),
                reach: play.Reach, own: play.Own);
        double fade = voice.FadeFrom is { } from ? 1 - (now - from) / FadeMilliseconds : 1;
        voice.Player.VolumeDb = (float)SoundGain.Decibels(amplitude: play.Level * loudness * fade);
        double side = play.Own ? 0 : Math.Clamp(value: (voice.At.x - listener.x) / SoundSpace.Screen, min: -1, max: 1);
        voice.Player.Position = new Vector2(x: view.X * (float)(0.5 + side), y: view.Y / 2);
    }

    /// <summary>Gets the voice of a place, making its node when the pool first grows to it.</summary>
    private SoundVoice Voice(int slot, Node parent)
    {
        _gateway.RequireThread();
        if (_container is null)
        {
            _container = new Node { Name = "CharacterSounds" };
            parent.AddChild(node: _container);
        }

        while (_pool.Count <= slot)
        {
            using StringName bus = SoundBuses.Name(bus: SoundBus.Effects);
            var player = new AudioStreamPlayer2D
            {
                Bus = bus,
                Attenuation = 0,
                MaxDistance = 1_000_000,
                AreaMask = 0,
            };
            _container.AddChild(node: player);
            _pool.Add(item: new SoundVoice(player: player));
        }

        return _pool[slot];
    }

    private void End(int slot)
    {
        _gateway.RequireThread();
        _pool[slot].Player.Stop();
        _pool[slot].Play = null;
        _voices.Release(slot: slot);
    }
}

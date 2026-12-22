using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Foundation.Sound.Library;
using KingdomZombies.Foundation.Sound.Music;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Sound.Players;

/// <summary>
/// Plays the loops of one fader on one bus. A loop that has faded out pauses where it is and goes on from there when
/// it is wanted again, so the day does not always begin with the same bar and a silent loop costs nothing.
/// </summary>
internal sealed class SoundLoopPlayer : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        foreach (AudioStreamPlayer player in _players.Values)
        {
            player.Stop();
            player.QueueFree();
        }

        _players.Clear();
    }

    internal SoundLoopPlayer(MainThreadGateway gateway, SoundBank bank, SoundBus bus,
            IReadOnlyDictionary<string, SoundLoop> loops)
    {
        _gateway = gateway;
        _bank = bank;
        _bus = bus;
        _loops = loops;
    }

    /// <summary>Follows the gains of the fader.</summary>
    internal void Follow(SoundFader fader, Node parent)
    {
        _gateway.RequireThread();
        foreach (string id in fader.Loops)
        {
            double gain = fader.Gain(loop: id);
            if (gain > 0)
            {
                Sound(id: id, gain: gain * _loops[id].Gain, parent: parent);
            }
            else if (_players.TryGetValue(key: id, value: out AudioStreamPlayer? silent) && !silent.StreamPaused)
            {
                silent.StreamPaused = true;
            }
        }
    }

    /// <summary>Gets the loops that sound now, as the engine reports them, with their linear gains.</summary>
    internal Dictionary<string, double> Read()
    {
        _gateway.RequireThread();
        var sounding = new Dictionary<string, double>(comparer: StringComparer.Ordinal);
        foreach ((string id, AudioStreamPlayer player) in _players)
        {
            if (player.Playing && !player.StreamPaused)
            {
                sounding[id] = Math.Round(value: Mathf.DbToLinear(db: player.VolumeDb), digits: 3);
            }
        }

        return sounding;
    }

    private readonly MainThreadGateway _gateway;
    private readonly SoundBank _bank;
    private readonly SoundBus _bus;
    private readonly IReadOnlyDictionary<string, SoundLoop> _loops;
    private readonly Dictionary<string, AudioStreamPlayer> _players = new(comparer: StringComparer.Ordinal);

    private void Sound(string id, double gain, Node parent)
    {
        _gateway.RequireThread();
        float volume = (float)SoundGain.Decibels(amplitude: gain);
        if (_players.TryGetValue(key: id, value: out AudioStreamPlayer? player))
        {
            player.VolumeDb = volume;
            player.StreamPaused = false;
            return;
        }

        using StringName bus = SoundBuses.Name(bus: _bus);
        player = new AudioStreamPlayer
        {
            Stream = _bank.Loop(id: id),
            Bus = bus,
            VolumeDb = volume,
        };
        parent.AddChild(node: player);
        player.Play();
        _players.Add(key: id, value: player);
    }
}

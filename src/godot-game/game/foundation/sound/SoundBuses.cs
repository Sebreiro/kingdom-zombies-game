using System.Collections.Generic;
using System.IO;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Sound;

/// <summary>
/// Creates the <c>Effects</c>, <c>Ambience</c> and <c>Music</c> buses under <c>Master</c> and sets their volumes.
/// A player names its bus with <see cref="Name"/> and keeps only its own gain in its volume.
/// </summary>
internal static class SoundBuses
{
    /// <summary>Creates the buses and the settings, which hold the shipped defaults until a restore.</summary>
    internal static SoundSettings Open(MainThreadGateway gateway)
    {
        Create(gateway: gateway);
        return new SoundSettings(defaults: LoadDefaults(gateway: gateway),
                apply: volumes => Apply(volumes: volumes, gateway: gateway));
    }

    /// <summary>Gets the engine name of a bus, for the <c>Bus</c> of an audio player.</summary>
    internal static StringName Name(SoundBus bus)
    {
        return new StringName(name: bus.ToString());
    }

    /// <summary>
    /// Adds every missing bus and keeps existing ones, so entering a scene again adds nothing. A limiter ends the
    /// Master bus: in a fight with a horde the sum of all sounds can pass full scale, and it then turns down for a
    /// moment instead of clipping.
    /// </summary>
    internal static void Create(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        Limit(gateway: gateway);
        foreach (SoundBus bus in _children)
        {
            using StringName name = Name(bus: bus);
            if (AudioServer.GetBusIndex(busName: name) >= 0)
            {
                continue;
            }

            int index = AudioServer.BusCount;
            AudioServer.AddBus();
            AudioServer.SetBusName(busIdx: index, name: bus.ToString());
            using StringName master = Name(bus: SoundBus.Master);
            AudioServer.SetBusSend(busIdx: index, send: master);
        }
    }

    internal static void Apply(SoundVolumes volumes, MainThreadGateway gateway)
    {
        gateway.RequireThread();
        foreach (SoundBus bus in _all)
        {
            int index = Index(bus: bus);
            int percent = volumes.Percent(bus: bus);
            AudioServer.SetBusVolumeDb(busIdx: index, volumeDb: (float)SoundGain.Decibels(
                    amplitude: SoundGain.Amplitude(percent: percent)));
            AudioServer.SetBusMute(busIdx: index, enable: percent == 0 || (bus is SoundBus.Master && volumes.Muted));
        }
    }

    /// <summary>Loads the shipped default volumes from the packaged preferences.</summary>
    internal static SoundVolumes LoadDefaults(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        byte[] bytes = Godot.FileAccess.GetFileAsBytes(path: "res://" + SoundVolumes.DefaultsPath);
        return bytes.Length > 0 ? SoundVolumes.ReadDefaults(preferences: bytes)
                : throw new InvalidDataException(message: "SOUND_DEFAULTS " + SoundVolumes.DefaultsPath);
    }

    /// <summary>Reads the decibels each bus really has, or null for a muted one, for the diagnostics.</summary>
    internal static Dictionary<string, double?> Read(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        var levels = new Dictionary<string, double?>(comparer: System.StringComparer.Ordinal);
        foreach (SoundBus bus in _all)
        {
            int index = Index(bus: bus);
            levels[bus.ToString()] = AudioServer.IsBusMute(busIdx: index) ? null
                    : System.Math.Round(value: AudioServer.GetBusVolumeDb(busIdx: index), digits: 2);
        }

        return levels;
    }

    private const float CeilingDecibels = -0.5f;

    private static readonly SoundBus[] _all =
            [SoundBus.Master, SoundBus.Effects, SoundBus.Ambience, SoundBus.Music];
    private static readonly SoundBus[] _children = [SoundBus.Effects, SoundBus.Ambience, SoundBus.Music];

    private static void Limit(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        int master = Index(bus: SoundBus.Master);
        if (AudioServer.GetBusEffectCount(busIdx: master) == 0)
        {
            using var limiter = new AudioEffectHardLimiter { CeilingDb = CeilingDecibels };
            AudioServer.AddBusEffect(busIdx: master, effect: limiter);
        }
    }

    private static int Index(SoundBus bus)
    {
        using StringName name = Name(bus: bus);
        int index = AudioServer.GetBusIndex(busName: name);
        return index >= 0 ? index : throw new InvalidDataException(message: "SOUND_BUS " + bus);
    }
}

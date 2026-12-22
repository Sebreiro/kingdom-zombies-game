using System;
using System.IO;
using System.Text.Json;

namespace KingdomZombies.Foundation.Sound;

/// <summary>
/// The volume percentages of this computer and its mute switch. Every percentage is a multiple of
/// <see cref="Step"/> from 0 to 100. Muting keeps the percentages.
/// </summary>
internal sealed record SoundVolumes
{
    internal const int Minimum = 0;
    internal const int Maximum = 100;
    internal const int Step = 5;

    /// <summary>The packaged preferences that hold the shipped defaults.</summary>
    internal const string DefaultsPath = "content/config/local-preferences.json";

    /// <summary>Creates the volumes; a percentage that is not a whole step from 0 to 100 throws.</summary>
    internal SoundVolumes(int master, int effects, int ambience, int music, bool muted = false)
    {
        Master = Valid(percent: master);
        Effects = Valid(percent: effects);
        Ambience = Valid(percent: ambience);
        Music = Valid(percent: music);
        Muted = muted;
    }

    internal int Master { get; private init; }
    internal int Effects { get; private init; }
    internal int Ambience { get; private init; }
    internal int Music { get; private init; }
    internal bool Muted { get; init; }

    internal int Percent(SoundBus bus)
    {
        return bus switch
        {
            SoundBus.Master => Master,
            SoundBus.Effects => Effects,
            SoundBus.Ambience => Ambience,
            SoundBus.Music => Music,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(bus)),
        };
    }

    /// <summary>Gets the volumes with one bus at the step nearest to a percentage.</summary>
    internal SoundVolumes With(SoundBus bus, int percent)
    {
        int value = Nearest(percent: percent);
        return bus switch
        {
            SoundBus.Master => this with { Master = value },
            SoundBus.Effects => this with { Effects = value },
            SoundBus.Ambience => this with { Ambience = value },
            SoundBus.Music => this with { Music = value },
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(bus)),
        };
    }

    /// <summary>Gets the step nearest to a percentage, inside 0 to 100.</summary>
    internal static int Nearest(int percent)
    {
        int clamped = Math.Clamp(value: percent, min: Minimum, max: Maximum);
        return (clamped + Step / 2) / Step * Step;
    }

    /// <summary>
    /// Reads the shipped defaults from the packaged preferences. A missing or invalid value is a broken game file and
    /// throws with the field, because section 12.3 forbids a silent replacement.
    /// </summary>
    internal static SoundVolumes ReadDefaults(ReadOnlySpan<byte> preferences)
    {
        try
        {
            using var document = JsonDocument.Parse(utf8Json: preferences.ToArray(),
                    options: new JsonDocumentOptions { MaxDepth = 32 });
            JsonElement audio = document.RootElement.GetProperty(propertyName: "audio");
            return new SoundVolumes(master: audio.GetProperty(propertyName: "masterPercent").GetInt32(),
                    effects: audio.GetProperty(propertyName: "effectsPercent").GetInt32(),
                    ambience: audio.GetProperty(propertyName: "ambiencePercent").GetInt32(),
                    music: audio.GetProperty(propertyName: "musicPercent").GetInt32());
        }
        catch (Exception error) when (error is JsonException or System.Collections.Generic.KeyNotFoundException
                or InvalidOperationException or FormatException or ArgumentOutOfRangeException)
        {
            throw new InvalidDataException(message: "SOUND_DEFAULTS " + DefaultsPath + " " + error.Message,
                    innerException: error);
        }
    }

    private static int Valid(int percent)
    {
        return percent is >= Minimum and <= Maximum && percent % Step == 0 ? percent
                : throw new ArgumentOutOfRangeException(paramName: nameof(percent), actualValue: percent,
                        message: "SOUND_PERCENT");
    }
}

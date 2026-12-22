using System;

namespace KingdomZombies.Foundation.Sound;

/// <summary>Turns a volume percentage into an amplitude and an amplitude into decibels.</summary>
internal static class SoundGain
{
    /// <summary>The decibels of a silent player or bus.</summary>
    internal const double Silent = -80;

    /// <summary>
    /// Gets the amplitude of a volume percentage. From 50 % up it is the percentage itself, so the shipped defaults
    /// keep their loudness. Below 50 % it falls with the square, because the ear still hears a tenth of the amplitude
    /// as a quarter of the loudness: the low half of a slider then fades out evenly and does not jump to silence.
    /// </summary>
    internal static double Amplitude(int percent)
    {
        double share = Math.Clamp(value: percent, min: SoundVolumes.Minimum, max: SoundVolumes.Maximum) / 100.0;
        return share >= 0.5 ? share : 2 * share * share;
    }

    /// <summary>Gets the decibels of an amplitude, never below <see cref="Silent"/>.</summary>
    internal static double Decibels(double amplitude)
    {
        return amplitude <= 0 ? Silent : Math.Max(val1: Silent, val2: 20 * Math.Log10(d: amplitude));
    }
}

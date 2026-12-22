using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Sound.Music;

/// <summary>
/// Cross-fades between endless loops of which one is wanted at a time. The gains follow a quarter of a sine, so while
/// one loop leaves and another comes the loudness stays the same (equal power).
/// </summary>
internal sealed class SoundFader
{
    internal SoundFader(ImmutableArray<string> loops)
    {
        Loops = loops;
        foreach (string loop in loops)
        {
            _places[loop] = 0;
        }
    }

    internal ImmutableArray<string> Loops { get; }

    /// <summary>Gets the wanted loop, or null for silence.</summary>
    internal string? Target { get; private set; }

    /// <summary>Moves every loop towards its end of the fade; a whole fade takes <paramref name="fade"/> seconds.
    /// </summary>
    internal void Advance(string? target, double fade, double delta)
    {
        Target = target;
        double step = Math.Max(val1: 0, val2: delta) / Math.Max(val1: 0.01, val2: fade);
        foreach (string loop in Loops)
        {
            _places[loop] = StringComparer.Ordinal.Equals(x: loop, y: target)
                    ? Math.Min(val1: 1, val2: _places[loop] + step) : Math.Max(val1: 0, val2: _places[loop] - step);
        }
    }

    /// <summary>Gets the linear gain of a loop from 0 to 1; at 0 it does not need to play.</summary>
    internal double Gain(string loop)
    {
        return Math.Sin(a: _places[loop] * Math.PI / 2);
    }

    private readonly Dictionary<string, double> _places = new(comparer: StringComparer.Ordinal);
}

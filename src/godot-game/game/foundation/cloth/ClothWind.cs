using System;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// The wind over the camp. It follows from the time of the world and the place alone, so every computer of a game has
/// the same wind without a message about it. It comes from the right, as the painted banners of the camp show. It
/// swells and drops in gusts, and beats across itself in waves that run with it.
/// </summary>
internal static class ClothWind
{
    /// <summary>Gets the wind at a place in units, y downward, in units per second.</summary>
    internal static Vector2 At(Vector2 place, double seconds, float flutter)
    {
        double strength = Strength(seconds: seconds + (place.X * 0.12));
        double wave = (WavesPerUnit * (place.Y - place.X)) - (seconds * BeatsPerSecond);
        double beat = strength * flutter;
        return new Vector2(x: (float)((beat * 0.45 * Math.Sin(a: wave)) - strength),
                y: (float)(beat * 0.6 * Math.Cos(d: wave)));
    }

    /// <summary>Gets the strength of the wind in units per second: never still, and in a gust three times as strong.
    /// </summary>
    internal static double Strength(double seconds)
    {
        double gusts = (0.9 * Math.Sin(a: seconds * 0.43)) + (0.6 * Math.Sin(a: (seconds * 1.21) + 1.7))
                + (0.25 * Math.Sin(a: (seconds * 3.1) + 0.4));
        return Math.Max(val1: 0.35, val2: 1.8 + gusts);
    }

    private const double WavesPerUnit = 6.2;
    private const double BeatsPerSecond = 14.5;
}

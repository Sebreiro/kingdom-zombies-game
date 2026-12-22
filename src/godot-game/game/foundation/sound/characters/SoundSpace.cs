using System;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// How loud a sound is at a distance. The listener is the middle of the view, so what stands in the middle of the
/// picture is loudest and a sound goes silent one and a half screens away (a screen is 32 u wide). The sounds of the
/// local survivor do not depend on the distance: the camera follows that survivor with a delay and stops at the map's
/// edge, and their own steps must not wander because of it.
/// </summary>
internal static class SoundSpace
{
    /// <summary>The distance in subunits where every sound is silent.</summary>
    internal const double Audible = 48_000;

    /// <summary>The width of the view in subunits, for the place between the left and the right speaker.</summary>
    internal const double Screen = 32_000;

    /// <summary>
    /// Gets the amplitude from 0 to 1 at a distance in subunits. <paramref name="reach"/> below 1 makes a quiet
    /// sound, such as cloth, fade out sooner.
    /// </summary>
    internal static double Loudness(double distance, double reach, bool own)
    {
        if (own)
        {
            return 1;
        }

        double far = distance / Math.Max(val1: 0.05, val2: reach);
        if (far >= Audible)
        {
            return 0;
        }

        double share = far / Audible;
        double edge = 1 - share * share;
        return OthersShare * Half / (Half + far) * edge * edge;
    }

    internal static double Distance((double x, double y) from, (double x, double y) to)
    {
        (double x, double y) = (from.x - to.x, from.y - to.y);
        return Math.Sqrt(d: x * x + y * y);
    }

    private const double OthersShare = 0.85;
    private const double Half = 8_000;
}

using System;

namespace KingdomZombies.Foundation.Fight;

/// <summary>How much of an effect is left at a distance.</summary>
internal static class FightRange
{
    /// <summary>Gets 1 up to the full distance, and from there a share that falls to 0 at the last one.</summary>
    internal static double Share(double distance, double full, double none)
    {
        return double.IsFinite(d: distance) ? Math.Clamp(value: (none - Math.Abs(value: distance)) / (none - full),
                min: 0, max: 1) : 0;
    }
}

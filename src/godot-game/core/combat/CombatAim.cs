using System;

namespace KingdomZombies.Core.Combat;

internal sealed record CombatAim
{
    internal CombatAim(double x, double y)
    {
        X = x;
        Y = y;
    }

    internal double X { get; }
    internal double Y { get; }
    internal bool Valid => double.IsFinite(d: X) && double.IsFinite(d: Y)
            && Math.Abs(value: X) <= 1_000_000_000 && Math.Abs(value: Y) <= 1_000_000_000;
}

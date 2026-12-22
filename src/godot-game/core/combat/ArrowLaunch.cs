using System;

namespace KingdomZombies.Core.Combat;

/// <summary>Finds the velocity an arrow leaves with, in subunits per millisecond.</summary>
internal static class ArrowLaunch
{
    /// <summary>Gets the velocity along the line from the origin to the aim, or null when both are equal.</summary>
    internal static (decimal x, decimal y)? Straight((decimal x, decimal y) origin, (decimal x, decimal y) aim,
            decimal speed)
    {
        decimal dx = aim.x - origin.x;
        decimal dy = aim.y - origin.y;
        decimal scale = Math.Max(val1: Math.Abs(value: dx), val2: Math.Abs(value: dy));
        if (scale == 0)
        {
            return null;
        }

        dx /= scale;
        dy /= scale;
        decimal distance = Trajectory.SquareRoot(value: dx * dx + dy * dy);
        return (dx * speed / distance, dy * speed / distance);
    }

    /// <summary>
    /// Gets the velocity of the low arc that passes the target, or null when origin and target are equal. A target
    /// that this speed cannot reach gets the 45 degree shot, and a target straight above or below a straight shot.
    /// </summary>
    internal static (decimal x, decimal y)? Arc((decimal x, decimal y) origin, (decimal x, decimal y) target,
            decimal speed, decimal gravity)
    {
        decimal dx = Math.Abs(value: target.x - origin.x);
        decimal dy = target.y - origin.y;
        if (dx == 0 || gravity == 0)
        {
            return Straight(origin: origin, aim: target, speed: speed);
        }

        decimal square = speed * speed;
        decimal reach = square * square - gravity * (gravity * dx * dx + 2 * dy * square);
        decimal slope = reach < 0 ? 1 : (square - Trajectory.SquareRoot(value: reach)) / (gravity * dx);
        decimal across = speed / Trajectory.SquareRoot(value: 1 + slope * slope);
        return (target.x > origin.x ? across : -across, slope * across);
    }
}

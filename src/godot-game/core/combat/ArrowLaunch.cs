using System;

namespace KingdomZombies.Core.Combat;

/// <summary>Finds the velocity an arrow leaves with, in subunits per millisecond.</summary>
internal static class ArrowLaunch
{
    /// <summary>
    /// Gets the velocity along the line from the origin to the aim, or null when both are equal. A direction that is
    /// almost level or almost upright is exactly that, so no projectile gets a speed that is too small to calculate
    /// with.
    /// </summary>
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

        dx = Share(part: dx, scale: scale);
        dy = Share(part: dy, scale: scale);
        decimal distance = Trajectory.SquareRoot(value: dx * dx + dy * dy);
        return (dx * speed / distance, dy * speed / distance);
    }

    /// <summary>
    /// Gets the velocity of the low arc that passes the target, or null when origin and target are equal. A target
    /// that this speed cannot reach gets the 45 degree shot, and a target straight above or below a straight shot.
    /// A target counts as straight above or below when it is less than a thousandth of a subunit to the side, because
    /// the slope of its arc can be too large to calculate with.
    /// </summary>
    internal static (decimal x, decimal y)? Arc((decimal x, decimal y) origin, (decimal x, decimal y) target,
            decimal speed, decimal gravity)
    {
        decimal dx = Math.Abs(value: target.x - origin.x);
        decimal dy = target.y - origin.y;
        if (dx < Upright || gravity == 0)
        {
            return Straight(origin: origin, aim: target, speed: speed);
        }

        decimal square = speed * speed;
        decimal reach = square * square - gravity * (gravity * dx * dx + 2 * dy * square);
        decimal slope = reach < 0 ? 1 : (square - Trajectory.SquareRoot(value: reach)) / (gravity * dx);
        decimal across = speed / Trajectory.SquareRoot(value: 1 + slope * slope);
        return (target.x > origin.x ? across : -across, slope * across);
    }

    /// <summary>Is true when an arrow at full speed flies over a level distance in its lifetime.</summary>
    internal static bool Carries(ProjectileDefinition arrow, decimal distance)
    {
        return arrow.Gravity * distance <= arrow.Speed * arrow.Speed
                && Arc(origin: (0, 0), target: (distance, 0), speed: arrow.Speed, gravity: arrow.Gravity) is { } flight
                && distance <= flight.x * arrow.Lifetime;
    }

    /// <summary>The smallest distance to the side, in subunits, for which an arc is calculated.</summary>
    private const decimal Upright = 0.001m;

    /// <summary>The smallest share of the longer side that still turns a straight shot.</summary>
    private const decimal Smallest = 0.000000001m;

    private static decimal Share(decimal part, decimal scale)
    {
        decimal share = part / scale;
        return Math.Abs(value: share) < Smallest ? 0 : share;
    }
}

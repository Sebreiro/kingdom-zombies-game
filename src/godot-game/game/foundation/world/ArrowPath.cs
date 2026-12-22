using System;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The flight of an arrow in subunits and milliseconds, the way the host computes it, for drawings without a host's
/// arrow: the path preview of a drawn bow and the aim of a camp archer. The constants repeat the authored combat
/// rules, and a test keeps them equal.
/// </summary>
internal static class ArrowPath
{
    /// <summary>The launch speed at full draw.</summary>
    internal const double Speed = 25;

    /// <summary>The downward acceleration.</summary>
    internal const double Gravity = 0.0112;

    internal const long LifetimeMilliseconds = 4000;

    /// <summary>The share of the full speed that a shot without a draw has.</summary>
    internal const double MinimumShare = 0.3;

    /// <summary>Gets the point where the arrow of a character that stands on this point starts.</summary>
    internal static (double x, double y) Release((double x, double y) feet)
    {
        return (feet.x, feet.y + RigNames.ReleaseHeightSubunits);
    }

    /// <summary>
    /// Gets the launch velocity of a player's shot: straight at the aim, with a speed that grows evenly with the drawn
    /// fraction (0 to 1). Null when the aim is the release point.
    /// </summary>
    internal static (double x, double y)? Launch((double x, double y) release, (double x, double y) aim,
            double fraction)
    {
        (double x, double y) = (aim.x - release.x, aim.y - release.y);
        double distance = Math.Sqrt(d: x * x + y * y);
        double speed = Speed * (MinimumShare + (1 - MinimumShare) * Math.Clamp(value: fraction, min: 0, max: 1));
        return distance > 0 ? (x * speed / distance, y * speed / distance) : null;
    }

    internal static (double x, double y) At((double x, double y) release, (double x, double y) velocity, double age)
    {
        return (release.x + velocity.x * age, release.y + velocity.y * age - Gravity * age * age / 2);
    }

    /// <summary>
    /// Samples the path of a player's shot in equal time steps, from the release point to the ground or to the end of
    /// the arrow's life; the last point is exactly there. Targets in the way do not shorten it. Empty when the aim is
    /// the release point.
    /// </summary>
    internal static ImmutableArray<(double x, double y)> Sample((double x, double y) release,
            (double x, double y) aim, double fraction, double ground, double step)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value: step);
        if (Launch(release: release, aim: aim, fraction: fraction) is not { } velocity)
        {
            return [];
        }

        double drop = Math.Max(val1: 0, val2: release.y - ground);
        double end = Math.Min(val1: LifetimeMilliseconds,
                val2: (velocity.y + Math.Sqrt(d: velocity.y * velocity.y + 2 * Gravity * drop)) / Gravity);
        ImmutableArray<(double x, double y)>.Builder points = ImmutableArray.CreateBuilder<(double x, double y)>();
        for (double age = 0; age < end; age += step)
        {
            points.Add(item: At(release: release, velocity: velocity, age: age));
        }

        points.Add(item: At(release: release, velocity: velocity, age: end));
        return points.ToImmutable();
    }

    /// <summary>
    /// Gets the point an archer that is not a player looks at to hit a target: on the launch direction of the low arc
    /// at full speed, as far away as the target. A target out of reach gives 45 degrees.
    /// </summary>
    internal static (double x, double y) Sight((double x, double y) release, (double x, double y) target)
    {
        double across = Math.Abs(value: target.x - release.x);
        double rise = target.y - release.y;
        if (across == 0)
        {
            return target;
        }

        const double Square = Speed * Speed;
        double reach = Square * Square - Gravity * (Gravity * across * across + 2 * rise * Square);
        double slope = reach < 0 ? 1 : (Square - Math.Sqrt(d: reach)) / (Gravity * across);
        double run = Math.Sqrt(d: (across * across + rise * rise) / (1 + slope * slope));
        return (release.x + (target.x < release.x ? -run : run), release.y + run * slope);
    }
}

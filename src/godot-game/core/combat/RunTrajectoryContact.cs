using System;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>Finds where an arrow first meets a walking or jumping body.</summary>
internal static class RunTrajectoryContact
{
    /// <summary>
    /// The height of the arrow hit box of a survivor or zombie above its feet contact: 2 u, the height of a drawn
    /// body. A level shot from the release height of 1.6 u therefore meets a standing target near the shooter.
    /// </summary>
    internal const long HeightSubunits = 2000;

    /// <summary>The half width of the arrow hit box of a survivor or zombie: 0.25 u each side of its contact.</summary>
    internal const long HalfWidthSubunits = 250;

    /// <summary>The middle of the arrow hit box above the feet contact: 1 u. A defending survivor aims here.</summary>
    internal const long CentreSubunits = HeightSubunits / 2;

    internal static decimal? First(ProjectileArrow arrow,
            RunWorld world, LocomotionMotion[] slices, LocomotionSettings tuning, long from, long to)
    {
        foreach (LocomotionMotion slice in slices)
        {
            decimal start = Math.Max(val1: slice.From, val2: Math.Max(val1: from, val2: arrow.LaunchedAt));
            decimal end = Math.Min(val1: slice.To, val2: Math.Min(val1: to, val2: arrow.ExpiresAt));
            Trajectory seen = arrow.Path.SeenFrom(body: Feet(world: world, slice: slice, tuning: tuning));
            if (seen.Enters(bounds: (-HalfWidthSubunits, 0, HalfWidthSubunits, HeightSubunits), from: start,
                    to: end) is { } contact)
            {
                return contact;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the motion of the feet contact during one slice. A jump of height H and duration D is the parabola
    /// 4·H·p·(1 − p) with p the share of the duration that passed since its start.
    /// </summary>
    private static Trajectory Feet(RunWorld world, LocomotionMotion slice, LocomotionSettings tuning)
    {
        decimal ground = world.Origin.Y + world.GroundContactSubunits;
        if (slice.Jump is not { } started)
        {
            return new Trajectory(start: slice.From, position: (world.Origin.X + slice.X, ground),
                    velocity: (slice.Velocity, 0), acceleration: 0);
        }

        decimal rise = 4 * tuning.JumpHeight * RunWorld.SubunitsPerUnit / tuning.JumpDuration;
        return new Trajectory(start: started,
                position: (world.Origin.X + slice.X - (slice.From - started) * slice.Velocity, ground),
                velocity: (slice.Velocity, rise), acceleration: -2 * rise / tuning.JumpDuration);
    }
}

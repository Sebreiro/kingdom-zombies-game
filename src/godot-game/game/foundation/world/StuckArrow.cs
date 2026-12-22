using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>One arrow that stays where its flight ended: it quivers for a moment, stands still and fades out.</summary>
internal sealed record StuckArrow
{
    /// <summary>The time an arrow stays, in milliseconds.</summary>
    internal const long VisibleMilliseconds = 12000;

    /// <summary>The last part of that time, in which it fades.</summary>
    internal const long FadeMilliseconds = 1500;

    /// <summary>The time an arrow quivers after its impact.</summary>
    internal const long QuiverMilliseconds = 250;

    /// <summary>The widest swing of the quiver, in degrees.</summary>
    internal const double QuiverDegrees = 9;

    internal StuckArrow(EquipmentProjectionImpact impact, long endsAt, long? strikesAt)
    {
        Impact = impact;
        EndsAt = endsAt;
        StrikesAt = strikesAt;
    }

    internal EquipmentProjectionImpact Impact { get; }

    /// <summary>Gets the real time when the arrow is gone.</summary>
    internal long EndsAt { get; }

    /// <summary>Gets the real time of an impact that was seen to happen; it quivers.</summary>
    internal long? StrikesAt { get; }

    /// <summary>Gets the rotation in radians, clockwise on the screen, with the quiver.</summary>
    internal double Rotation(long now)
    {
        double still = Math.Atan2(y: -Impact.Velocity.y, x: Impact.Velocity.x);
        double share = (now - StrikesAt) / (double)QuiverMilliseconds ?? 1;
        if (share is < 0 or >= 1)
        {
            return still;
        }

        double swing = QuiverDegrees * (1 - share) * (1 - share) * Math.Sin(a: share * Swings * 2 * Math.PI);
        return still + swing * Math.PI / 180;
    }

    /// <summary>Gets how opaque the arrow is, from 1 to 0.</summary>
    internal double Opacity(long now)
    {
        return Math.Clamp(value: (EndsAt - now) / (double)FadeMilliseconds, min: 0, max: 1);
    }

    private const double Swings = 3.5;
}

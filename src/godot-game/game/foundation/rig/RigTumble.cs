using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// A rigged actor that was thrown down: it falls on its back when the blow came from the front and on its face when
/// it came from behind, lies in the last picture of the fall, and gets up so that it stands at the moment in which
/// the host lets it act again. The actor and the moment of the throw choose the fall and the rise, so every machine
/// shows the same ones. The body keeps its side until it stands.
/// </summary>
internal sealed class RigTumble
{
    internal RigTumble(double offset)
    {
        _offset = offset;
    }

    /// <summary>Gets the side to which the body looks while it is down; none while it stands.</summary>
    internal int? Facing { get; private set; }

    /// <summary>Gets how much the ground has the body, 0 to 1. The layers that bend a standing body make way for it.
    /// </summary>
    internal double Down { get; private set; }

    /// <summary>
    /// Gets how fast the body turns over, in radians in a second: backward below zero, forward above it, and 0 while it
    /// lies or gets up. None while it stands.
    /// </summary>
    internal double? Roll { get; private set; }

    /// <summary>Gets the fall, the lying body or the rise at a moment, or null.</summary>
    internal RigAct? Advance(EquipmentProjectionSubject subject, long elapsed)
    {
        if (subject.Fall is not { } fall || elapsed < fall.At || elapsed >= fall.Until)
        {
            (_at, Facing, Down, Roll) = (null, null, 0, null);
            return null;
        }

        if (_at != fall.At || Facing is not { } facing)
        {
            facing = subject.Facing;
            (_at, Facing) = (fall.At, facing);
        }

        bool front = fall.Side == facing;
        (string down, string up) = Clips(at: fall.At, front: front, offset: _offset);
        double rise = Math.Min(val1: RigNames.RiseSeconds * 1000, val2: (fall.Until - fall.At) * RiseShare);
        double left = fall.Until - elapsed;
        double age = elapsed - fall.At;
        Down = Math.Clamp(value: Math.Min(val1: age / GripMilliseconds, val2: left / ReleaseMilliseconds), min: 0,
                max: 1);
        Roll = age < TurningMilliseconds ? front ? -TurnRate : TurnRate : 0;
        if (left <= rise)
        {
            return new RigAct(clip: up, seek: RigNames.RiseSeconds * (1 - (left / rise)))
            {
                Whole = true,
                Into = 0.05,
                Out = 0.18,
            };
        }

        double falls = Math.Min(val1: RigNames.FallSeconds * 1000, val2: fall.Until - fall.At - rise);
        double seek = RigNames.FallSeconds * Math.Min(val1: 1, val2: age / falls);
        return new RigAct(clip: down, seek: seek - (seek < RigNames.FallSeconds ? 0
                : Jolt * RigReaction.Pulse(age: Struck(hit: subject.Hit, fall: fall, elapsed: elapsed))))
        {
            Whole = true,
            Into = 0.06,
            Out = 0.18,
        };
    }

    /// <summary>Gets the clip in which an actor falls, or null for one that stands.</summary>
    internal static string? Falls(EquipmentProjectionSubject subject, double offset)
    {
        return subject.Fall is { } fall ? Clips(at: fall.At, front: fall.Side == subject.Facing, offset: offset).down
                : null;
    }

    /// <summary>Gets the clip in which a body falls and the one in which it gets up.</summary>
    internal static (string down, string up) Clips(double at, bool front, double offset)
    {
        double fall = RigChance.Of(moment: (long)at, offset: offset, kind: 8);
        double rise = RigChance.Of(moment: (long)at, offset: offset, kind: 9);
        return front ? ("fall_back_" + "abc"[(int)(fall * 3)], "rise_back_" + "ab"[(int)(rise * 2)])
                : ("fall_front_" + "ab"[(int)(fall * 2)], "rise_front_" + "ab"[(int)(rise * 2)]);
    }

    /// <summary>The largest part of a short time on the ground that the rise may take.</summary>
    private const double RiseShare = 0.45;
    private const double GripMilliseconds = 60;

    /// <summary>How long a falling body turns over, and how fast.</summary>
    private const double TurningMilliseconds = 380;
    private const double TurnRate = 5;
    private const double ReleaseMilliseconds = 150;

    /// <summary>
    /// How far a blow on the lying body turns the fall back, in seconds: to the moment in which it still settles.
    /// </summary>
    private const double Jolt = 0.2;

    private readonly double _offset;
    private double? _at;

    /// <summary>Gets the age of a blow that came after the fall; below zero without one.</summary>
    private static double Struck(EquipmentProjectionHit? hit, EquipmentProjectionFall fall, long elapsed)
    {
        return hit is { } blow && blow.At > fall.At ? elapsed - blow.At : -1;
    }
}

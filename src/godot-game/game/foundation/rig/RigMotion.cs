using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The motion of one rigged actor as a function of the game clock. Each projected frame it turns the actor's
/// published state (movement, strike, aim, flinch, work, death) into the animation tree parameters of a rig frame.
/// Nothing here reads the engine or the wall clock, so the same snapshots always give the same poses.
/// </summary>
internal sealed class RigMotion
{
    internal RigMotion(double walkStride, double jogStride, double runStride, double offset,
            double collapseMilliseconds)
    {
        _gait = new RigGait(walkStride: walkStride, jogStride: jogStride, runStride: runStride, offset: offset);
        _collapse = Math.Max(val1: 1, val2: collapseMilliseconds);
    }

    internal RigFrame Advance(EquipmentProjectionSubject subject, long elapsed, (double x, double y)? cursor,
            string? work)
    {
        bool first = _lastElapsed < 0;
        double delta = first ? 0 : Math.Clamp(value: (elapsed - _lastElapsed) / 1000.0, min: 0, max: 0.25);
        _lastElapsed = elapsed;
        if (subject.DiedAt is { } died)
        {
            return new RigFrame
            {
                Facing = subject.Facing,
                Full = RigNames.Death,
                FullSeek = Math.Clamp(value: (elapsed - died) / _collapse, min: 0, max: 1),
                FullMix = 1,
                Delta = delta,
            };
        }

        (bool aiming, int facing, double aimSeek, double draw, bool arrow, string stage) = _bow.Advance(
                subject: subject, elapsed: elapsed, cursor: cursor);
        (string loco, double idle, double blend, double phase, double jump) = _gait.Advance(
                movement: subject.Movement, x: subject.At.x / 1000.0, elapsed: elapsed, delta: delta);
        bool still = loco is RigNames.Idle;
        (string? act, double actSeek, string? tool) = Upper(subject: subject, elapsed: elapsed, aiming: aiming,
                aimSeek: aimSeek, work: work, still: still);
        bool gathering = work is "Gather" && still && act is null;
        _act = act ?? _act;
        _actSeek = act is null ? _actSeek : actSeek;
        _upper = Toward(current: _upper, target: act is null ? 0 : 1, rate: UpperRate, delta: delta, snap: first);
        _full = Toward(current: _full, target: gathering ? 1 : 0, rate: FullRate, delta: delta, snap: first);
        bool bowRight = subject.Right.Item is "IT-07";
        return new RigFrame
        {
            Facing = facing,
            Loco = loco,
            IdleSeek = idle,
            GaitBlend = blend,
            GaitSeek = phase,
            JumpSeek = jump,
            Act = _act,
            ActSeek = _actSeek,
            UpperMix = _upper,
            BowDraw = draw,
            Full = _full > 0 ? RigNames.Gather : null,
            FullSeek = Loop(elapsed: elapsed, seconds: 1),
            FullMix = _full,
            Flinch = Flinch(subject: subject, elapsed: elapsed),
            BowStage = stage,
            Tool = tool,
            LeftArrow = arrow && !bowRight,
            RightArrow = arrow && bowRight,
            Delta = delta,
        };
    }

    private const double UpperRate = 12;
    private const double FullRate = 7;
    private const double FlinchMilliseconds = 250;

    private readonly RigGait _gait;
    private readonly RigBow _bow = new();
    private readonly double _collapse;
    private long _lastElapsed = -1;
    private string? _act;
    private double _actSeek;
    private double _upper;
    private double _full;

    private static (string? Act, double Seek, string? Tool) Upper(EquipmentProjectionSubject subject, long elapsed,
            bool aiming, double aimSeek, string? work, bool still)
    {
        if (subject.StrikeAt is { } strike && !subject.Aim.HasValue)
        {
            double span = Math.Max(val1: 1, val2: (subject.StrikeUntil ?? strike) - strike);
            return (RigStrike.Clip(left: subject.Left, right: subject.Right),
                    Math.Clamp(value: (elapsed - strike) / span, min: 0, max: 1), null);
        }

        if (aiming)
        {
            return (subject.Right.Item is "IT-07" ? RigNames.BowFront : RigNames.BowBack, aimSeek, null);
        }

        return work switch
        {
            "Carry" => (RigNames.Carry, Loop(elapsed: elapsed, seconds: RigNames.CarrySeconds), null),
            "Build" or "Repair" when still => (RigNames.Hammer, Loop(elapsed: elapsed, seconds: 1),
                    RigNames.Hammer),
            "Chop" when still => (RigNames.Chop, Loop(elapsed: elapsed, seconds: 1), RigNames.Axe),
            _ => (null, 0, null),
        };
    }

    private static double Flinch(EquipmentProjectionSubject subject, long elapsed)
    {
        if (subject.FlinchAt is not { } at || elapsed < at || elapsed - at >= FlinchMilliseconds)
        {
            return 0;
        }

        double age = (elapsed - at) / FlinchMilliseconds;
        return age < 0.25 ? age / 0.25 : 1 - ((age - 0.25) / 0.75);
    }

    private static double Loop(long elapsed, double seconds)
    {
        return elapsed / 1000.0 % seconds;
    }

    private static double Toward(double current, double target, double rate, double delta, bool snap)
    {
        if (snap)
        {
            return target;
        }

        double step = rate * delta;
        return target > current ? Math.Min(val1: target, val2: current + step)
                : Math.Max(val1: target, val2: current - step);
    }
}

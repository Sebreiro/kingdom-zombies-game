using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The motion of one rigged actor as a function of the game clock. Each projected frame it turns the actor's
/// published state (movement, strike, draw, bag, flinch, stamina, work, death) into the animation tree parameters of a
/// rig frame and the audible moments since the last one. Nothing here reads the engine or the wall clock, so the same
/// snapshots always give the same poses.
/// </summary>
internal sealed class RigMotion
{
    /// <summary>How long a hit shows.</summary>
    internal const double FlinchMilliseconds = 300;

    internal RigMotion(RigFacts facts)
    {
        _facts = facts;
        _legs = new RigLegs(facts: facts);
        _hands = new RigHands(facts: facts);
        _calm = new RigCalm(offset: facts.Offset);
    }

    /// <summary>
    /// Moves on to a moment. The cursor is the live pointer of the local actor, the work its camp task, and the target
    /// what an actor without a public draw is about to shoot at.
    /// </summary>
    internal RigFrame Advance(EquipmentProjectionSubject subject, long elapsed, (double x, double y)? cursor,
            string? work, (double x, double y)? target = null)
    {
        (double delta, bool steady) = Since(last: _last is null ? null : _elapsed, elapsed: elapsed);
        _elapsed = elapsed;
        _beats.Clear();
        _last = subject.DiedAt is { } died ? Fall(subject: subject, died: died, elapsed: elapsed, delta: delta)
                : Live(subject: subject, elapsed: elapsed, delta: delta, steady: steady,
                        aim: _bow.Advance(subject: subject, elapsed: elapsed, delta: delta, cursor: cursor,
                                target: target), work: work);
        return _last;
    }

    /// <summary>
    /// Gets the seconds to move on by since the last moment, at most the longest step, and whether the two moments
    /// follow each other closely. The first moment of an actor has no last one.
    /// </summary>
    internal static (double delta, bool steady) Since(long? last, long elapsed)
    {
        double gap = (elapsed - (last ?? elapsed)) / 1000.0;
        return (Math.Clamp(value: gap, min: 0, max: LongestStep), last.HasValue && gap is >= 0 and <= LongestStep);
    }

    private const double LongestStep = 0.25;
    private const double FlinchDelay = 20;
    private const double FlinchPeak = 70;
    private const double GuardMilliseconds = 4000;
    private const double SpentGuardMilliseconds = 1200;
    private const double FallBlend = 0.09;
    private const double StanceRate = 1.8;
    private const double GuardRate = 7;

    /// <summary>The pose of standing leaves the picture this fast at a start.</summary>
    private const double StartRate = 10;

    private readonly RigFacts _facts;
    private readonly RigLegs _legs;
    private readonly RigHands _hands;
    private readonly RigCalm _calm;
    private readonly RigBow _bow = new();
    private readonly RigFatigue _fatigue = new();
    private readonly RigMix _mix = new();
    private readonly List<RigBeat> _beats = [];
    private RigFrame? _last;
    private long _elapsed;
    private double _stance;

    /// <summary>
    /// How much of the tired walk shows, 0 to 1: an actor that stands has a tired pose of its own. The two make way for
    /// each other at the same pace, so the body stays bent.
    /// </summary>
    private double _slump;
    private double? _foughtAt;
    private double _fallen;

    private RigFrame Live(EquipmentProjectionSubject subject, long elapsed, double delta, bool steady, RigAim aim,
            string? work)
    {
        bool stands = subject.Movement is "idle";
        _legs.Advance(subject: subject, facing: aim.Busy ? aim.Facing : subject.Facing, elapsed: elapsed, delta: delta,
                steady: steady, hurry: subject.StrikeAt.HasValue || aim.Busy, beats: _beats);
        _fatigue.Advance(stamina: subject.Stamina, hostile: subject.Hostile, delta: _last is null ? 60 : delta);
        RigAct? act = _hands.Choose(subject: subject, elapsed: elapsed, aim: aim, work: work);
        _mix.Advance(act: act, stands: stands, delta: delta, snap: _last is null);
        Dig(act: act, steady: steady);
        double flinch = Flinch(subject: subject, elapsed: elapsed);
        bool guard = Guards(subject: subject, elapsed: elapsed, bow: aim.Raised);
        Stand(stands: stands, guard: guard, delta: delta);
        _slump = Toward(current: _slump, goal: stands ? 0 : 1, step: delta * (stands ? StanceRate : StartRate));
        (string? fidget, double seek) = _calm.Fidget(elapsed: elapsed, calm: _legs.Loco is RigNames.Idle
                && act is null && _mix.Upper <= 0 && !guard && !_fatigue.Spent && flinch <= 0);
        bool bowRight = subject.Right.Item is "IT-07";
        return new RigFrame
        {
            Facing = _legs.Side.Drawn,
            Width = _legs.Side.Width,
            Head = _legs.Side.Head,
            Loco = fidget is null ? _legs.Loco : RigNames.Fidget,
            LocoSeek = fidget is null ? _legs.Seek(elapsed: elapsed) : seek,
            Fidget = fidget,
            IdleBlend = _stance,
            GaitBlend = _legs.Gait.Blend,
            Act = _mix.Clip,
            ActSeek = _mix.Seek,
            UpperMix = _mix.Upper,
            FullMix = _mix.Full,
            BowDraw = aim.Draw,
            Lean = _legs.Lean,
            Tired = _fatigue.Tired * _slump,
            Flinch = flinch,
            BowStage = aim.Stage,
            Expression = Face(subject: subject, elapsed: elapsed, flinch: flinch, stands: stands),
            Tool = act?.Tool,
            Food = act?.Food,
            LeftArrow = aim.Arrow && !bowRight,
            RightArrow = aim.Arrow && bowRight,
            HideLeft = act?.HideLeft ?? false,
            HideRight = act?.HideRight ?? false,
            PackFront = act?.PackFront ?? false,
            Delta = delta,
            Beats = [.. _beats],
        };
    }

    /// <summary>
    /// Adds a beat a moment before the hand of a forager goes into the ground, while the whole body shows the clip.
    /// The sound of the beat needs that moment to its hit. After the end of the clip the position counts on from its
    /// length.
    /// </summary>
    private void Dig(RigAct? act, bool steady)
    {
        if (!steady || act?.Clip is not RigNames.Forage || _mix.Full < 1 || _last?.Act is not RigNames.Forage)
        {
            return;
        }

        double before = _last.ActSeek;
        double now = act.Seek < before ? act.Seek + RigNames.ForageSeconds : act.Seek;
        foreach (double dig in _facts.Digs)
        {
            double at = dig - RigNames.DigLeadSeconds;
            if ((before < at && at <= now) || at + RigNames.ForageSeconds <= now)
            {
                _beats.Add(item: new RigBeat(kind: RigBeatKind.Dig, strength: 1));
            }
        }
    }

    /// <summary>
    /// The end: the body goes down from whatever it did, over the collapse time, and what it held falls beside it. A
    /// body that was dead before it was first seen lies there at once.
    /// </summary>
    private RigFrame Fall(EquipmentProjectionSubject subject, double died, long elapsed, double delta)
    {
        double seek = Math.Clamp(value: (elapsed - died) / Math.Max(val1: 1, val2: _facts.CollapseMilliseconds),
                min: 0, max: 1);
        _fallen = _last is null || seek >= 1 ? 1 : Math.Min(val1: 1, val2: Math.Max(val1: _fallen, val2: _last.FullMix)
                + (delta / FallBlend));
        RigFrame last = _last ?? new RigFrame { UpperMix = 1 };
        return last with
        {
            Facing = subject.Facing,
            Width = 1,
            Head = 1,
            Act = RigNames.Death,
            ActSeek = seek,
            FullMix = _fallen,
            BowDraw = 0,
            Lean = last.Lean * (1 - _fallen),
            Tired = last.Tired * (1 - _fallen),
            Flinch = 0,
            BowStage = RigNames.BowInactive,
            Expression = seek < 0.7 ? RigNames.Pain : RigNames.Blink,
            Tool = null,
            Food = null,
            LeftArrow = false,
            RightArrow = false,
            HideLeft = false,
            HideRight = false,
            PackFront = false,
            Drop = Math.Clamp(value: (seek - 0.5) / 0.3, min: 0, max: 1),
            Rests = seek >= 1,
            Delta = delta,
            Beats = [],
        };
    }

    /// <summary>
    /// Gets whether the actor still holds its guard after a blow it gave or took. An archer keeps its bow instead, and
    /// an actor out of breath drops the guard sooner.
    /// </summary>
    private bool Guards(EquipmentProjectionSubject subject, long elapsed, bool bow)
    {
        if (subject.StrikeAt.HasValue && !bow && (subject.Hostile || !subject.Aim.HasValue))
        {
            _foughtAt = elapsed;
        }
        else if (subject.FlinchAt is { } hit && elapsed >= hit && !(_foughtAt >= hit))
        {
            _foughtAt = hit;
        }

        return _foughtAt is { } fought && elapsed >= fought && elapsed - fought
                < (_fatigue.Spent ? SpentGuardMilliseconds : GuardMilliseconds)
                && !FoundationEquipmentProjection.HasBow(subject: subject);
    }

    /// <summary>Eases the standing pose between out of breath, at rest and on guard.</summary>
    private void Stand(bool stands, bool guard, double delta)
    {
        double goal = guard ? 1 : _fatigue.Spent && stands ? -1 : 0;
        _stance = Toward(current: _stance, goal: goal, step: delta * (guard ? GuardRate : StanceRate));
    }

    /// <summary>Moves a share of the posture toward its goal; an actor that is first seen is there at once.</summary>
    private double Toward(double current, double goal, double step)
    {
        return _last is null ? goal : current + Math.Clamp(value: goal - current, min: -step, max: step);
    }

    private string? Face(EquipmentProjectionSubject subject, long elapsed, double flinch, bool stands)
    {
        if (flinch > 0)
        {
            return RigNames.Pain;
        }

        if (_fatigue.Spent && (stands || _fatigue.Tired > 0.8))
        {
            return RigNames.Strain;
        }

        return !subject.Hostile && _calm.Blinks(elapsed: elapsed) ? RigNames.Blink : null;
    }

    /// <summary>
    /// A hit counts at the start of the attacker's interval, and the drawn blow lands a few frames later; the body
    /// answers at its peak just after the blow has landed.
    /// </summary>
    private static double Flinch(EquipmentProjectionSubject subject, long elapsed)
    {
        double age = subject.FlinchAt is { } at ? elapsed - at : -1;
        if (age is <= FlinchDelay or >= FlinchMilliseconds)
        {
            return 0;
        }

        return age < FlinchPeak ? (age - FlinchDelay) / (FlinchPeak - FlinchDelay)
                : 1 - ((age - FlinchPeak) / (FlinchMilliseconds - FlinchPeak));
    }
}

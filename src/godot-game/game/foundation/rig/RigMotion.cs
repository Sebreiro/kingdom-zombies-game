using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The motion of one rigged actor as a function of the game clock. Each projected frame it turns the actor's
/// published state (movement, blows, hits, falls, wounds, draw, bag, stamina, work, death) into the animation tree
/// parameters of a rig frame and the audible moments since the last one. Nothing here reads the engine or the wall
/// clock, so the same snapshots always give the same poses.
/// </summary>
internal sealed class RigMotion
{
    internal RigMotion(RigFacts facts)
    {
        _facts = facts;
        _legs = new RigLegs(facts: facts);
        _fight = new RigFight(facts: facts);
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
    private const double GuardMilliseconds = 4000;
    private const double SpentGuardMilliseconds = 1200;
    private const double PainMilliseconds = 400;
    private const double StanceRate = 1.8;
    private const double GuardRate = 7;
    private const double WoundRate = 5;

    /// <summary>The pose of standing leaves the picture this fast at a start.</summary>
    private const double StartRate = 10;

    private readonly RigFacts _facts;
    private readonly RigLegs _legs;
    private readonly RigFight _fight;
    private readonly RigWounds _wounds = new();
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

    private RigFrame Live(EquipmentProjectionSubject subject, long elapsed, double delta, bool steady, RigAim aim,
            string? work)
    {
        bool stands = subject.Movement is "idle";
        RigAct? ground = _fight.Tumble.Advance(subject: subject, elapsed: elapsed);
        double upright = 1 - _fight.Tumble.Down;
        _legs.Advance(subject: subject, facing: _fight.Tumble.Facing ?? (aim.Busy ? aim.Facing : subject.Facing),
                elapsed: elapsed, delta: delta, steady: steady, hurry: subject.StrikeAt.HasValue || aim.Busy,
                beats: _beats);
        _fatigue.Advance(stamina: subject.Stamina, hostile: subject.Hostile, delta: _last is null ? 60 : delta);
        RigAct? act = _fight.Choose(subject: subject, elapsed: elapsed, delta: delta, aim: aim, work: work,
                ground: ground);
        _wounds.Advance(subject: subject, act: act, gait: _legs.Gait.Blend, stance: _stance, share: upright,
                step: _last is null ? 1 : delta * WoundRate);
        _mix.Advance(act: act, stands: stands, delta: delta, snap: _last is null);
        Dig(act: act, steady: steady);
        bool guard = Guards(subject: subject, elapsed: elapsed, bow: aim.Raised);
        Stand(stands: stands, guard: guard, delta: delta);
        _slump = Toward(current: _slump, goal: stands ? 0 : 1, step: delta * (stands ? StanceRate : StartRate));
        (string? fidget, double seek) = _calm.Fidget(elapsed: elapsed, calm: _legs.Loco is RigNames.Idle
                && act is null && _mix.Upper <= 0 && !guard && !_fatigue.Spent && !_fight.Pain);
        bool bowRight = subject.Right.Item is "IT-07";
        return Fought(upright: upright, frame: new RigFrame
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
            Whole = _mix.Whole,
            UpperMix = _mix.Upper,
            FullMix = _mix.Full,
            BowDraw = aim.Draw,
            Lean = _legs.Lean,
            Tired = _fatigue.Tired * _slump,
            BowStage = aim.Stage,
            Expression = Face(subject: subject, elapsed: elapsed, pain: _fight.Pain, stands: stands),
            Tool = act?.Tool,
            Food = act?.Food,
            LeftArrow = aim.Arrow && !bowRight,
            RightArrow = aim.Arrow && bowRight,
            HideLeft = act?.HideLeft ?? false,
            HideRight = act?.HideRight ?? false,
            PackFront = act?.PackFront ?? false,
            Delta = delta,
            Beats = [.. _beats],
        });
    }

    /// <summary>
    /// Adds the layers of the fight. What bends a standing body is there as far as the ground leaves it upright.
    /// </summary>
    private RigFrame Fought(RigFrame frame, double upright)
    {
        RigReaction reaction = _fight.Reaction;
        return frame with
        {
            Lean = frame.Lean * upright,
            Tired = frame.Tired * upright,
            Flinch = reaction.Flinch,
            Switch = _mix.Switch,
            Kept = _mix.Kept,
            Roll = _fight.Tumble.Roll,
            Limp = _wounds.Limp,
            PressLeft = _wounds.Left,
            PressRight = _wounds.Right,
            Hurt = _wounds.Hurt,
            WindUp = _fight.WindUp * upright,
            HitHead = reaction.Head,
            HitFold = reaction.Fold,
            HitTurn = reaction.Turn,
            HitBack = reaction.Back,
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
    /// The end: from now on the physics moves the body. The face shows the pain for a moment, and then the eyes close.
    /// </summary>
    private static RigFrame Fall(EquipmentProjectionSubject subject, double died, long elapsed, double delta)
    {
        return new RigFrame
        {
            Facing = subject.Facing,
            Dead = true,
            Expression = elapsed - died < PainMilliseconds ? RigNames.Pain : RigNames.Blink,
            Delta = delta,
        };
    }

    /// <summary>
    /// Gets whether the actor still holds its guard after a blow it gave or took. Who gets up from the ground does it
    /// on guard. An archer keeps its bow instead, and an actor out of breath drops the guard sooner.
    /// </summary>
    private bool Guards(EquipmentProjectionSubject subject, long elapsed, bool bow)
    {
        if (_fight.Tumble.Facing.HasValue)
        {
            _foughtAt = elapsed;
            return true;
        }

        if (subject.StrikeAt.HasValue && !bow && (subject.Hostile || !subject.Aim.HasValue))
        {
            _foughtAt = elapsed;
        }
        else if (Latest(first: Latest(first: subject.FlinchAt, second: subject.Hit?.At), second:
                subject.ShoveAt) is { } blow
                && elapsed >= blow && !(_foughtAt >= blow))
        {
            _foughtAt = blow;
        }

        return _foughtAt is { } fought && elapsed >= fought && elapsed - fought
                < (_fatigue.Spent ? SpentGuardMilliseconds : GuardMilliseconds)
                && !FoundationEquipmentProjection.HasBow(subject: subject);
    }

    /// <summary>Gets the later one of two moments that may be missing.</summary>
    private static double? Latest(double? first, double? second)
    {
        return first > second || second is null ? first : second;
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

    private string? Face(EquipmentProjectionSubject subject, long elapsed, bool pain, bool stands)
    {
        if (pain)
        {
            return RigNames.Pain;
        }

        if (_fatigue.Spent && (stands || _fatigue.Tired > 0.8))
        {
            return RigNames.Strain;
        }

        return !subject.Hostile && _calm.Blinks(elapsed: elapsed) ? RigNames.Blink : null;
    }
}

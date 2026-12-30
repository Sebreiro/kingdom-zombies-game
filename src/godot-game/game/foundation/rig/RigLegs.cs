using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The legs and the balance of one rigged actor: which locomotion state shows and where in it the actor is, the turn
/// from one side to the other, the skid of a runner that stops or reverses, the time in the air and the landing, and
/// how far the body leans into a change of speed. It also finds the audible moments of all of these.
/// </summary>
internal sealed class RigLegs
{
    internal RigLegs(RigFacts facts)
    {
        _offset = facts.Offset;
        Gait = new RigGait(facts: facts);
    }

    internal RigGait Gait { get; }
    internal RigTurn Side { get; } = new();
    internal string Loco { get; private set; } = RigNames.Idle;

    /// <summary>Gets how the body answers a change of speed, -1 braking to 1 speeding up.</summary>
    internal double Lean { get; private set; }

    /// <summary>
    /// Moves on by the time since the last frame. A steady frame follows its predecessor closely; only then the change
    /// between the two is a motion that shows a skid and sounds. The way that a push drives the body is not a motion of
    /// its legs.
    /// </summary>
    internal void Advance(EquipmentProjectionSubject subject, int facing, long elapsed, double delta, bool steady,
            bool hurry, List<RigBeat> beats)
    {
        string movement = subject.Movement;
        double x = subject.At.x / 1000;
        double moved = _movement is null ? 0 : x - _x - (subject.Driven / 1000);
        int way = Math.Sign(value: Math.Round(value: moved, digits: 4));
        if (steady && Gait.Runs && !_skidAt.HasValue)
        {
            Brake(movement: movement, facing: facing, turnsBack: way * _way < 0, elapsed: elapsed, beats: beats);
        }

        _way = way != 0 ? way : _way;

        Side.Advance(facing: facing, delta: delta, seconds: hurry ? HurriedTurn : _reverses ? ReversingTurn : Turn);
        bool skids = Skids(movement: movement, elapsed: elapsed);
        Fly(air: movement is "jump", height: subject.At.y / 1000, elapsed: elapsed, steady: steady, beats: beats);
        bool moving = Moves(movement: movement);
        bool back = movement is "back" != (Side.Drawn != facing);
        if (moving && !skids)
        {
            Gait.Step(moved: Math.Abs(value: moved), back: back, delta: delta);
        }
        else
        {
            Gait.Stand(delta: delta);
        }

        Loco = Pick(moving: moving, back: back, skids: skids, elapsed: elapsed);
        Balance(moved: moved, delta: delta, free: !_airAt.HasValue && !skids);
        if (steady)
        {
            Sound(beats: beats);
        }

        _x = x;
        _movement = movement;
    }

    /// <summary>Gets the position in the clip of the current state, in seconds.</summary>
    internal double Seek(long elapsed)
    {
        return Loco switch
        {
            RigNames.Move or RigNames.Back => Gait.Phase,
            RigNames.Air => Within(since: _airAt, elapsed: elapsed, seconds: RigNames.JumpSeconds),
            RigNames.Land => Within(since: _landAt, elapsed: elapsed, seconds: RigNames.LandSeconds),
            RigNames.Skid when _reverses => 2 * Within(since: _skidAt, elapsed: elapsed,
                    seconds: RigNames.SkidSeconds / 2),
            RigNames.Skid => Within(since: _skidAt, elapsed: elapsed, seconds: RigNames.SkidSeconds),
            RigNames.Turn => Side.Progress,
            _ => ((elapsed / 1000.0) + (_offset * RigNames.IdleSeconds)) % RigNames.IdleSeconds,
        };
    }

    private const double Turn = 0.22;
    private const double HurriedTurn = 0.1;
    private const double ReversingTurn = 0.26;
    private const long StopMilliseconds = 230;
    private const long ReverseMilliseconds = 130;
    private const long LandMilliseconds = 300;
    private const long RunOutMilliseconds = 70;
    private const double LeanSpeed = 2.4;
    private const double LeanRate = 8;
    private const double PaceRate = 6;
    private const double FastestSpeed = 14;

    /// <summary>The fall in units that lands with full force; a plain jump falls half of it.</summary>
    private const double FullFall = 3;

    private readonly double _offset;
    private string? _movement;
    private double _x;
    private double _pace;
    private double _peak;
    private long? _airAt;
    private long? _landAt;
    private long? _skidAt;
    private bool _reverses;
    private int _skidSide;

    /// <summary>The direction of the last motion, 0 before the first.</summary>
    private int _way;

    private static bool Moves(string? movement)
    {
        return movement is "walk" or "back" or "faster";
    }

    private static double Within(long? since, long elapsed, double seconds)
    {
        return Math.Clamp(value: (elapsed - (since ?? elapsed)) / 1000.0, min: 0, max: seconds);
    }

    /// <summary>A runner that stops or goes back starts to skid.</summary>
    private void Brake(string movement, int facing, bool turnsBack, long elapsed, List<RigBeat> beats)
    {
        bool reverses = Moves(movement: movement) && (turnsBack
                || movement is "faster" && _movement is "faster" && Side.Drawn == -facing && !Side.Turning);
        if (reverses || movement is "idle" && Moves(movement: _movement))
        {
            _skidAt = elapsed;
            _reverses = reverses;
            _skidSide = Side.Drawn;
            beats.Add(item: new RigBeat(kind: RigBeatKind.Skid, strength: Gait.Share));
        }
    }

    /// <summary>
    /// Gets whether the skid goes on: for a moment, and never past the turn of the body. A step after a stop ends it,
    /// and so does a stop after a change of direction.
    /// </summary>
    private bool Skids(string movement, long elapsed)
    {
        bool skids = _skidAt is { } start && Side.Drawn == _skidSide && (_reverses
                ? Moves(movement: movement) && elapsed - start < ReverseMilliseconds
                : movement is "idle" && elapsed - start < StopMilliseconds);
        if (!skids)
        {
            _skidAt = null;
            _reverses = false;
        }

        return skids;
    }

    private string Pick(bool moving, bool back, bool skids, long elapsed)
    {
        if (_airAt.HasValue)
        {
            return RigNames.Air;
        }

        if (_landAt is { } land)
        {
            if (elapsed - land < (moving ? RunOutMilliseconds : LandMilliseconds))
            {
                return RigNames.Land;
            }

            _landAt = null;
        }

        if (skids)
        {
            return RigNames.Skid;
        }

        if (moving)
        {
            return back ? RigNames.Back : RigNames.Move;
        }

        return Side.Turning ? RigNames.Turn : RigNames.Idle;
    }

    private void Fly(bool air, double height, long elapsed, bool steady, List<RigBeat> beats)
    {
        if (air)
        {
            if (!_airAt.HasValue)
            {
                _airAt = elapsed;
                _peak = height;
                _landAt = null;
                if (steady)
                {
                    beats.Add(item: new RigBeat(kind: RigBeatKind.Takeoff, strength: 0.5 + (0.5 * Gait.Share)));
                }
            }

            _peak = Math.Max(val1: _peak, val2: height);
            return;
        }

        if (!_airAt.HasValue)
        {
            return;
        }

        _airAt = null;
        _landAt = elapsed;
        if (steady)
        {
            beats.Add(item: new RigBeat(kind: RigBeatKind.Land,
                    strength: Math.Clamp(value: (_peak - height) / FullFall, min: 0.1, max: 1)));
        }
    }

    /// <summary>
    /// Leans into a change of speed: the balance follows the speed with a delay, and the difference is the lean.
    /// </summary>
    private void Balance(double moved, double delta, bool free)
    {
        if (Side.Passed)
        {
            Lean = -Lean;
        }

        if (delta <= 0)
        {
            return;
        }

        double speed = moved / delta;
        speed = Math.Abs(value: speed) > FastestSpeed ? _pace : speed;
        double wanted = free ? Math.Clamp(value: (speed - _pace) * Side.Drawn / LeanSpeed, min: -1, max: 1) : 0;
        _pace += (speed - _pace) * Math.Min(val1: 1, val2: delta * PaceRate);
        Lean += Math.Clamp(value: wanted - Lean, min: -delta * LeanRate, max: delta * LeanRate);
    }

    private void Sound(List<RigBeat> beats)
    {
        if (Gait.Stepped && Loco is RigNames.Move or RigNames.Back)
        {
            beats.Add(item: new RigBeat(kind: Loco is RigNames.Back ? RigBeatKind.StepBack
                    : Gait.Runs ? RigBeatKind.StepRun : RigBeatKind.StepWalk, strength: Gait.Share));
        }

        if (Side.Passed && Loco is RigNames.Turn)
        {
            beats.Add(item: new RigBeat(kind: RigBeatKind.Turn, strength: 0.5));
        }
    }
}

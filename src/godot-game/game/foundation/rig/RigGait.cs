using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The step cycle of one rigged actor: how far it has turned and which gait (walk, jog or run) fits the speed. The
/// cycle turns with the distance covered, so a planted foot stays in place. Walking backward turns the same cycle, so
/// the legs go on where they are when the actor changes between forward and backward.
/// </summary>
internal sealed class RigGait
{
    internal RigGait(RigFacts facts)
    {
        _walk = facts.Walk;
        _jog = facts.Jog;
        _run = facts.Run;
        _back = facts.Back;
        _phase = facts.Offset - Math.Floor(d: facts.Offset);
    }

    internal double Phase => _phase;
    internal double Blend => _blend;

    /// <summary>Gets the speed as a share of a full run, 0 to 1.</summary>
    internal double Share => Math.Clamp(value: _speed / (_run.Stride * RunCadence), min: 0, max: 1);

    /// <summary>Gets whether the legs run rather than jog, walk or stand.</summary>
    internal bool Runs => _stepping && _blend > RunBlend;

    /// <summary>Gets whether a foot came down in the last advance.</summary>
    internal bool Stepped { get; private set; }

    /// <summary>
    /// Stops the legs. After a short stand the next step starts with one foot just past the other, so the actor steps
    /// off instead of falling into a stride.
    /// </summary>
    internal void Stand(double delta)
    {
        Stepped = false;
        _speed = 0;
        _stood += delta;
        _stepping = false;
    }

    /// <summary>Turns the cycle by the distance covered in units.</summary>
    internal void Step(double moved, bool back, double delta)
    {
        Stepped = false;
        if (delta <= 0)
        {
            return;
        }

        if (_stood > SettleSeconds)
        {
            _phase = _phase is < StepOff or >= StepOff + 0.5 ? StepOff : StepOff + 0.5;
        }

        _stood = 0;
        double speed = moved / delta;
        if (speed is < 0.2 or > FastestSpeed)
        {
            speed = BlockedSpeed;
        }

        double target = Fit(speed: speed);
        _blend = _stepping ? _blend + ((target - _blend) * Math.Min(val1: 1, val2: delta * 8)) : target;
        _speed = _stepping ? _speed + ((speed - _speed) * Math.Min(val1: 1, val2: delta * 12)) : speed;
        _stepping = true;
        double share = _blend <= 1 ? _blend : _blend - 1;
        (RigCycle low, RigCycle high) = back ? (_back, _back) : _blend <= 1 ? (_walk, _jog) : (_jog, _run);
        double next = _phase + (speed * delta / Mix(low: low.Stride, high: high.Stride, share: share));
        Stepped = Crosses(from: _phase, to: next, at: Mix(low: low.Near, high: high.Near, share: share))
                || Crosses(from: _phase, to: next, at: Mix(low: low.Far, high: high.Far, share: share));
        _phase = next - Math.Floor(d: next);
    }

    private const double BlockedSpeed = 1.2;
    private const double FastestSpeed = 14;
    private const double WalkCadence = 1.1;
    private const double JogCadence = 1.32;
    private const double RunCadence = 1.48;
    private const double RunBlend = 1.35;
    private const double SettleSeconds = 0.12;
    private const double StepOff = 0.28;

    private readonly RigCycle _walk;
    private readonly RigCycle _jog;
    private readonly RigCycle _run;
    private readonly RigCycle _back;
    private double _phase;
    private double _blend;
    private double _speed;
    private double _stood;
    private bool _stepping;

    private double Fit(double speed)
    {
        double walk = _walk.Stride * WalkCadence;
        double jog = Math.Max(val1: walk + 0.1, val2: _jog.Stride * JogCadence);
        double run = Math.Max(val1: jog + 0.1, val2: _run.Stride * RunCadence);
        return speed <= walk ? 0 : speed <= jog ? (speed - walk) / (jog - walk)
                : speed <= run ? 1 + ((speed - jog) / (run - jog)) : 2;
    }

    private static double Mix(double low, double high, double share)
    {
        return low + ((high - low) * share);
    }

    /// <summary>Gets whether a cycle that turned from one point to a later one passed a phase.</summary>
    private static bool Crosses(double from, double to, double at)
    {
        return Math.Floor(d: to - at) > Math.Floor(d: from - at);
    }
}

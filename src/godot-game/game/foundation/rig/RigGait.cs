using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The legs of one rigged actor: which locomotion state shows, how far the gait cycle has turned and which gait
/// (walk, jog or run) fits the speed. The cycle turns with the distance covered, so a planted foot stays in place.
/// </summary>
internal sealed class RigGait
{
    internal RigGait(double walkStride, double jogStride, double runStride, double offset)
    {
        _walk = Math.Max(val1: 0.1, val2: walkStride);
        _jog = Math.Max(val1: _walk, val2: jogStride);
        _run = Math.Max(val1: _jog, val2: runStride);
        _offset = offset;
        _phase = offset - Math.Floor(d: offset);
    }

    internal (string Loco, double IdleSeek, double Blend, double Phase, double JumpSeek) Advance(string movement,
            double x, long elapsed, double delta)
    {
        double moved = _seen ? Math.Abs(value: x - _lastX) : 0;
        _lastX = x;
        _seen = true;
        double jump = 0;
        if (movement is "jump")
        {
            _jumpStart ??= elapsed;
            jump = Math.Clamp(value: (elapsed - _jumpStart.Value) / 1000.0, min: 0, max: RigNames.JumpSeconds);
        }
        else
        {
            _jumpStart = null;
        }

        if (movement is "walk" or "back" or "faster")
        {
            Step(moved: moved, delta: delta);
        }
        else
        {
            _stepping = false;
        }

        double idle = (elapsed / 1000.0) + (_offset * RigNames.IdleSeconds);
        string loco = movement is "jump" ? RigNames.Air : movement is "walk" or "back" or "faster" ? RigNames.Move
                : RigNames.Idle;
        return (loco, idle % RigNames.IdleSeconds, _blend, _phase, jump);
    }

    private const double BlockedSpeed = 1.2;
    private const double FastestSpeed = 14;
    private const double WalkCadence = 1.3;
    private const double JogCadence = 1.5;
    private const double RunCadence = 1.7;

    private readonly double _walk;
    private readonly double _jog;
    private readonly double _run;
    private readonly double _offset;
    private double _phase;
    private double _blend;
    private double _lastX;
    private bool _seen;
    private bool _stepping;
    private long? _jumpStart;

    private void Step(double moved, double delta)
    {
        if (delta <= 0)
        {
            return;
        }

        double speed = moved / delta;
        if (speed < 0.2 || speed > FastestSpeed)
        {
            speed = BlockedSpeed;
        }

        double target = Blend(speed: speed);
        _blend = _stepping ? _blend + ((target - _blend) * Math.Min(val1: 1, val2: delta * 8)) : target;
        _stepping = true;
        double stride = _blend <= 1 ? _walk + ((_jog - _walk) * _blend) : _jog + ((_run - _jog) * (_blend - 1));
        double phase = _phase + (speed * delta / stride);
        _phase = phase - Math.Floor(d: phase);
    }

    private double Blend(double speed)
    {
        double walk = _walk * WalkCadence;
        double jog = Math.Max(val1: walk + 0.1, val2: _jog * JogCadence);
        double run = Math.Max(val1: jog + 0.1, val2: _run * RunCadence);
        return speed <= walk ? 0 : speed <= jog ? (speed - walk) / (jog - walk)
                : speed <= run ? 1 + ((speed - jog) / (run - jog)) : 2;
    }
}

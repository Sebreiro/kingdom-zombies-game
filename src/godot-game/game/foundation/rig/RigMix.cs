using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// How much of an action shows. The action always plays on the upper body, and on the whole body as well while the
/// actor stands. The same clip runs on both at the same position, so an actor that starts or stops walking in the
/// middle of a blow changes only its legs.
/// </summary>
internal sealed class RigMix
{
    internal string? Clip { get; private set; }
    internal double Seek { get; private set; }
    internal double Upper { get; private set; }
    internal double Full { get; private set; }

    internal void Advance(RigAct? act, bool stands, double delta, bool snap)
    {
        if (act is not null)
        {
            Clip = act.Clip;
            Seek = act.Seek;
            _out = act.Out;
        }

        double pace = act?.Into ?? _out;
        double upper = act is null || act.Clip is RigNames.Gather or RigNames.Forage ? 0 : 1;
        double full = act is null || act.Clip is RigNames.Carry || !stands ? 0 : 1;
        Upper = Toward(current: Upper, target: upper, step: snap ? 1 : delta / pace);
        Full = Toward(current: Full, target: full, step: snap ? 1 : delta / (stands ? pace : FeetFreeSeconds));
    }

    private const double FeetFreeSeconds = 0.09;

    private double _out = 0.16;

    private static double Toward(double current, double target, double step)
    {
        return target > current ? Math.Min(val1: target, val2: current + step)
                : Math.Max(val1: target, val2: current - step);
    }
}

using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// How much of an action shows. The action always plays on the upper body, and on the whole body as well while the
/// actor stands. The same clip runs on both at the same position, so an actor that starts or stops walking in the
/// middle of a blow changes only its legs.
/// <para>
/// The two inputs hold one clip each, so an action that follows another one takes over at once. The rig then keeps the
/// pose that it showed and lets go of it over a few frames, as this class says. So no action jumps into the next.
/// </para>
/// </summary>
internal sealed class RigMix
{
    internal string? Clip { get; private set; }
    internal double Seek { get; private set; }

    /// <summary>Gets whether the clip exists only for the whole body.</summary>
    internal bool Whole { get; private set; }

    internal double Upper { get; private set; }
    internal double Full { get; private set; }

    /// <summary>Gets how many times an action took over from another one that still showed.</summary>
    internal int Switch { get; private set; }

    /// <summary>Gets how much of the pose from before the last switch still shows.</summary>
    internal double Kept { get; private set; }

    internal void Advance(RigAct? act, bool stands, double delta, bool snap)
    {
        Kept = Math.Max(val1: 0, val2: Kept - (delta / _letGo));
        if (act is not null)
        {
            if (!snap && Math.Max(val1: Upper, val2: Full) > 0
                    && !StringComparer.Ordinal.Equals(x: act.Clip, y: Clip))
            {
                Switch++;
                _letGo = Math.Clamp(value: act.Into, min: ShortestSeconds, max: LongestSeconds);
                Kept = Math.Max(val1: 0, val2: 1 - (delta / _letGo));
            }

            Clip = act.Clip;
            Seek = act.Seek;
            Whole = act.Whole || act.Clip is RigNames.Gather or RigNames.Forage;
            _out = act.Out;
        }

        double pace = act?.Into ?? _out;
        bool whole = act is { Whole: true };
        double upper = act is null || Whole ? 0 : 1;
        double full = act is null || act.Clip is RigNames.Carry || !stands && !whole ? 0 : 1;
        Upper = Toward(current: Upper, target: upper, step: snap ? 1 : delta / pace);
        Full = Toward(current: Full, target: full, step: snap ? 1 : delta / (stands || whole ? pace
                : FeetFreeSeconds));
    }

    private const double FeetFreeSeconds = 0.09;
    private const double ShortestSeconds = 0.04;
    private const double LongestSeconds = 0.12;

    private double _out = 0.16;
    private double _letGo = LongestSeconds;

    private static double Toward(double current, double target, double step)
    {
        return target > current ? Math.Min(val1: target, val2: current + step)
                : Math.Max(val1: target, val2: current - step);
    }
}

using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// One gait of a rig: the world units a cycle of two steps covers, and the phases from 0 to 1 at which the near and
/// the far foot come down.
/// </summary>
internal sealed record RigCycle
{
    internal RigCycle(double stride, double near, double far)
    {
        Stride = Math.Max(val1: 0.1, val2: stride);
        Near = near;
        Far = far;
    }

    internal double Stride { get; }
    internal double Near { get; }
    internal double Far { get; }
}

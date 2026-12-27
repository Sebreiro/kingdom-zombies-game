using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// A round spot of a body that can touch the ground: the index of the body, the middle of the spot from the centre of
/// the body, its radius, and how well it grips compared with the rest. The ground is level, so a few spots stand for a
/// whole limb.
/// </summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct GroundContact
{
    internal GroundContact(int body, double x, double y, double radius)
    {
        (Body, X, Y, Radius) = (body, x, y, radius);
    }

    internal int Body { get; }
    internal double X { get; init; }
    internal double Y { get; init; }
    internal double Radius { get; }
    internal double Grip { get; init; } = 1;

    /// <summary>
    /// Gets whether the spot loses its grip soon after the start, so that a foot which stands under a body slides away
    /// and does not hold it up.
    /// </summary>
    internal bool Slips { get; init; }
}

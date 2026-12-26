using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// What moves a body at the moment it dies: its own way on, in pixels of the rig in a second, and the blow that tips
/// it over its feet, in radians in a second. Forward is where the figure looks.
/// </summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct FallPush
{
    internal required double Forward { get; init; }
    internal required double Down { get; init; }
    internal required double Tip { get; init; }

    /// <summary>Gets the speed of a point, given from the feet; what is higher is thrown farther.</summary>
    internal (double x, double y) At(double x, double y)
    {
        return (Forward - (Tip * y), Down + (Tip * x));
    }
}

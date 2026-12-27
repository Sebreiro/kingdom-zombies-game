using System.Numerics;
using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>A round part of somebody who brushes against a cloth, in units and units per second.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct ClothBody
{
    internal required Vector2 At { get; init; }
    internal required Vector2 Velocity { get; init; }
    internal required float Radius { get; init; }
}

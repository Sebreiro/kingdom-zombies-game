using System.Runtime.InteropServices;

namespace KingdomZombies.Core.World;

[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct WorldPoint
{
    internal WorldPoint(long x, long y)
    {
        X = x;
        Y = y;
    }

    internal long X { get; }
    internal long Y { get; }
}

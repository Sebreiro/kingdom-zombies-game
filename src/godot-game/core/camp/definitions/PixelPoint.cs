using System.Runtime.InteropServices;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>An authored DT-11 assembly coordinate in pixels; 07-23 converts it to world space.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct PixelPoint
{
    internal PixelPoint(int x, int y)
    {
        X = x;
        Y = y;
    }

    internal int X { get; }
    internal int Y { get; }
}

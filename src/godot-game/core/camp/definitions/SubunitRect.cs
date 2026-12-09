using System.Runtime.InteropServices;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>A rectangle in subunits relative to its owner's position.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct SubunitRect
{
    internal SubunitRect(long x, long y, long width, long height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    internal long X { get; }
    internal long Y { get; }
    internal long Width { get; }
    internal long Height { get; }
}

using System.Runtime.InteropServices;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>An authored DT-10 rectangle in art-frame pixels: X and Y from the top-left, y grows downward.</summary>
[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct PixelRect
{
    internal PixelRect(int x, int y, int width, int height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    /// <summary>Gets the left edge in authored pixels.</summary>
    internal int X { get; }

    /// <summary>Gets the top edge in authored pixels (y grows downward).</summary>
    internal int Y { get; }

    /// <summary>Gets the width in authored pixels.</summary>
    internal int Width { get; }

    /// <summary>Gets the height in authored pixels.</summary>
    internal int Height { get; }
}

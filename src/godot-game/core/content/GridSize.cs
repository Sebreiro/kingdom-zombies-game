using System.Runtime.InteropServices;

namespace KingdomZombies.Core.Content;

[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct GridSize
{
    /// <summary>The most cells of a side that a file can give.</summary>
    internal const int Longest = 64;

    internal GridSize(int width, int height)
    {
        Width = width;
        Height = height;
    }

    internal int Width { get; }
    internal int Height { get; }
}

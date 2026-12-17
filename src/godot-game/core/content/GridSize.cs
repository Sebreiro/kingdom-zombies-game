using System.Runtime.InteropServices;

namespace KingdomZombies.Core.Content;

[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct GridSize
{
    internal GridSize(int width, int height)
    {
        Width = width;
        Height = height;
    }

    internal int Width { get; }
    internal int Height { get; }
}

using System.Runtime.InteropServices;

namespace KingdomZombies.Foundation.Inventory;

[StructLayout(layoutKind: LayoutKind.Auto)]
internal readonly record struct InventoryModelRect
{
    internal InventoryModelRect(int x, int y, int width, int height)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    internal int X { get; init; }
    internal int Y { get; init; }
    internal int Width { get; init; }
    internal int Height { get; init; }

    internal bool Intersects(InventoryModelRect other)
    {
        return X < other.X + other.Width && X + Width > other.X && Y < other.Y + other.Height
                && Y + Height > other.Y;
    }
}

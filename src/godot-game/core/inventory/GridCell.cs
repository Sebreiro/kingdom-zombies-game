using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Inventory;

internal abstract record GridCell : InventoryLocation
{
    internal int X { get; }
    internal int Y { get; }
    internal bool Rotated { get; }
    internal GridSize Footprint { get; }
    internal abstract (GridKind kind, long id) Grid { get; }

    protected GridCell(int x, int y, bool rotated, GridSize footprint)
    {
        X = x;
        Y = y;
        Rotated = rotated;
        Footprint = footprint;
    }
}

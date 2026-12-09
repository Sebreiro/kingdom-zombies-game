using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Inventory;

internal sealed record StashCell : GridCell
{
    internal StashCell(int page, int x, int y, bool rotated, GridSize footprint)
            : base(x: x, y: y, rotated: rotated, footprint: footprint)
    {
        Page = page;
    }

    internal int Page { get; }
    internal override (GridKind kind, long id) Grid => (GridKind.Stash, Page);
}

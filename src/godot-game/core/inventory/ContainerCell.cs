using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Inventory;

internal sealed record ContainerCell : GridCell
{
    internal ContainerCell(long containerId, int x, int y, bool rotated, GridSize footprint)
            : base(x: x, y: y, rotated: rotated, footprint: footprint)
    {
        ContainerId = containerId;
    }

    internal long ContainerId { get; }
    internal override (GridKind kind, long id) Grid => (GridKind.Container, ContainerId);
}

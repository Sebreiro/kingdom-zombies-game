using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotAnchorData
{
    public required string Id { get; init; }
    public required SnapshotPointData Contact { get; init; }
    public required WorldAccess Kind { get; init; }
}

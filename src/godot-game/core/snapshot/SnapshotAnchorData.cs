using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotAnchorData
{
    public required string Id { get; init; }
    public required SnapshotPointData Contact { get; init; }
    public required RunWorld.Access Kind { get; init; }
}

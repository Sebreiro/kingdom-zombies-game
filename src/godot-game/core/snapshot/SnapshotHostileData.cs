namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotHostileData
{
    public required string Id { get; init; }
    public required SnapshotPointData Contact { get; init; }
}

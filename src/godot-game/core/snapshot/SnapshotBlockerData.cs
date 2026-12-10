namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotBlockerData
{
    public required string Id { get; init; }
    public required SnapshotPointData Minimum { get; init; }
    public required SnapshotPointData Maximum { get; init; }
}

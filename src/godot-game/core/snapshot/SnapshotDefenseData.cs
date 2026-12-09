namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotDefenseData
{
    public required string Id { get; init; }
    public required SnapshotPointData Contact { get; init; }
    public required bool Completed { get; init; }
    public required bool Living { get; init; }
    public required bool IsWall { get; init; }
    public required decimal Health { get; init; }
    public required decimal? Maximum { get; init; }
}

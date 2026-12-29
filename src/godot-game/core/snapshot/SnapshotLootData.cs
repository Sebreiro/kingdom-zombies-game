namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotLootData
{
    public required SnapshotLootTargetData[] Targets { get; init; }
    public required SnapshotDeathData[] Deaths { get; init; }
    public required long LastTargetId { get; init; }
}

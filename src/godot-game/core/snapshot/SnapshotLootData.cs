namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotLootData
{
    public required SnapshotLootTargetData[] Targets { get; init; }
    public required SnapshotDeathData[] Deaths { get; init; }
    public required long LastTargetId { get; init; }
}

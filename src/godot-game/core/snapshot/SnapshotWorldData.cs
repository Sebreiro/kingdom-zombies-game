namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotWorldData
{
    public required SnapshotPointData Origin { get; init; }
    public required long Ground { get; init; }
    public required SnapshotPointData MainBuilding { get; init; }
    public required SnapshotRangesData Ranges { get; init; }
    public required SnapshotDefenseData[] Defenses { get; init; }
    public required SnapshotBlockerData[] Blockers { get; init; }
    public required SnapshotHostileData[] Hostiles { get; init; }
    public required SnapshotAnchorData[] Anchors { get; init; }
}

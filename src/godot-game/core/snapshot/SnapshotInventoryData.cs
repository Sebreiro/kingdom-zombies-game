namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotInventoryData
{
    public required SnapshotSizeData StashGrid { get; init; }
    public required bool LegacyStash { get; init; }
    public required int StashPageCount { get; init; }
    public required long NextItemId { get; init; }
    public required int MaximumContainerLevels { get; init; }
    public required SnapshotItemData[] Items { get; init; }
    public required SnapshotQuickReferenceData[] QuickReferences { get; init; }
}

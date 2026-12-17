namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotItemData
{
    public required long Id { get; init; }
    public required string DefinitionId { get; init; }
    public required int Quantity { get; init; }
    public required decimal? Condition { get; init; }
    public required SnapshotSizeData? Storage { get; init; }
    public required SnapshotLocationData Location { get; init; }
    public required SnapshotItemLayoutData Layout { get; init; }
}

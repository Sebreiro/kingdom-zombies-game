namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotItemLayoutData
{
    public required SnapshotSizeData Footprint { get; init; }
    public required bool Rotatable { get; init; }
    public required int MaximumStack { get; init; }
    public required SnapshotSizeData? Storage { get; init; }
    public required decimal? MaximumCondition { get; init; }
    public required string? Slot { get; init; }
    public required string Pack { get; init; }
    public required string Icon { get; init; }
    public required string? FitFile { get; init; }
    public required string? FitItem { get; init; }
    public required bool Legacy { get; init; }
}

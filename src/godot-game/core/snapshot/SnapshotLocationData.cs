namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotLocationData
{
    public required SnapshotLocationKind Kind { get; init; }
    public required string? TargetId { get; init; }
    public required string? Slot { get; init; }
    public required long? GridId { get; init; }
    public required int? X { get; init; }
    public required int? Y { get; init; }
    public required bool? Rotated { get; init; }
    public required SnapshotSizeData? Footprint { get; init; }
}

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotPageEffectData
{
    public required int PageNumber { get; init; }
    public required SnapshotCellData[] ChangedCells { get; init; }
    public required int MorePages { get; init; }
}

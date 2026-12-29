namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotIntentData
{
    public required string BindingId { get; init; }
    public required long Generation { get; init; }
    public required long Sequence { get; init; }
    public required int Direction { get; init; }
    public required bool Sprint { get; init; }
    public int Look { get; init; }
}

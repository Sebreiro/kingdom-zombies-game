namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotWaitData
{
    public required string BindingId { get; init; }
    public required long Epoch { get; init; }
    public required int Slot { get; init; }
    public required long At { get; init; }
}

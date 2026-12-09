using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotRespawnReceiptData
{
    public required string BindingId { get; init; }
    public required long Epoch { get; init; }
    public required long Sequence { get; init; }
    public required RunSuccession.Status Status { get; init; }
}

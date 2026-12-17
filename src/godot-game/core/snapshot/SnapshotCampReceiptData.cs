using KingdomZombies.Core.Camp;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotCampReceiptData
{
    public required string BindingId { get; init; }
    public required long Generation { get; init; }
    public required long Sequence { get; init; }
    public required string Kind { get; init; }
    public required CampActionStatus Status { get; init; }
}

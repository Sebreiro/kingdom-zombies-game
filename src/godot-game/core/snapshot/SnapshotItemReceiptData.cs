using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotItemReceiptData
{
    public required string BindingId { get; init; }
    public required long Generation { get; init; }
    public required long Sequence { get; init; }
    public required ItemActionStatus Status { get; init; }
    public required SnapshotSelectionData? Selection { get; init; }
    public required bool SelectionLost { get; init; }
    public required SnapshotPageEffectData? StashEffect { get; init; }
}

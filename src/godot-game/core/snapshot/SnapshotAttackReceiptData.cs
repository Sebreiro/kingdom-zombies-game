using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotAttackReceiptData
{
    public required string Id { get; init; }
    public required long Generation { get; init; }
    public required long Sequence { get; init; }
    public required RunCombat.Status Status { get; init; }
}

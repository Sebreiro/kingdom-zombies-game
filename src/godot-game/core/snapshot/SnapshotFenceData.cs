namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotFenceData
{
    public required long Generation { get; init; }
    public required long Sequence { get; init; }
}

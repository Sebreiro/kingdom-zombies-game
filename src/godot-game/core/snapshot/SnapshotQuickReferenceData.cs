namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotQuickReferenceData
{
    public required string SurvivorId { get; init; }
    public required int Slot { get; init; }
    public required long ItemId { get; init; }
}

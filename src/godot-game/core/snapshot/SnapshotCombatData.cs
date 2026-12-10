namespace KingdomZombies.Core.Snapshot;

internal sealed class SnapshotCombatData
{
    public required SnapshotHitData[] FatalHits { get; init; }
    public required SnapshotArrowData[] Arrows { get; init; }
    public required SnapshotImpactData[] Impacts { get; init; }
    public required long LastArrowId { get; init; }
}

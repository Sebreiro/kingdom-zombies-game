namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotDeathData
{
    public required string SurvivorId { get; init; }
    public required string CorpseId { get; init; }
    public required SnapshotPointData Contact { get; init; }
    public required decimal At { get; init; }
    public required SnapshotLeaseData? Lease { get; init; }
}

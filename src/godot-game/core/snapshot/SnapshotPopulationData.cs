namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotPopulationData
{
    public required SnapshotSurvivorData[] Survivors { get; init; }
    public required SnapshotLeaseData[] Leases { get; init; }
    public required string[] IssuedBindings { get; init; }
    public required long LastControlGeneration { get; init; }
}

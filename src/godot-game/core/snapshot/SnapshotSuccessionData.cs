namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotSuccessionData
{
    public required SnapshotWaitData[] Waiting { get; init; }
    public required int Seed { get; init; }
    public required long DrawPosition { get; init; }
    public required string RuntimeContract { get; init; }
}

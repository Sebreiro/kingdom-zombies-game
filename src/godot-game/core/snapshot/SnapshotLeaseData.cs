namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotLeaseData
{
    public required string SessionId { get; init; }
    public required string PlayerId { get; init; }
    public required string BindingId { get; init; }
    public required int Slot { get; init; }
    public required string SurvivorId { get; init; }
    public required long Generation { get; init; }
    public required bool Reassigned { get; init; }
}

namespace KingdomZombies.Core.Snapshot;

internal sealed record SnapshotParticipantData
{
    public required string BindingId { get; init; }
    public required string Label { get; init; }
    public required int Slot { get; init; }
    public required bool Ready { get; init; }
    public required string PlayerId { get; init; }
    public required string ActorId { get; init; }
    public required long Position { get; init; }
    public required int Facing { get; init; }
    public required long Elapsed { get; init; }
}

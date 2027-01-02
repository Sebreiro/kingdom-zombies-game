namespace KingdomZombies.Core.Snapshot;

/// <summary>One player of a run and the survivor that this player had last.</summary>
internal sealed record SnapshotLinkData
{
    public required string PlayerId { get; init; }
    public required string SurvivorId { get; init; }
}

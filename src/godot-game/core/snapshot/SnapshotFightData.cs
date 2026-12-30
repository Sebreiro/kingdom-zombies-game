namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// What a hit or a blow still does to a survivor or zombie at the time of the save. The row is missing when nothing
/// ever did. The last hit itself, the number of hits and the way of the pushes are only for the pictures, so a save
/// does not hold them. It does not hold the heavy blow of a player either: a load ends the control, and that ends the
/// blow.
/// </summary>
internal sealed class SnapshotFightData
{
    public required decimal? StaggerUntil { get; init; }
    public required decimal? DownAt { get; init; }
    public required int DownSide { get; init; }
    public required decimal? ActsAt { get; init; }

    /// <summary>Gets when the blow that a zombie winds up lands, or null.</summary>
    public required decimal? LandsAt { get; init; }

    public required decimal? ShoveAt { get; init; }
}

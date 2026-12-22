namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// The campaign part of one zombie. Its body is the hostile survivor row with the same ID, whose role is the
/// archetype ID.
/// </summary>
internal sealed record ZombieRecord
{
    public required string Id { get; init; }
    public required string WaveId { get; init; }
    public required string SourceId { get; init; }
    public required ZombieMode Mode { get; init; }

    /// <summary>The portal of a retreat.</summary>
    public required string? DestinationId { get; init; }

    public required string? TargetId { get; init; }

    /// <summary>The walking direction of the next step: -1, 0 or 1.</summary>
    public required int Direction { get; init; }

    /// <summary>
    /// The place where the walk ends, in the coordinates of the exact survivor position: world X minus the X of the
    /// world origin.
    /// </summary>
    public required decimal? StopX { get; init; }
}

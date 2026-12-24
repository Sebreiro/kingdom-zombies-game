namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// One survivor of a People sample with the job and the record of this moment (<see cref="CampJobSample"/>).
/// </summary>
internal sealed record CampJobPerson
{
    internal required string Id { get; init; }
    internal required int Ordinal { get; init; }
    internal required string Role { get; init; }

    /// <summary>Gets the activity by its word on the wire.</summary>
    internal required string Activity { get; init; }

    /// <summary>Gets the target of the record: the stash, a building, the food of a Gathering record, or null.
    /// </summary>
    internal required string? Target { get; init; }

    /// <summary>Gets the number of the player that controls the survivor, or null.</summary>
    internal required int? Slot { get; init; }
}

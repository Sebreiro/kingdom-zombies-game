using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the selected survivor's detail and its five job rows.</summary>
internal sealed record CampRosterDetail
{
    internal required string Id { get; init; }

    /// <summary>Gets the ID of the job the survivor has in this view.</summary>
    internal required string Role { get; init; }

    internal required string Name { get; init; }
    internal required string Status { get; init; }
    internal required string Activity { get; init; }
    internal required string? Reason { get; init; }
    internal required string? ResultId { get; init; }
    internal required ImmutableArray<CampRosterJobLine> Jobs { get; init; }
}

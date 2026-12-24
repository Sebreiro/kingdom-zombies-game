using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds every text and enabled flag of the People tab for one readback.</summary>
internal sealed record CampRosterView
{
    internal required string Survivor { get; init; }
    internal required CampRosterHeader Header { get; init; }
    internal required CampJobBoard Board { get; init; }
    internal required ImmutableArray<CampRosterGroup> Groups { get; init; }
    internal required CampRosterDetail? Detail { get; init; }
    internal required CampRosterEmpty? Empty { get; init; }
    internal required string? FeedbackId { get; init; }
}

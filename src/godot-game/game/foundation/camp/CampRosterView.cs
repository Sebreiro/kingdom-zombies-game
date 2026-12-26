namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds every text and enabled flag of the People tab for one readback.</summary>
internal sealed record CampRosterView
{
    internal required string Survivor { get; init; }
    internal required CampRosterHeader Header { get; init; }
    internal required CampJobBoard Board { get; init; }

    /// <summary>Gets what selecting a person does, or null while there is nobody to select.</summary>
    internal required string? PickHint { get; init; }

    internal required string? FeedbackId { get; init; }
}

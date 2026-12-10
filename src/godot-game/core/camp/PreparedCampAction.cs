namespace KingdomZombies.Core.Camp;

internal sealed record PreparedCampAction
{
    internal PreparedCampAction(CampActionStatus status, CampCandidate? candidate)
    {
        Status = status;
        Candidate = candidate;
    }

    internal CampActionStatus Status { get; }
    internal CampCandidate? Candidate { get; }
}

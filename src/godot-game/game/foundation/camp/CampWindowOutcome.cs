using System;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the host status of one submission and the time it was resolved.</summary>
internal sealed record CampWindowOutcome
{
    internal CampWindowOutcome(CampWindowSubmission submission, string status, long at)
    {
        Submission = submission;
        Status = status;
        At = at;
    }

    internal CampWindowSubmission Submission { get; init; }
    internal string Status { get; init; }
    internal long At { get; init; }
    internal bool Accepted => StringComparer.Ordinal.Equals(x: Status, y: "Accepted");
}

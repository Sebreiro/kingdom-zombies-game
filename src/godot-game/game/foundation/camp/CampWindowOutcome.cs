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

    /// <summary>
    /// Gets whether the player has what the press asked for. A ring that comes while the alarm is already on counts
    /// too: the host changed nothing, and the camp defends itself as the player wanted (U-30). So nobody hears a
    /// refusal or reads one, on the host and on a guest.
    /// </summary>
    internal bool Accepted => StringComparer.Ordinal.Equals(x: Status, y: "Accepted")
            || StringComparer.Ordinal.Equals(x: Status, y: "AlarmActive")
                    && StringComparer.Ordinal.Equals(x: Submission.Terms.Kind, y: CampActionRows.BellKind);
}

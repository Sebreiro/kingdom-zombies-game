using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Outcome;

/// <summary>Closes the victory card that all players share.</summary>
internal static class VictoryDismissal
{
    /// <summary>
    /// Closes the open card for the host and publishes that for everybody. The host needs no living survivor. It is
    /// true only when this call closed the card: every other binding, a run without a victory, a repeat and a lost run
    /// change nothing.
    /// </summary>
    internal static bool Submit(FoundationSession session, string bindingId)
    {
        lock (session.Gate)
        {
            RunPublication current = session.Publication;
            CampaignOutcome outcome = current.Campaign.Outcome;
            return session.Active && bindingId is "local"
                    && outcome is { VictoryAt: not null, DefeatAt: null, Dismissed: false }
                    && session.Revisions.TryPublish(participants: current.Snapshot.Participants,
                            campaign: current.Campaign.WithOutcome(outcome: outcome with { Dismissed = true }));
        }
    }
}

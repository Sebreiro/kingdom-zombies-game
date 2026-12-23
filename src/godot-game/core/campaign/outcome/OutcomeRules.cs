using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;

namespace KingdomZombies.Core.Campaign.Outcome;

/// <summary>Decides about victory and defeat.</summary>
internal static class OutcomeRules
{
    /// <summary>
    /// Runs sixth, after everything that can kill, destroy or spawn. It looks at the final state of the moment and
    /// never at the single hits, so their order changes nothing. A defeat goes before a victory. Each of them is
    /// written once: after a defeat nothing changes, and a defeat keeps an earlier victory.
    /// </summary>
    internal static CampaignFrame Judge(CampaignFrame frame)
    {
        CampaignOutcome outcome = frame.Campaign.Outcome;
        if (outcome.DefeatAt is not null)
        {
            return frame;
        }

        CampBundle candidate = frame.Candidate;
        bool fallen = RunCampSites.DefenseOf(world: candidate.World, id: RunCampSites.MainId) is { Living: false };
        bool deserted = !candidate.Population.Survivors.Any(predicate: survivor => survivor.EligibleForControl);
        if (fallen || deserted)
        {
            outcome = outcome with
            {
                DefeatAt = frame.Moment.Interval.Now,
                DefeatDay = candidate.Camp.Clock.Day,
                MainDestroyed = fallen,
                NoSurvivors = deserted,
            };
        }
        else if (outcome.VictoryAt is null
                && frame.Campaign.Portals.All(predicate: portal => portal.DestroyedAt is not null))
        {
            outcome = outcome with
            {
                VictoryAt = frame.Moment.Interval.Now,
                VictoryDay = candidate.Camp.Clock.Day,
            };
        }

        return frame.WithCampaign(campaign: frame.Campaign.WithOutcome(outcome: outcome));
    }
}

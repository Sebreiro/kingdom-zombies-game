using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign;

/// <summary>
/// The input of one settlement of the campaign: the last published root, the time (Previous, Now] and the parts of
/// the next root so far. The interval of a command is empty. The portal hits of the moment stand in the combat state
/// of the candidate.
/// </summary>
internal sealed record CampaignMoment
{
    internal CampaignMoment(RunPublication previous, CampInterval interval, RunCampaign campaign,
            CampBundle candidate, LootState loot)
    {
        Previous = previous;
        Interval = interval;
        Campaign = campaign;
        Candidate = candidate;
        Loot = loot;
    }

    internal RunPublication Previous { get; }

    /// <summary>Its campaign is the one at the start of the moment and serves the camp duties, not the rules.</summary>
    internal CampInterval Interval { get; }

    internal RunCampaign Campaign { get; }
    internal CampBundle Candidate { get; }
    internal LootState Loot { get; }
}

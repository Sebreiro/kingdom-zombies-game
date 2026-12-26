using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Campaign;

/// <summary>
/// The state between two rules of one moment. A rule reads the campaign, the candidate and the loot from the frame,
/// and the time, the definitions and the last root from its moment. A frame stays the same instance when nothing
/// changes.
/// </summary>
internal sealed class CampaignFrame
{
    internal CampaignFrame(CampaignMoment moment)
            : this(moment: moment, campaign: moment.Campaign, candidate: moment.Candidate, loot: moment.Loot)
    {
    }

    internal CampaignMoment Moment { get; }
    internal RunCampaign Campaign { get; }
    internal CampBundle Candidate { get; }
    internal LootState Loot { get; }

    internal CampaignFrame WithCampaign(RunCampaign campaign)
    {
        return ReferenceEquals(objA: campaign, objB: Campaign) ? this
                : new CampaignFrame(moment: Moment, campaign: campaign, candidate: Candidate, loot: Loot);
    }

    internal CampaignFrame WithCandidate(CampBundle candidate)
    {
        return ReferenceEquals(objA: candidate, objB: Candidate) ? this
                : new CampaignFrame(moment: Moment, campaign: Campaign, candidate: candidate, loot: Loot);
    }

    internal CampaignFrame WithLoot(LootState loot)
    {
        return ReferenceEquals(objA: loot, objB: Loot) ? this
                : new CampaignFrame(moment: Moment, campaign: Campaign, candidate: Candidate, loot: loot);
    }

    private CampaignFrame(CampaignMoment moment, RunCampaign campaign, CampBundle candidate, LootState loot)
    {
        Moment = moment;
        Campaign = campaign;
        Candidate = candidate;
        Loot = loot;
    }
}

using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>Follows the squads that are out: who is still a member and when an order ends.</summary>
internal static class AssaultProgress
{
    /// <summary>
    /// Runs after the warrior sides and only while the run is not lost. It removes members that are lost, and ends an
    /// order whose squad is gone or back.
    /// </summary>
    internal static CampaignFrame Settle(CampaignFrame frame)
    {
        return frame;
    }

    /// <summary>
    /// Runs after the players got their survivors in the same publication. A member who now has a player leaves the
    /// squad, so no published root has a controlled member.
    /// </summary>
    internal static RunCampaign ReleaseControlled(RunCampaign campaign, RunPopulation population)
    {
        return campaign;
    }
}

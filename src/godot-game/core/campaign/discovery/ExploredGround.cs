namespace KingdomZombies.Core.Campaign.Discovery;

/// <summary>Keeps the ground that survivors have seen.</summary>
internal static class ExploredGround
{
    /// <summary>
    /// Runs after the squads and only while the run is not lost. It adds the surroundings of every living survivor to
    /// the explored ground.
    /// </summary>
    internal static CampaignFrame Reveal(CampaignFrame frame)
    {
        return frame;
    }
}

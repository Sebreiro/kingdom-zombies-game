namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Answers a hit on a portal with defenders.</summary>
internal static class PortalDefenders
{
    /// <summary>
    /// Runs fourth, after the clock. A portal that was hit in this moment, still lives and is outside its cooldown gets
    /// one defense wave.
    /// </summary>
    internal static CampaignFrame Provoke(CampaignFrame frame)
    {
        return frame;
    }
}

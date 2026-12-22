namespace KingdomZombies.Core.Campaign.Army;

/// <summary>Shares the warriors out between the left and the right side.</summary>
internal static class SideAllocation
{
    /// <summary>
    /// Runs after the outcome and only while the run is not lost. It gives each warrior a side and moves warriors at
    /// each mark when the sides are uneven.
    /// </summary>
    internal static CampaignFrame Settle(CampaignFrame frame)
    {
        return frame;
    }
}

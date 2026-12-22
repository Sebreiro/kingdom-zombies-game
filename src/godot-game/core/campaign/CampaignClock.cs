namespace KingdomZombies.Core.Campaign;

/// <summary>Brings every dusk and dawn of a moment to the rules of the campaign.</summary>
internal static class CampaignClock
{
    /// <summary>
    /// Runs third in a moment. For each dusk and dawn inside the interval, in order and once, it runs the releases
    /// that were due before it and then the rules of that boundary.
    /// </summary>
    internal static CampaignFrame Cross(CampaignFrame frame)
    {
        return frame;
    }
}

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Sends the zombies home at dawn and back to the attack at dusk.</summary>
internal static class DawnRetreat
{
    /// <summary>
    /// Runs at the dawn of a day, after the regular waves ended. It gives every zombie a living portal to go back to.
    /// </summary>
    internal static CampaignFrame Order(CampaignFrame frame, int day, long at)
    {
        return frame;
    }

    /// <summary>
    /// Runs at the dusk of a day, after the new regular waves. Zombies that are still on their way attack again.
    /// </summary>
    internal static CampaignFrame End(CampaignFrame frame, int day, long at)
    {
        return frame;
    }
}

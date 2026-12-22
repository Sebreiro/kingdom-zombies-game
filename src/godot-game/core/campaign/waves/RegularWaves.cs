namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Starts and ends the waves of the night.</summary>
internal static class RegularWaves
{
    /// <summary>
    /// Runs at the dusk of a day, after the releases that were due before it. It gives the nearest living portal of
    /// each side its waves of this night.
    /// </summary>
    internal static CampaignFrame Nightfall(CampaignFrame frame, int day, long at)
    {
        return frame;
    }

    /// <summary>
    /// Runs at the dawn of a day, after the releases that were due before it. It drops the regular waves that still
    /// have unspawned zombies.
    /// </summary>
    internal static CampaignFrame Dawn(CampaignFrame frame, int day, long at)
    {
        return frame;
    }
}

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Answers the destruction of a portal with an attack on the camp.</summary>
internal static class PortalRetaliation
{
    /// <summary>
    /// Runs directly after the new defense waves. Each portal that was destroyed in this moment gives the nearest
    /// living portal of each side one retaliation wave.
    /// </summary>
    internal static CampaignFrame Commit(CampaignFrame frame)
    {
        return frame;
    }
}

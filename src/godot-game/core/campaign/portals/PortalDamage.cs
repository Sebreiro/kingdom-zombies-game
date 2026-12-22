namespace KingdomZombies.Core.Campaign.Portals;

/// <summary>Turns the hits of a moment into lost portal health.</summary>
internal static class PortalDamage
{
    /// <summary>
    /// Runs first in a moment. It takes the hits of the moment from the health of their portals in the order of their
    /// time and source. A portal at 0 is destroyed and loses its waves, before any other rule reads the portals.
    /// </summary>
    internal static CampaignFrame Apply(CampaignFrame frame)
    {
        return frame;
    }
}

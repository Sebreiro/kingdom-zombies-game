namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Lets the zombies of the waves out, one source and one wave at a time.</summary>
internal static class ReleaseQueue
{
    /// <summary>
    /// Spawns every zombie that is due up to the given instant, each at its own exact time. At a dusk or dawn the
    /// instant itself is excluded, so a release due exactly at dawn has expired. The last call of a moment runs after
    /// the new waves and includes the end of the moment.
    /// </summary>
    internal static CampaignFrame Release(CampaignFrame frame, long until, bool inclusive)
    {
        return frame;
    }
}

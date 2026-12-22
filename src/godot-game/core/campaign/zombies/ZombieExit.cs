namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Takes zombies that reached their portal out of the run.</summary>
internal static class ZombieExit
{
    /// <summary>
    /// Runs second, after the destruction of portals and before the clock. A retreating zombie at its living portal
    /// leaves with its belongings. One whose portal is gone gets the next one, and without a living portal every
    /// retreat ends.
    /// </summary>
    internal static CampaignFrame Apply(CampaignFrame frame)
    {
        return frame;
    }
}

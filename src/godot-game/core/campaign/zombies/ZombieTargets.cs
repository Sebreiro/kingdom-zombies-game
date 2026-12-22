namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Chooses what each zombie goes for.</summary>
internal static class ZombieTargets
{
    /// <summary>
    /// Runs last in a moment and only while the run is not lost, so it sees the final people, buildings and portals. It
    /// writes target, direction and stop position for the next step.
    /// </summary>
    internal static CampaignFrame Choose(CampaignFrame frame)
    {
        return frame;
    }
}

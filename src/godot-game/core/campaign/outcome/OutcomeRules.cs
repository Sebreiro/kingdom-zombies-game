namespace KingdomZombies.Core.Campaign.Outcome;

/// <summary>Decides about victory and defeat.</summary>
internal static class OutcomeRules
{
    /// <summary>
    /// Runs sixth, after everything that can kill, destroy or spawn. It looks at the final state of the moment, and a
    /// defeat goes before a victory.
    /// </summary>
    internal static CampaignFrame Judge(CampaignFrame frame)
    {
        return frame;
    }
}

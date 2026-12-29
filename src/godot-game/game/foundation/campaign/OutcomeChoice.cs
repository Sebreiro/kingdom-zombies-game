using KingdomZombies.Foundation.Setup;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Tells what a choice at the end of a run means for the way out of it.</summary>
internal static class OutcomeChoice
{
    /// <summary>
    /// Gets whether the leave question comes first. A victory ends no play, so leaving asks as usual. After a defeat
    /// there is nothing left to lose.
    /// </summary>
    internal static bool AsksFirst(CampaignRequest request, bool defeated)
    {
        return request is CampaignRequest.MainMenu && !defeated;
    }

    /// <summary>Gets where a choice leads, or null when nothing was chosen.</summary>
    internal static ExitTarget? Target(CampaignRequest request)
    {
        return request switch
        {
            CampaignRequest.MainMenu => ExitTarget.Menu,
            CampaignRequest.NewRun => ExitTarget.NewRun,
            CampaignRequest.LoadSave => ExitTarget.Load,
            _ => null,
        };
    }
}

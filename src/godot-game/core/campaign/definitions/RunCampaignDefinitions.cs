namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Holds the validated campaign configuration of one run. Times are milliseconds, distances are subunits, and no value
/// depends on the number of players.
/// </summary>
internal sealed record RunCampaignDefinitions
{
    internal RunCampaignDefinitions(ProgressionSettings progression)
    {
        Progression = progression;
    }

    internal ProgressionSettings Progression { get; }
}

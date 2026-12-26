using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Campaign;

/// <summary>Gives the stage of the campaign. The stage follows from the day and is never stored.</summary>
internal static class CampaignStage
{
    /// <summary>Gets the row of the stage table for a day. Every day after the table belongs to its last row.</summary>
    internal static int Of(RunDefinitions definitions, int day)
    {
        return definitions.Campaign.Progression.StageIndex(day: day);
    }
}

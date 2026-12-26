using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Camp;

/// <summary>One step of the camp: its time, the definitions, the campaign and the memory of the trials.</summary>
internal sealed record CampInterval
{
    /// <summary>Creates a step. Without a memory it gets an empty one, so every trial of the step runs.</summary>
    internal CampInterval(long previous, long now, RunDefinitions definitions, RunCampaign? campaign = null,
            CampTrials? trials = null)
    {
        Previous = previous;
        Now = now;
        Definitions = definitions;
        Campaign = campaign;
        Trials = trials ?? new CampTrials();
    }

    internal long Previous { get; }
    internal long Now { get; }
    internal RunDefinitions Definitions { get; }

    /// <summary>
    /// Gets the campaign at the start of the interval, so a camp duty can read warrior sides and squad orders. Every
    /// interval of a session has one.
    /// </summary>
    internal RunCampaign? Campaign { get; }

    /// <summary>Gets the memory of the trials, which changes no decision.</summary>
    internal CampTrials Trials { get; }
}

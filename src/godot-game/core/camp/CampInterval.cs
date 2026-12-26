using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Camp;

internal sealed record CampInterval
{
    internal CampInterval(long previous, long now, RunDefinitions definitions, RunCampaign? campaign = null)
    {
        Previous = previous;
        Now = now;
        Definitions = definitions;
        Campaign = campaign;
    }

    internal long Previous { get; }
    internal long Now { get; }
    internal RunDefinitions Definitions { get; }

    /// <summary>
    /// Gets the campaign at the start of the interval, so a camp duty can read warrior sides and squad orders. Every
    /// interval of a session has one.
    /// </summary>
    internal RunCampaign? Campaign { get; }
}

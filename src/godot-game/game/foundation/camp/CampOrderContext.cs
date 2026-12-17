using System.Text.Json;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the inputs shared by the line builders of one view.</summary>
internal sealed class CampOrderContext
{
    internal CampOrderContext(FoundationCampCopy copy, FoundationRunReadback readback, JsonElement world,
            CampOrderSite site, string survivor, long generation, CampWindowSubmission? inFlight)
    {
        Copy = copy;
        Readback = readback;
        World = world;
        Site = site;
        Survivor = survivor;
        Generation = generation;
        InFlight = inFlight;
    }

    internal FoundationCampCopy Copy { get; }
    internal FoundationRunReadback Readback { get; }
    internal JsonElement World { get; }
    internal CampOrderSite Site { get; }
    internal string Survivor { get; }
    internal long Generation { get; }
    internal CampWindowSubmission? InFlight { get; }
}

using System.Text.Json;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the inputs shared by one view build.</summary>
internal sealed class CampRosterContext
{
    internal CampRosterContext(FoundationCampCopy copy, CampRosterScope scope, JsonElement world,
            CampWindowOutcome? result, CampWindowSubmission? inFlight)
    {
        Copy = copy;
        Scope = scope;
        World = world;
        Result = result;
        InFlight = inFlight;
    }

    internal FoundationCampCopy Copy { get; }
    internal CampRosterScope Scope { get; }
    internal JsonElement World { get; }
    internal CampWindowOutcome? Result { get; }
    internal CampWindowSubmission? InFlight { get; }
}

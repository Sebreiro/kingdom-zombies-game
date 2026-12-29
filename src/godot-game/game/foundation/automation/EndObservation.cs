using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Why the last session ended, for the frame record: the reason and the version of the host.</summary>
internal sealed record EndObservation
{
    internal EndObservation(SessionRefusal refusal)
    {
        Reason = refusal.Name;
        HostProtocol = refusal.HostProtocol;
        HostRelease = refusal.HostRelease;
    }

    [JsonInclude]
    internal string Reason { get; init; }
    [JsonInclude]
    internal int HostProtocol { get; init; }
    [JsonInclude]
    internal string HostRelease { get; init; }
}

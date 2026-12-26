using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports the newest world message of this computer.</summary>
internal sealed record WireReport
{
    /// <summary>Gets how many parts the message has.</summary>
    [JsonInclude]
    internal int Parts { get; init; }

    /// <summary>Gets how long ago it was installed; the host has age 0.</summary>
    [JsonInclude]
    internal long AgeMilliseconds { get; init; }

    /// <summary>Reads the last message that the host shared or that a guest installed.</summary>
    internal static WireReport Of(FoundationCoordinator? coordinator, long nowMilliseconds)
    {
        if (coordinator is null)
        {
            return new WireReport();
        }

        return coordinator.Session is not null ? new WireReport { Parts = coordinator.Publisher.SharedParts }
                : new WireReport
                {
                    Parts = coordinator.Replica.InstalledParts,
                    AgeMilliseconds = coordinator.Replica.InstalledParts > 0
                            ? nowMilliseconds - coordinator.Replica.InstalledAt : 0,
                };
    }
}

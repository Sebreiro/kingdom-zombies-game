using System.Text.Json.Serialization;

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
}

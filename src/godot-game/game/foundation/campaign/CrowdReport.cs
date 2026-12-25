using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Counts the figures of the last frame.</summary>
internal sealed record CrowdReport
{
    /// <summary>Gets how many figures exist for a character or a body.</summary>
    [JsonInclude]
    internal int Built { get; init; }

    /// <summary>Gets how many of them moved in this frame.</summary>
    [JsonInclude]
    internal int Animated { get; init; }

    /// <summary>Gets how many characters without a figure were near enough to be heard.</summary>
    [JsonInclude]
    internal int Heard { get; init; }

    /// <summary>Gets how many bodies lie still.</summary>
    [JsonInclude]
    internal int Settled { get; init; }

    /// <summary>Gets how many figures wait for reuse.</summary>
    [JsonInclude]
    internal int Pooled { get; init; }

    /// <summary>Gets how many bodies are loaded, whether somebody wears them or not.</summary>
    [JsonInclude]
    internal int Bodies { get; init; }

    /// <summary>
    /// Gets the host time that the figures show. A guest draws a little behind the newest state.
    /// </summary>
    [JsonInclude]
    internal long Elapsed { get; init; }
}

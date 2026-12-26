using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports the body in the sky and its place on the screen.</summary>
internal sealed record SkyReport
{
    /// <summary>Gets sun or moon, or null without one.</summary>
    [JsonInclude]
    internal string? Body { get; init; }

    [JsonInclude]
    internal double X { get; init; }

    [JsonInclude]
    internal double Y { get; init; }
}

using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Counts the campaign effects that are drawn now.</summary>
internal sealed record EffectReport
{
    [JsonInclude]
    internal int Spits { get; init; }

    [JsonInclude]
    internal int Splashes { get; init; }

    [JsonInclude]
    internal int Bursts { get; init; }

    [JsonInclude]
    internal int Stains { get; init; }
}

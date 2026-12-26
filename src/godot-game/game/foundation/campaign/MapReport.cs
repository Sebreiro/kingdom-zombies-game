using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports the maps: whether the large one is open, the explored spans and the drawn markers.</summary>
internal sealed record MapReport
{
    [JsonInclude]
    internal bool Open { get; init; }

    /// <summary>Gets the explored ground as from, to, from, to in subunits.</summary>
    [JsonInclude]
    internal ImmutableArray<double> Explored { get; init; } = [];

    [JsonInclude]
    internal ImmutableArray<MapMarkerReport> Markers { get; init; } = [];
}

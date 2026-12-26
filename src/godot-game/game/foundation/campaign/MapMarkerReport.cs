using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports one drawn marker of the maps.</summary>
internal sealed record MapMarkerReport
{
    [JsonInclude]
    internal string Kind { get; init; } = "";

    [JsonInclude]
    internal string Id { get; init; } = "";

    /// <summary>Gets the true place in subunits, also when the drawn token stands beside it.</summary>
    [JsonInclude]
    internal double X { get; init; }
}

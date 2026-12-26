using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports the victory card and the defeat screen.</summary>
internal sealed record OutcomeReport
{
    [JsonInclude]
    internal bool Card { get; init; }

    [JsonInclude]
    internal bool Screen { get; init; }

    /// <summary>Gets the day that the shown screen names, or null.</summary>
    [JsonInclude]
    internal int? Day { get; init; }

    /// <summary>Gets the causes of the defeat.</summary>
    [JsonInclude]
    internal ImmutableArray<string> Causes { get; init; } = [];

    /// <summary>Gets the day of a victory before the defeat, or null.</summary>
    [JsonInclude]
    internal int? EarlierVictoryDay { get; init; }

    /// <summary>Gets whether this player gets the Continue button.</summary>
    [JsonInclude]
    internal bool MayContinue { get; init; }
}

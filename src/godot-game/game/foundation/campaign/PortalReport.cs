using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Reports one drawn portal. The stones and the rocks come from the drawn nodes and not from the rule, so a view that
/// draws nothing reports nothing.
/// </summary>
internal sealed record PortalReport
{
    [JsonInclude]
    internal string Id { get; init; } = "";

    /// <summary>Gets Intact, Damaged, BadlyDamaged, Destroying or Ruin.</summary>
    [JsonInclude]
    internal string Stage { get; init; } = "";

    /// <summary>Gets how many stones show at the foot.</summary>
    [JsonInclude]
    internal int Debris { get; init; }

    /// <summary>Gets how opaque the fading rocks of a destroyed portal are.</summary>
    [JsonInclude]
    internal double Rocks { get; init; }
}

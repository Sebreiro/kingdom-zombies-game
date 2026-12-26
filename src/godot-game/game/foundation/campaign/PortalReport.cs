using System.Text.Json.Serialization;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Reports one drawn portal.</summary>
internal sealed record PortalReport
{
    [JsonInclude]
    internal string Id { get; init; } = "";

    /// <summary>Gets Intact, Damaged, BadlyDamaged, Destroying or Ruin.</summary>
    [JsonInclude]
    internal string Stage { get; init; } = "";

    /// <summary>Gets how many stones lie at the foot.</summary>
    [JsonInclude]
    internal int Debris { get; init; }

    /// <summary>Gets how opaque the fading rocks of a destroyed portal are.</summary>
    [JsonInclude]
    internal double Rocks { get; init; }
}

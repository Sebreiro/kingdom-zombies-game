namespace KingdomZombies.Core.Combat;

/// <summary>The shove of a player: a kick that takes no health and drives the nearest enemies back.</summary>
internal sealed record ShoveDefinition
{
    internal required decimal Force { get; init; }

    /// <summary>Gets the reach in subunits.</summary>
    internal required decimal Reach { get; init; }
    internal required decimal Stamina { get; init; }

    /// <summary>Gets the milliseconds until the next shove.</summary>
    internal required decimal Interval { get; init; }

    /// <summary>Gets the highest number of enemies that one shove hits.</summary>
    internal required int Targets { get; init; }
}

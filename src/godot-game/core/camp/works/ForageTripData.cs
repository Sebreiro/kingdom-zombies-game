namespace KingdomZombies.Core.Camp.Works;

/// <summary>The saved form of one forage trip.</summary>
internal sealed class ForageTripData
{
    /// <summary>Gets the ID of the survivor that forages.</summary>
    public required string SurvivorId { get; init; }

    /// <summary>Gets the place of the spot on the ground, in world subunits.</summary>
    public required long X { get; init; }

    /// <summary>Gets the daylight time searched at the spot, in milliseconds.</summary>
    public required decimal WorkMilliseconds { get; init; }
}

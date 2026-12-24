namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds what one completed level of a camp building gives. A number that the kind of building does not have is null.
/// </summary>
internal sealed record CampBuildingLevel
{
    /// <summary>Gets the kind as buildings.json writes it, in lower case.</summary>
    internal required string Kind { get; init; }
    internal required int Tier { get; init; }

    /// <summary>Gets the places for the population limit (barracks).</summary>
    internal int? Places { get; init; }

    /// <summary>Gets the most survivors with the job of the building (sawmill, workshop).</summary>
    internal int? Workers { get; init; }
    internal int? WoodStore { get; init; }

    /// <summary>Gets how many finished recipes the building keeps (workshop).</summary>
    internal int? ProductStore { get; init; }
}

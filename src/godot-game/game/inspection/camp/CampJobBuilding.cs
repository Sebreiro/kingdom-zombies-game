namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// One building site of a People sample (<see cref="CampJobSample"/>), also one where nothing stands.
/// </summary>
internal sealed record CampJobBuilding
{
    /// <summary>Gets the kind: barracks, sawmill or workshop.</summary>
    internal required string Kind { get; init; }

    /// <summary>Gets the ID of the site.</summary>
    internal required string Id { get; init; }

    /// <summary>Gets the job of the building, or null for a barracks.</summary>
    internal required string? Job { get; init; }

    /// <summary>Gets the last completed level, or 0 when nothing was built here.</summary>
    internal required int Tier { get; init; }

    /// <summary>Gets whether a first building is paid here and not finished. Its level is still 0.</summary>
    internal required bool Ordered { get; init; }

    internal required bool Standing { get; init; }

    /// <summary>Gets what stops the people of the building, by its word on the wire, or null.</summary>
    internal required string? Waiting { get; init; }

    /// <summary>Gets the places or the workers of the level.</summary>
    internal required int Size { get; init; }

    /// <summary>Gets the wood that the store of the level holds; 0 for a barracks and before level 1.</summary>
    internal required int Wood { get; init; }

    /// <summary>Gets the wood that the store holds at most now: none while the building does not stand.</summary>
    internal int WoodStore => Standing ? Wood : 0;

    /// <summary>Gets the places or the workers of now: none while the building does not stand.</summary>
    internal int Capacity => Standing ? Size : 0;
}

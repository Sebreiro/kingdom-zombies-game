namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// A standing structure or a portal as a blow meets it: where it is, what it is made of and how much it still takes.
/// </summary>
internal sealed record SoundWall
{
    internal required string Id { get; init; }

    /// <summary>Gets the middle in subunits.</summary>
    internal required double X { get; init; }

    /// <summary>Gets the distance from the middle to an outer face in subunits.</summary>
    internal required double HalfWidth { get; init; }

    internal required string Surface { get; init; }

    internal required double Health { get; init; }

    /// <summary>Gets whether it is a portal, which the survivors strike; the zombies strike everything else.</summary>
    internal bool Portal { get; init; }
}

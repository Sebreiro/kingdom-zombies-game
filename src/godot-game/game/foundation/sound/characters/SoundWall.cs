namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>A standing structure as a blow meets it: where it is, what it is made of and how much it still takes.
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
}

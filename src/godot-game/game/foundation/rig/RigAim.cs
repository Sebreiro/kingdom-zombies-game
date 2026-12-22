namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The bow of one rigged actor at one moment: whether the arms hold it up, whether it is in use right now, where it
/// points and how far the string is drawn.
/// </summary>
internal sealed record RigAim
{
    /// <summary>Gets whether the bow is up; a bow that rests hangs in the lowered hand.</summary>
    internal bool Raised { get; init; }

    /// <summary>Gets whether the actor draws, holds or looses now, rather than only lowering the bow later.</summary>
    internal bool Busy { get; init; }

    internal int Facing { get; init; } = 1;

    /// <summary>Gets the elevation from 0 straight down through 0.5 level to 1 straight up.</summary>
    internal double Seek { get; init; } = 0.5;

    internal double Draw { get; init; }
    internal bool Arrow { get; init; }
    internal string Stage { get; init; } = RigNames.BowInactive;
}

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>A guard post: slot, X in subunits, height above the ground in screen pixels and facing.</summary>
internal sealed record CampGuardPost
{
    internal CampGuardPost(string slot, decimal x, int height, int facing)
    {
        Slot = slot;
        X = x;
        Height = height;
        Facing = facing;
    }

    internal string Slot { get; }
    internal decimal X { get; }
    internal int Height { get; }
    internal int Facing { get; }

    /// <summary>Gets the watch platform drawn under a main-building archer, or null for a tower post.</summary>
    internal CampArtPart? Platform { get; init; }
}

using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// A guard post: slot, X in subunits, height above the ground in screen pixels, facing and the firing interval of the
/// post's attack profile.
/// </summary>
internal sealed record CampGuardPost
{
    internal CampGuardPost(string slot, decimal x, int height, int facing, long intervalMilliseconds)
    {
        Slot = slot;
        X = x;
        Height = height;
        Facing = facing;
        IntervalMilliseconds = intervalMilliseconds;
    }

    internal string Slot { get; }
    internal decimal X { get; }
    internal int Height { get; }
    internal int Facing { get; }
    internal long IntervalMilliseconds { get; }

    /// <summary>Gets the height above the ground in world subunits: where the archer's feet stand.</summary>
    internal decimal HeightSubunits => Height * 1000m / FoundationSpectator.PixelsPerUnit;

    /// <summary>Gets the height above the ground in world subunits where the archer's arrow starts.</summary>
    internal decimal ReleaseSubunits => HeightSubunits + (decimal)RigNames.ReleaseHeightSubunits;

    /// <summary>Gets the watch platform drawn under a main-building archer, or null for a tower post.</summary>
    internal CampArtPart? Platform { get; init; }
}

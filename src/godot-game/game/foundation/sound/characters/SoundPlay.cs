using KingdomZombies.Foundation.Sound.Library;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>One sound that starts now: a variant with its volume and pitch, and where it comes from.</summary>
internal sealed record SoundPlay
{
    internal required string Cue { get; init; }
    internal required SoundSample Sample { get; init; }

    /// <summary>Gets the ID of the actor, corpse or arrow that makes the sound.</summary>
    internal required string Source { get; init; }

    /// <summary>Gets whether the sound moves with the living actor of that ID; else it stays at its place.</summary>
    internal required bool Follows { get; init; }

    /// <summary>Gets the place where the sound starts, in world subunits.</summary>
    internal required (double x, double y) At { get; init; }

    /// <summary>Gets whether the local survivor makes the sound: it then plays in the middle at full volume.
    /// </summary>
    internal required bool Own { get; init; }

    /// <summary>Gets the linear volume without the distance.</summary>
    internal required double Level { get; init; }

    /// <summary>Gets the share of the hearing distance the sound covers.</summary>
    internal required double Reach { get; init; }

    internal required double Pitch { get; init; }

    /// <summary>Gets the seconds of the sample to leave out at its start.</summary>
    internal required double Skip { get; init; }

    internal required int Rank { get; init; }

    /// <summary>Gets the name that stops the sound before its end, if it has one.</summary>
    internal string? Tag { get; init; }
}

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>One sound a character asked for, with the moment it is due.</summary>
internal sealed record SoundNote
{
    internal required string Cue { get; init; }
    internal required string Source { get; init; }

    /// <summary>Gets whether the sound belongs to a living actor: it is dropped when that actor is gone.</summary>
    internal required bool Follows { get; init; }

    internal required (double x, double y) At { get; init; }
    internal required bool Own { get; init; }

    /// <summary>Gets the time in milliseconds on the clock of <see cref="SoundScene.Now"/>.</summary>
    internal required double Due { get; init; }

    internal required double Gain { get; init; }
    internal required double Skip { get; init; }
    internal string? Tag { get; init; }

    /// <summary>Gets the number of a work sound in its work, which chooses the variant (<see cref="SoundTurn"/>); null
    /// chooses it by chance.</summary>
    internal long? Turn { get; init; }
}

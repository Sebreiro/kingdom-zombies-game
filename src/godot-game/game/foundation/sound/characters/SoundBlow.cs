namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>One blow of a melee strike: the hand, what it holds and when it lands.</summary>
internal sealed record SoundBlow
{
    internal required bool Right { get; init; }

    /// <summary>Gets what strikes: fist, knife, club, machete or bat.</summary>
    internal required string Weapon { get; init; }

    /// <summary>Gets whether it is the heavy blow of a player.</summary>
    internal bool Heavy { get; init; }

    /// <summary>Gets the milliseconds from the start of the strike to the drawn contact.</summary>
    internal required double Contact { get; init; }
}

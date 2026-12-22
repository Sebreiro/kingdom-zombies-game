namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>One blow of a melee strike: the hand, what it holds and when it lands.</summary>
internal sealed record SoundBlow
{
    internal required bool Right { get; init; }

    /// <summary>Gets what strikes: fist, knife, club, machete or bat.</summary>
    internal required string Weapon { get; init; }

    /// <summary>Gets the moment of the contact as a share of the attack interval.</summary>
    internal required double Contact { get; init; }
}

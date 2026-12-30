namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>When one melee attack of a character begins and when the rules let it land.</summary>
internal readonly record struct SoundLanding
{
    /// <summary>Gets the run time of the beginning, from which the contacts of the blows count.</summary>
    internal required double Start { get; init; }

    /// <summary>Gets the run time at which it takes health: at once for a strike of a person, else after the wind-up.
    /// </summary>
    internal required double At { get; init; }

    /// <summary>Gets whether it is the heavy blow of a player.</summary>
    internal required bool Heavy { get; init; }
}

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// One hit, as the effects need it. Places are pixels of the world layer, in which one unit has 16 pixels and a greater
/// Y is lower.
/// </summary>
internal sealed record FightImpact
{
    /// <summary>Gets the game time in milliseconds at which the drawn blow touches the body.</summary>
    internal required double At { get; init; }

    /// <summary>Gets the place on the body that the blow hits.</summary>
    internal required double X { get; init; }
    internal required double Y { get; init; }

    /// <summary>Gets the Y of the ground below that place.</summary>
    internal required double Ground { get; init; }

    /// <summary>
    /// Gets the direction in which the blow travels. Its length does not matter, and without one the blood goes to
    /// both sides.
    /// </summary>
    internal required (double x, double y) Way { get; init; }

    internal required FightBlood Blood { get; init; }

    /// <summary>Gets the health that the blow took. Without a loss nobody bleeds.</summary>
    internal required double Damage { get; init; }

    internal FightForce Force { get; init; }
    internal FightWear Wear { get; init; }

    /// <summary>
    /// Gets how far the own survivor is, in units. Somebody who only watches gives the distance to the middle of the
    /// view.
    /// </summary>
    internal required double Distance { get; init; }

    /// <summary>Gets the ID of the body that was hit, or null when nothing of it is to be stained or held.</summary>
    internal string? Victim { get; init; }

    /// <summary>Gets the ID of the attacker, or null when it is not to be held.</summary>
    internal string? Attacker { get; init; }

    /// <summary>
    /// Gets the item ID of the weapon that hit, or the name of the hand of a fist (<see cref="StainMemory.Fist"/>), or
    /// null for an arrow, a spit or a kick.
    /// </summary>
    internal string? Weapon { get; init; }
}

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// One hit of the public state that has to show, with what the machine could find out about it. Its place on the body
/// comes from the figure when the blow lands.
/// </summary>
internal sealed record FightHit
{
    /// <summary>Gets the ID of the character that was hit; its body keeps this name.</summary>
    internal required string Victim { get; init; }

    /// <summary>Gets the run time at which the drawn blow touches the body.</summary>
    internal required double Contact { get; init; }

    /// <summary>Gets how it hit, as the public hit names it.</summary>
    internal required string Kind { get; init; }

    /// <summary>
    /// Gets the side from which it came, -1 for the left and 1 for the right, or 0 when nobody knows.
    /// </summary>
    internal required int Side { get; init; }

    internal required FightForce Force { get; init; }
    internal required FightPlace Place { get; init; }
    internal bool Heavy { get; init; }

    /// <summary>Gets how many hits this one stands for: the state tells the details of the last one only.</summary>
    internal int Count { get; init; } = 1;

    /// <summary>Gets the blow, or null when its attacker is not there or when an arrow or a spit hit.</summary>
    internal FightBlow? Blow { get; init; }

    /// <summary>
    /// Gets where an arrow or a spit struck, in the places of the state, and how it flew, to the right and up.
    /// </summary>
    internal ((double x, double y) at, (double x, double y) way)? Shot { get; init; }
}

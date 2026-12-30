namespace KingdomZombies.Foundation.World;

/// <summary>
/// The way of a body that a blow pushes, in subunits. It begins where the drawn body was at the blow.
/// </summary>
internal sealed record PushWay
{
    internal PushWay(int number, double at, double start)
    {
        Number = number;
        At = at;
        Start = start;
    }

    /// <summary>Gets the number of the hit.</summary>
    internal int Number { get; }

    /// <summary>Gets the run time in milliseconds from which the push counts.</summary>
    internal double At { get; }

    /// <summary>Gets how far the drawn body was from its new place at the blow, below zero on its left.</summary>
    internal double Start { get; }

    /// <summary>Gets how far it was in the last frame.</summary>
    internal double Last { get; init; }
}

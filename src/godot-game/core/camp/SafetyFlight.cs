namespace KingdomZombies.Core.Camp;

/// <summary>A flight direction (−1 or +1) and its whole-subunit destination.</summary>
internal sealed record SafetyFlight
{
    /// <summary>Creates a flight.</summary>
    internal SafetyFlight(int direction, decimal destination)
    {
        Direction = direction;
        Destination = destination;
    }

    /// <summary>Gets the walking direction.</summary>
    internal int Direction { get; }

    /// <summary>Gets the whole-subunit destination.</summary>
    internal decimal Destination { get; }
}

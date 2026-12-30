namespace KingdomZombies.Inspection.Fight;

/// <summary>What the blow of a situation does. The times are milliseconds.</summary>
internal sealed record FightOutcome
{
    /// <summary>Gets the kind of the hit in the public state.</summary>
    internal string Kind { get; init; } = "punch";

    /// <summary>Gets the damage before any armor.</summary>
    internal double Damage { get; init; }

    /// <summary>Gets how long the striker waits for its next blow.</summary>
    internal int Interval { get; init; }

    /// <summary>Gets the time from the beginning of the blow to its landing.</summary>
    internal int WindUp { get; init; }

    /// <summary>Gets <c>none</c>, <c>stagger</c> or <c>down</c>.</summary>
    internal string Effect { get; init; } = "none";

    /// <summary>Gets the push in tenths of a unit.</summary>
    internal int Push { get; init; }

    /// <summary>Gets how long the target is down, with its rise.</summary>
    internal int Down { get; init; }
}

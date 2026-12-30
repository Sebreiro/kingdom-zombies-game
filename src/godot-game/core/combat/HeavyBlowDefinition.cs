namespace KingdomZombies.Core.Combat;

/// <summary>What a heavy blow of a player has and costs, compared with the normal blow of the same hand.</summary>
internal sealed record HeavyBlowDefinition
{
    internal required decimal ForceFactor { get; init; }
    internal required decimal DamageFactor { get; init; }
    internal required decimal StaminaFactor { get; init; }
    internal required decimal IntervalFactor { get; init; }

    /// <summary>Gets the milliseconds from the start of the blow until it lands.</summary>
    internal required decimal WindUp { get; init; }
}

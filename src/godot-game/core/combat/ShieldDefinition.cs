namespace KingdomZombies.Core.Combat;

/// <summary>What it costs a character to stop an arrow or a spit with a shield, and when a character without a player
/// raises it.</summary>
internal sealed record ShieldDefinition
{
    internal ShieldDefinition(decimal stamina, decimal wear, decimal raiseRange)
    {
        Stamina = stamina;
        Wear = wear;
        RaiseRange = raiseRange;
    }

    /// <summary>Gets the stamina of the carrier that each stopped arrow or spit costs.</summary>
    internal decimal Stamina { get; }

    /// <summary>Gets the durability that the shield loses for each stopped arrow or spit.</summary>
    internal decimal Wear { get; }

    /// <summary>
    /// Gets the distance to an enemy, in subunits, within which a character without a player holds a usable shield up.
    /// </summary>
    internal decimal RaiseRange { get; }
}

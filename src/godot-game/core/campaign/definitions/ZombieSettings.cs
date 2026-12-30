using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>The DT-12 archetypes in weight order with the values all zombies share.</summary>
internal sealed record ZombieSettings
{
    internal ZombieSettings(ImmutableArray<string> order, ImmutableDictionary<string, ArchetypeSettings> archetypes,
            decimal stamina, decimal staminaPerSecond, decimal staminaDelay, decimal unarmedStamina,
            long unarmedReach, long threatRange, SpitSettings spit)
    {
        Order = order;
        Archetypes = archetypes;
        Stamina = stamina;
        StaminaPerSecond = staminaPerSecond;
        StaminaDelay = staminaDelay;
        UnarmedStamina = unarmedStamina;
        UnarmedReach = unarmedReach;
        ThreatRange = threatRange;
        Spit = spit;
        Fists = archetypes.ToImmutableDictionary(keySelector: row => row.Key, elementSelector: row =>
                new AttackDefinition(damage: row.Value.UnarmedDamage, interval: row.Value.UnarmedInterval,
                        reach: unarmedReach, stamina: unarmedStamina, force: row.Value.UnarmedForce),
                keyComparer: StringComparer.Ordinal);
    }

    internal ImmutableArray<string> Order { get; }
    internal ImmutableDictionary<string, ArchetypeSettings> Archetypes { get; }
    internal decimal Stamina { get; }
    internal decimal StaminaPerSecond { get; }

    /// <summary>Milliseconds.</summary>
    internal decimal StaminaDelay { get; }
    internal decimal UnarmedStamina { get; }

    /// <summary>Subunits.</summary>
    internal long UnarmedReach { get; }

    /// <summary>Subunits to a survivor or an exposed tower that a zombie turns to.</summary>
    internal long ThreatRange { get; }
    internal SpitSettings Spit { get; }

    /// <summary>The unarmed attack of each archetype.</summary>
    internal ImmutableDictionary<string, AttackDefinition> Fists { get; }
}

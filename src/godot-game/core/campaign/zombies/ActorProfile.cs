using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// Gives the numbers that differ between bodies. A hostile row with an archetype role has the values of its DT-12 row.
/// Every other row has the values of the survivor and combat tables, also one that only claims an archetype role.
/// </summary>
internal readonly record struct ActorProfile
{
    internal ActorProfile(decimal maximumHealth, decimal walkSpeed, decimal sprintSpeed, decimal maximumStamina,
            decimal staminaPerSecond, decimal staminaDelay, AttackDefinition fists, decimal weaponFactor)
    {
        MaximumHealth = maximumHealth;
        WalkSpeed = walkSpeed;
        SprintSpeed = sprintSpeed;
        MaximumStamina = maximumStamina;
        StaminaPerSecond = staminaPerSecond;
        StaminaDelay = staminaDelay;
        Fists = fists;
        WeaponFactor = weaponFactor;
    }

    internal decimal MaximumHealth { get; }

    /// <summary>Units per second, which equals subunits per millisecond.</summary>
    internal decimal WalkSpeed { get; }

    /// <summary>Units per second. A zombie never sprints, so its value is its walking speed.</summary>
    internal decimal SprintSpeed { get; }

    internal decimal MaximumStamina { get; }
    internal decimal StaminaPerSecond { get; }

    /// <summary>Milliseconds after the last spend.</summary>
    internal decimal StaminaDelay { get; }

    internal AttackDefinition Fists { get; }

    /// <summary>
    /// The factor on the damage of a held weapon or its arrow and on the force of a held weapon. Fists do not use it.
    /// </summary>
    internal decimal WeaponFactor { get; }

    internal static ActorProfile Of(RunDefinitions definitions, RunSurvivor survivor)
    {
        ZombieSettings zombies = definitions.Campaign.Zombies;
        if (survivor.Hostile && zombies.Archetypes.TryGetValue(key: survivor.Role,
                value: out ArchetypeSettings? archetype))
        {
            return new ActorProfile(maximumHealth: archetype.Health, walkSpeed: archetype.WalkSpeed,
                    sprintSpeed: archetype.WalkSpeed, maximumStamina: zombies.Stamina,
                    staminaPerSecond: zombies.StaminaPerSecond, staminaDelay: zombies.StaminaDelay,
                    fists: zombies.Fists[archetype.Id], weaponFactor: archetype.WeaponFactor);
        }

        LocomotionSettings locomotion = definitions.Locomotion;
        VitalsSettings vitals = definitions.Vitals;
        return new ActorProfile(maximumHealth: definitions.MaximumHealth, walkSpeed: locomotion.WalkSpeed,
                sprintSpeed: locomotion.SprintSpeed, maximumStamina: definitions.MaximumStamina,
                staminaPerSecond: vitals.StaminaPerSecond, staminaDelay: vitals.StaminaDelay,
                fists: definitions.Combat.Fists, weaponFactor: 1);
    }

    /// <summary>Gets the weight of a body: that of its DT-12 row, or the common one of the combat table.</summary>
    internal static decimal WeightOf(RunDefinitions definitions, RunSurvivor survivor)
    {
        return survivor.Hostile && definitions.Campaign.Zombies.Archetypes.TryGetValue(key: survivor.Role,
                value: out ArchetypeSettings? archetype) ? archetype.Weight
                : definitions.Combat.Impact.SurvivorWeight;
    }

    /// <summary>
    /// Gets how long a body winds up a melee blow, in milliseconds. A body without a DT-12 row needs no time.
    /// </summary>
    internal static decimal WindUpOf(RunDefinitions definitions, RunSurvivor survivor)
    {
        return survivor.Hostile && definitions.Campaign.Zombies.Archetypes.TryGetValue(key: survivor.Role,
                value: out ArchetypeSettings? archetype) ? archetype.WindUp : 0;
    }

    /// <summary>
    /// Gets the highest health a restored row can have. For a zombie this is the highest value a table can hold and not
    /// the value of the present table: a changed table must never refuse a saved run.
    /// </summary>
    internal static decimal HealthLimit(RunDefinitions definitions, RunSurvivor survivor)
    {
        return Archetype(definitions: definitions, survivor: survivor) ? ZombieReader.MaximumHealth
                : definitions.MaximumHealth;
    }

    /// <summary>Gets the highest stamina a restored row can have, by the same rule as the health.</summary>
    internal static decimal StaminaLimit(RunDefinitions definitions, RunSurvivor survivor)
    {
        return Archetype(definitions: definitions, survivor: survivor) ? CampaignFields.MaximumCount
                : definitions.MaximumStamina;
    }

    private static bool Archetype(RunDefinitions definitions, RunSurvivor survivor)
    {
        return survivor.Hostile && definitions.Campaign.Zombies.Archetypes.ContainsKey(key: survivor.Role);
    }
}

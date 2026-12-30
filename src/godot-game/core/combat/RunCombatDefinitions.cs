using System.Collections.Immutable;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// Contains the validated rules for attacks, arrows, the impact of blows, wearable protection and shields.
/// </summary>
internal sealed class RunCombatDefinitions
{
    /// <summary>The highest damage of one hit that a table can give and a restored run can hold.</summary>
    internal const int MaximumDamage = 10000;

    internal RunCombatDefinitions(AttackDefinition fists, ImmutableDictionary<string, AttackDefinition> weapons,
            ImmutableDictionary<string, ArmorDefinition> armorByItem,
            ImmutableDictionary<string, ShieldDefinition> shieldByItem, ProjectileDefinition arrow,
            BowDrawDefinition draw, ImpactDefinition impact, decimal armorCap, decimal meleeWear, decimal bowWear,
            int structureContacts, int survivorContacts)
    {
        Fists = fists;
        Weapons = weapons;
        ArmorByItem = armorByItem;
        ShieldByItem = shieldByItem;
        Arrow = arrow;
        Draw = draw;
        Impact = impact;
        ArmorCap = armorCap;
        MeleeWear = meleeWear;
        BowWear = bowWear;
        StructureContacts = structureContacts;
        SurvivorContacts = survivorContacts;
    }

    internal AttackDefinition Fists { get; }
    internal ImmutableDictionary<string, AttackDefinition> Weapons { get; }
    internal ImmutableDictionary<string, ArmorDefinition> ArmorByItem { get; }

    /// <summary>Gets the rules of each shield by its item definition; an item without a row is no shield.</summary>
    internal ImmutableDictionary<string, ShieldDefinition> ShieldByItem { get; }

    internal ProjectileDefinition Arrow { get; }

    /// <summary>Gets the rules for drawing a bow.</summary>
    internal BowDrawDefinition Draw { get; }

    /// <summary>Gets the rules for what a blow does to the stance of a body.</summary>
    internal ImpactDefinition Impact { get; }

    internal decimal ArmorCap { get; }
    internal decimal MeleeWear { get; }
    internal decimal BowWear { get; }

    /// <summary>Gets the highest number of zombies that can strike one structure at the same time.</summary>
    internal int StructureContacts { get; }

    /// <summary>Gets the highest number of zombies that can strike one person at the same time.</summary>
    internal int SurvivorContacts { get; }
}

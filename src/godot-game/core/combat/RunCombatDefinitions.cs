using System.Collections.Immutable;

namespace KingdomZombies.Core.Combat;

/// <summary>Contains the validated rules for attacks, arrows and wearable protection.</summary>
internal sealed class RunCombatDefinitions
{
    internal RunCombatDefinitions(AttackDefinition fists, ImmutableDictionary<string, AttackDefinition> weapons,
            ImmutableDictionary<string, ArmorDefinition> armorByItem, ProjectileDefinition arrow,
            BowDrawDefinition draw, decimal armorCap, decimal meleeWear, decimal bowWear)
    {
        Fists = fists;
        Weapons = weapons;
        ArmorByItem = armorByItem;
        Arrow = arrow;
        Draw = draw;
        ArmorCap = armorCap;
        MeleeWear = meleeWear;
        BowWear = bowWear;
    }

    internal AttackDefinition Fists { get; }
    internal ImmutableDictionary<string, AttackDefinition> Weapons { get; }
    internal ImmutableDictionary<string, ArmorDefinition> ArmorByItem { get; }
    internal ProjectileDefinition Arrow { get; }

    /// <summary>Gets the rules for drawing a bow.</summary>
    internal BowDrawDefinition Draw { get; }

    internal decimal ArmorCap { get; }
    internal decimal MeleeWear { get; }
    internal decimal BowWear { get; }
}

using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Combat;

/// <summary>The blow of one hand in a melee attack.</summary>
internal sealed class Strike
{
    internal Strike(AttackDefinition rule, decimal factor, InventoryItem? item)
    {
        Rule = rule;
        Damage = rule.Damage * factor;
        Force = rule.Force * factor;
        Item = item;
    }

    internal AttackDefinition Rule { get; }

    /// <summary>The raw damage: a held weapon acts with the factor of the body, fists do not.</summary>
    internal decimal Damage { get; }

    /// <summary>The force, with the same factor.</summary>
    internal decimal Force { get; }

    internal InventoryItem? Item { get; }

    /// <summary>Gets whether it is the heavy blow of a player.</summary>
    internal bool Heavy { get; }

    /// <summary>Gets the heavy blow of the same hand, with the damage and the force of the rule.</summary>
    internal Strike Heavier(HeavyBlowDefinition heavy)
    {
        return new Strike(normal: this, heavy: heavy);
    }

    private Strike(Strike normal, HeavyBlowDefinition heavy)
    {
        Rule = normal.Rule;
        Damage = normal.Damage * heavy.DamageFactor;
        Force = normal.Force * heavy.ForceFactor;
        Item = normal.Item;
        Heavy = true;
    }
}

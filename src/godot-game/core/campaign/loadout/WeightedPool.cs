using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Campaign.Loadout;

/// <summary>Items with weights of any sum. A roll below the sum falls on one item.</summary>
internal sealed record WeightedPool
{
    internal WeightedPool(IEnumerable<(string id, int weight)> entries)
    {
        _entries = [.. entries];
        Sum = _entries.Sum(selector: entry => entry.weight);
    }

    internal int Sum { get; }

    /// <summary>The second weapon: every weapon with a reach fits one hand; a bow has none.</summary>
    internal static WeightedPool Melee(RunDefinitions definitions, QualitySettings quality)
    {
        return Weapons(definitions: definitions, quality: quality, accepts: attack => attack.Reach is not null);
    }

    /// <summary>The spare weapon: all weapons, but not fists, which are no item.</summary>
    internal static WeightedPool AnyWeapon(RunDefinitions definitions, QualitySettings quality)
    {
        return Weapons(definitions: definitions, quality: quality, accepts: _ => true);
    }

    internal static WeightedPool Of(LootRoll roll)
    {
        return new WeightedPool(entries: roll.Items.Zip(second: roll.Weights));
    }

    /// <summary>Gets the item a roll falls on, or null when no item has a weight.</summary>
    internal string? Pick(int roll)
    {
        int above = 0;
        foreach ((string id, int weight) in _entries)
        {
            above += weight;
            if (roll < above)
            {
                return id;
            }
        }

        return null;
    }

    private readonly ImmutableArray<(string id, int weight)> _entries;

    private static WeightedPool Weapons(RunDefinitions definitions, QualitySettings quality,
            Func<AttackDefinition, bool> accepts)
    {
        return new WeightedPool(entries: definitions.Campaign.Loot.WeaponPool.Zip(
                second: quality.WeaponWeights.Weights).Where(predicate: entry => definitions.Combat.Weapons
                        .TryGetValue(key: entry.First, value: out AttackDefinition? attack) && accepts(arg: attack)));
    }
}

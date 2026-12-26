using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Campaign.Loadout;

/// <summary>
/// The rolled numbers of one zombie, one for each <see cref="RollKind"/>. All of them are always drawn, so no result
/// changes the place of a later roll.
/// </summary>
internal sealed class LoadoutRolls
{
    internal LoadoutRolls(ImmutableArray<int> values)
    {
        _values = values;
    }

    internal int this[RollKind kind] => _values[(int)kind];

    internal static LoadoutRolls Draw(RunDefinitions definitions, QualitySettings quality, ReplayRandom random)
    {
        ImmutableArray<int>.Builder values = ImmutableArray.CreateBuilder<int>(initialCapacity: _kinds.Length);
        foreach (RollKind kind in _kinds)
        {
            (int lowest, int highest) = Range(definitions: definitions, quality: quality, kind: kind);
            values.Add(item: lowest + SpawnRandom.Below(random: random, limit: highest - lowest + 1));
        }

        return new LoadoutRolls(values: values.MoveToImmutable());
    }

    private static readonly ImmutableArray<RollKind> _kinds = [.. Enum.GetValues<RollKind>()];

    private readonly ImmutableArray<int> _values;

    /// <summary>The lowest and highest number of a roll. A kind without an own range is a chance or a share.</summary>
    private static (int lowest, int highest) Range(RunDefinitions definitions, QualitySettings quality,
            RollKind kind)
    {
        ZombieLootSettings loot = definitions.Campaign.Loot;
        return kind switch
        {
            RollKind.Money => quality.Money,
            RollKind.ArcherArrows => loot.ArcherArrows,
            RollKind.BowArrows => loot.BowArrows,
            RollKind.WeaponCondition or RollKind.BodyArmorCondition or RollKind.HelmetCondition
                    or RollKind.SecondWeaponCondition or RollKind.SpareWeaponCondition
                    or RollKind.SpareArmorCondition => (quality.MinimumConditionPercent, WeightTable.Total),
            RollKind.SecondWeaponPick => Entries(pool: WeightedPool.Melee(definitions: definitions,
                    quality: quality)),
            RollKind.SpareWeaponPick => Entries(pool: WeightedPool.AnyWeapon(definitions: definitions,
                    quality: quality)),
            RollKind.FoodPick => Entries(pool: WeightedPool.Of(roll: loot.Optional["food"])),
            RollKind.FoodAmount => Amount(roll: loot.Optional["food"]),
            RollKind.ExtraArrowsAmount => Amount(roll: loot.Optional["arrows"]),
            _ => (0, WeightTable.Total - 1),
        };
    }

    /// <summary>A pool without any weight still uses its draw.</summary>
    private static (int lowest, int highest) Entries(WeightedPool pool)
    {
        return (0, Math.Max(val1: pool.Sum, val2: 1) - 1);
    }

    private static (int lowest, int highest) Amount(LootRoll roll)
    {
        return (roll.Lowest, roll.Highest);
    }
}

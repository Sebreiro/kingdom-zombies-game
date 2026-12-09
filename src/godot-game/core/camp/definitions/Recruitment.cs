using System;
using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The recruit price and the fireside capacity authority for each completed main tier.</summary>
internal sealed record Recruitment
{
    internal Recruitment(int price, ImmutableArray<int> firesideCapByMainTier)
    {
        Price = price;
        FiresideCapByMainTier = firesideCapByMainTier;
    }

    internal int Price { get; }
    internal ImmutableArray<int> FiresideCapByMainTier { get; }

    internal int FiresideCapacity(int completedMainTier)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: completedMainTier, other: 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value: completedMainTier,
                other: FiresideCapByMainTier.Length);
        return FiresideCapByMainTier[completedMainTier - 1];
    }
}

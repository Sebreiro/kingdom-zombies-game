using System;
using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The recruit price and the default places of the main building for each completed main tier.</summary>
internal sealed record Recruitment
{
    internal Recruitment(int price, ImmutableArray<int> placesByMainTier)
    {
        Price = price;
        PlacesByMainTier = placesByMainTier;
    }

    internal int Price { get; }
    internal ImmutableArray<int> PlacesByMainTier { get; }

    internal int Places(int completedMainTier)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(value: completedMainTier, other: 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value: completedMainTier,
                other: PlacesByMainTier.Length);
        return PlacesByMainTier[completedMainTier - 1];
    }
}

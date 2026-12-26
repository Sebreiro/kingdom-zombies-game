using System.Collections.Immutable;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>One optional DT-13 roll: its chance, its amount and the items it can give.</summary>
internal sealed record LootRoll
{
    internal LootRoll(string id, int percent, int lowest, int highest, ImmutableArray<string> items,
            ImmutableArray<int> weights)
    {
        Id = id;
        Percent = percent;
        Lowest = lowest;
        Highest = highest;
        Items = items;
        Weights = weights;
    }

    internal string Id { get; }
    internal int Percent { get; }
    internal int Lowest { get; }
    internal int Highest { get; }

    /// <summary>In table order; a spare weapon or armor lists its whole pool without fists.</summary>
    internal ImmutableArray<string> Items { get; }

    /// <summary>One weight for each item, or empty when the table has none.</summary>
    internal ImmutableArray<int> Weights { get; }
}

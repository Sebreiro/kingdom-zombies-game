using System.Collections.Immutable;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// The DT-13 belongings: qualities by ID, item pools in weight order, guaranteed amounts and optional rolls by ID.
/// </summary>
internal sealed record ZombieLootSettings
{
    internal ZombieLootSettings(ImmutableDictionary<string, QualitySettings> qualities, string moneyItem,
            string trousersItem, string arrowsItem, string bowItem, string helmetItem,
            ImmutableArray<string> weaponPool, ImmutableArray<string> armorPool, ImmutableArray<string> foodPool,
            (int lowest, int highest) archerArrows, (int lowest, int highest) bowArrows, int handArrows,
            ImmutableDictionary<string, LootRoll> optional, ImmutableArray<string> backpacks)
    {
        Qualities = qualities;
        MoneyItem = moneyItem;
        TrousersItem = trousersItem;
        ArrowsItem = arrowsItem;
        BowItem = bowItem;
        HelmetItem = helmetItem;
        WeaponPool = weaponPool;
        ArmorPool = armorPool;
        FoodPool = foodPool;
        ArcherArrows = archerArrows;
        BowArrows = bowArrows;
        HandArrows = handArrows;
        Optional = optional;
        Backpacks = backpacks;
    }

    internal ImmutableDictionary<string, QualitySettings> Qualities { get; }
    internal string MoneyItem { get; }
    internal string TrousersItem { get; }
    internal string ArrowsItem { get; }
    internal string BowItem { get; }
    internal string HelmetItem { get; }

    /// <summary>The word fists is the one entry that is no item.</summary>
    internal ImmutableArray<string> WeaponPool { get; }

    /// <summary>Improvised armor, then plated armor.</summary>
    internal ImmutableArray<string> ArmorPool { get; }
    internal ImmutableArray<string> FoodPool { get; }
    internal (int lowest, int highest) ArcherArrows { get; }

    /// <summary>The arrows of a bow user that is no archer.</summary>
    internal (int lowest, int highest) BowArrows { get; }

    /// <summary>The most arrows one hand holds.</summary>
    internal int HandArrows { get; }
    internal ImmutableDictionary<string, LootRoll> Optional { get; }

    /// <summary>The small pack, then the field pack.</summary>
    internal ImmutableArray<string> Backpacks { get; }
}

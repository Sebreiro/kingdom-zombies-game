namespace KingdomZombies.Core.Content;

internal sealed record InventorySettings
{
    internal InventorySettings(GridSize stashGrid, int maximumContainerLevels, int quickSlotCount,
            int localUnits, int stashUnits, decimal lootEmptyDelay = 180000)
    {
        StashGrid = stashGrid;
        MaximumContainerLevels = maximumContainerLevels;
        QuickSlotCount = quickSlotCount;
        LocalUnits = localUnits;
        StashUnits = stashUnits;
        LootEmptyDelay = lootEmptyDelay;
    }

    internal GridSize StashGrid { get; }
    internal int MaximumContainerLevels { get; }
    internal int QuickSlotCount { get; }
    internal int LocalUnits { get; }
    internal int StashUnits { get; }
    internal decimal LootEmptyDelay { get; }
}

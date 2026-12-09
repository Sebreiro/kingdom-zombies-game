using System;
using System.Collections.Immutable;

namespace KingdomZombies.Core.Inventory;

internal sealed class ItemPath
{
    internal ItemPath(ImmutableArray<RunInventory.Item> items)
    {
        Items = items;
    }

    internal ImmutableArray<RunInventory.Item> Items { get; }
    internal RunInventory.Item Item => Items[0];
    internal InventoryLocation Root => Items[^1].Location;

    internal bool IsCarriedBy(string survivorId)
    {
        return Root is RunInventory.Equipment equipment
                && StringComparer.Ordinal.Equals(x: equipment.SurvivorId, y: survivorId);
    }
}

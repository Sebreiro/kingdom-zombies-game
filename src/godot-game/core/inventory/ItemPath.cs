using System;
using System.Collections.Immutable;

namespace KingdomZombies.Core.Inventory;

internal sealed class ItemPath
{
    internal ItemPath(ImmutableArray<InventoryItem> items)
    {
        Items = items;
    }

    internal ImmutableArray<InventoryItem> Items { get; }
    internal InventoryItem Item => Items[0];
    internal InventoryLocation Root => Items[^1].Location;

    internal bool IsCarriedBy(string survivorId)
    {
        return Root is Equipment equipment
                && StringComparer.Ordinal.Equals(x: equipment.SurvivorId, y: survivorId);
    }
}

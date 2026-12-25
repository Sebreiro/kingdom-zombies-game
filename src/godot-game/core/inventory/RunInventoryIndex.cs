using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Finds the items of one <see cref="RunInventory"/> without a walk over all of them. Many rules ask for the things of
/// each survivor in every step, so the cost of a walk would grow with the people and with their items together.
/// <para>
/// The items never change, so an index never gets old: each inventory makes its own one and never hands it on. Each
/// part is built when it is asked for the first time. Two threads that ask at once may both build a part. Both parts
/// are complete and equal, and a part is visible only when it is complete.
/// </para>
/// </summary>
internal sealed class RunInventoryIndex
{
    internal RunInventoryIndex(ImmutableArray<InventoryItem> items)
    {
        _items = items;
    }

    /// <summary>Gets the first item with this id, or null.</summary>
    internal InventoryItem? Find(long itemId)
    {
        return (_byId ??= ById(items: _items)).GetValueOrDefault(key: itemId);
    }

    /// <summary>Gets the first item in this slot, or null.</summary>
    internal InventoryItem? At(Equipment slot)
    {
        return (_worn ??= Worn(items: _items)).GetValueOrDefault(key: slot);
    }

    /// <summary>Lists what the survivor carries at any depth, in the order of the inventory.</summary>
    internal ImmutableArray<InventoryItem> CarriedBy(string survivorId)
    {
        return (_carried ??= Carried(items: _items)).TryGetValue(key: survivorId,
                value: out ImmutableArray<InventoryItem> carried) ? carried : [];
    }

    private readonly ImmutableArray<InventoryItem> _items;
    private volatile Dictionary<long, InventoryItem>? _byId;
    private volatile Dictionary<Equipment, InventoryItem>? _worn;
    private volatile Dictionary<string, ImmutableArray<InventoryItem>>? _carried;

    private static Dictionary<long, InventoryItem> ById(ImmutableArray<InventoryItem> items)
    {
        var byId = new Dictionary<long, InventoryItem>(capacity: items.Length);
        foreach (InventoryItem item in items)
        {
            _ = byId.TryAdd(key: item.Id, value: item);
        }

        return byId;
    }

    private static Dictionary<Equipment, InventoryItem> Worn(ImmutableArray<InventoryItem> items)
    {
        var worn = new Dictionary<Equipment, InventoryItem>();
        foreach (InventoryItem item in items)
        {
            if (item.Location is Equipment slot)
            {
                _ = worn.TryAdd(key: slot, value: item);
            }
        }

        return worn;
    }

    /// <summary>Sorts the items by the survivor that carries them. Two items with one id are refused.</summary>
    private static Dictionary<string, ImmutableArray<InventoryItem>> Carried(ImmutableArray<InventoryItem> items)
    {
        var byId = items.ToDictionary(keySelector: item => item.Id);
        var carried = new Dictionary<string, ImmutableArray<InventoryItem>.Builder>(comparer: StringComparer.Ordinal);
        foreach (InventoryItem item in items)
        {
            if (Outermost(item: item, byId: byId) is not Equipment held)
            {
                continue;
            }

            if (!carried.TryGetValue(key: held.SurvivorId, value: out ImmutableArray<InventoryItem>.Builder? things))
            {
                things = ImmutableArray.CreateBuilder<InventoryItem>();
                carried.Add(key: held.SurvivorId, value: things);
            }

            things.Add(item: item);
        }

        return carried.ToDictionary(keySelector: row => row.Key, elementSelector: row => row.Value.ToImmutable(),
                comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the outermost location of an item, or null when a container is missing or holds itself: a way with more
    /// steps than there are items comes back to a container that it had already.
    /// </summary>
    private static InventoryLocation? Outermost(InventoryItem item, Dictionary<long, InventoryItem> byId)
    {
        InventoryItem? current = item;
        for (int step = 0; current is not null && step <= byId.Count; step++)
        {
            if (current.Location is not ContainerCell cell)
            {
                return current.Location;
            }

            current = byId.GetValueOrDefault(key: cell.ContainerId);
        }

        return null;
    }
}

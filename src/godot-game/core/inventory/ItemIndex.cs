using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Answers the lookups of one immutable item list without a scan for each question. The list may be an unchecked
/// candidate: for a repeated ID the first row wins, and an item with a missing parent or in a cycle belongs to nobody.
/// Each table is built on its first use. Two threads may build one table twice, and both results are equal.
/// </summary>
internal sealed class ItemIndex
{
    internal ItemIndex(ImmutableArray<InventoryItem> items)
    {
        _items = items;
        _byId = new Dictionary<long, InventoryItem>(capacity: items.Length);
        foreach (InventoryItem item in items)
        {
            _ = _byId.TryAdd(key: item.Id, value: item);
        }
    }

    /// <summary>Gets the items that lie directly in a stash cell, in the order of the list.</summary>
    internal ImmutableArray<InventoryItem> InStash
    {
        get
        {
            if (_stash.IsDefault)
            {
                _stash = [.. _items.Where(predicate: item => item.Location is StashCell)];
            }

            return _stash;
        }
    }

    /// <summary>
    /// Gets the gear that is worth a look in the stash: of each kind the two empty items in the best condition, for two
    /// hands. Any other item of the kind is never better.
    /// </summary>
    internal ImmutableArray<InventoryItem> BestInStash
    {
        get
        {
            if (_best.IsDefault)
            {
                _best = [.. InStash.Where(predicate: item => !IsFilled(containerId: item.Id)).GroupBy(
                        keySelector: item => item.DefinitionId, comparer: StringComparer.Ordinal).SelectMany(
                                selector: kind => kind.OrderByDescending(keySelector: item => item.Condition ?? 0)
                                        .ThenBy(keySelector: item => item.Id).Take(count: 2))];
            }

            return _best;
        }
    }

    /// <summary>Is true when two items of the list have one ID.</summary>
    internal bool RepeatsAnId => _byId.Count != _items.Length;

    internal InventoryItem? Find(long itemId)
    {
        return _byId.GetValueOrDefault(key: itemId);
    }

    /// <summary>
    /// Gets the item and its containers up to the outermost one; null when the item or a container is missing or the
    /// containers form a cycle.
    /// </summary>
    internal ItemPath? PathTo(long itemId)
    {
        if (Find(itemId: itemId) is not { } item)
        {
            return null;
        }

        ImmutableArray<InventoryItem>.Builder path = ImmutableArray.CreateBuilder<InventoryItem>();
        return Root(item: item, path: path) is null ? null : new ItemPath(items: path.ToImmutable());
    }

    /// <summary>Gets the first item in the survivor's equipment slot.</summary>
    internal InventoryItem? Equipped(Equipment place)
    {
        _worn ??= Worn();
        return _worn.GetValueOrDefault(key: place);
    }

    /// <summary>Gets every item the survivor wears or carries at any depth, in the order of the list.</summary>
    internal ImmutableArray<InventoryItem> CarriedBy(string survivorId)
    {
        _carried ??= Grouped(owner: item => (Root(item: item) as Equipment)?.SurvivorId);
        return _carried.GetValueOrDefault(key: survivorId, defaultValue: []);
    }

    /// <summary>
    /// Gets every item at any depth of the corpse or pile, in ascending ID. A row that repeats an ID follows the first
    /// row of that ID.
    /// </summary>
    internal ImmutableArray<InventoryItem> LootOf(string sourceId)
    {
        _loot ??= Grouped(owner: item => Source(location: Root(item: _byId[item.Id])))
                .ToDictionary(keySelector: group => group.Key, elementSelector: group => ByIdentity(items: group.Value),
                        comparer: StringComparer.Ordinal);
        return _loot.GetValueOrDefault(key: sourceId, defaultValue: []);
    }

    /// <summary>Is true when an item lies directly in the corpse or pile.</summary>
    internal bool HasLoot(string sourceId)
    {
        _sources ??= [.. _items.Select(selector: item => Source(location: item.Location)).OfType<string>()];
        return _sources.Contains(item: sourceId);
    }

    /// <summary>Is true when an item lies directly in the container.</summary>
    internal bool IsFilled(long containerId)
    {
        return Contents.Contains(key: containerId);
    }

    /// <summary>
    /// Gets the items that lie directly in the container, in the order of the list. The container may be anywhere, and
    /// it may be missing from the list.
    /// </summary>
    internal IEnumerable<InventoryItem> InContainer(long containerId)
    {
        return Contents[key: containerId];
    }

    private readonly ImmutableArray<InventoryItem> _items;
    private readonly Dictionary<long, InventoryItem> _byId;
    private Dictionary<Equipment, InventoryItem>? _worn;
    private Dictionary<string, ImmutableArray<InventoryItem>>? _carried;
    private Dictionary<string, ImmutableArray<InventoryItem>>? _loot;
    private HashSet<string>? _sources;
    private ILookup<long, InventoryItem>? _contents;
    private ImmutableArray<InventoryItem> _stash;
    private ImmutableArray<InventoryItem> _best;

    /// <summary>Gets the items in a container cell, grouped by the ID of that container.</summary>
    private ILookup<long, InventoryItem> Contents => _contents ??= _items
            .Where(predicate: item => item.Location is ContainerCell)
            .ToLookup(keySelector: item => ((ContainerCell)item.Location).ContainerId);

    private static string? Source(InventoryLocation? location)
    {
        return location switch
        {
            CorpseEquipment corpse => corpse.CorpseId,
            Ground ground => ground.PileId,
            _ => null,
        };
    }

    private static ImmutableArray<InventoryItem> ByIdentity(ImmutableArray<InventoryItem> items)
    {
        return [.. items.OrderBy(keySelector: item => item.Id)];
    }

    private Dictionary<Equipment, InventoryItem> Worn()
    {
        var worn = new Dictionary<Equipment, InventoryItem>();
        foreach (InventoryItem item in _items)
        {
            if (item.Location is Equipment place)
            {
                _ = worn.TryAdd(key: place, value: item);
            }
        }

        return worn;
    }

    private Dictionary<string, ImmutableArray<InventoryItem>> Grouped(Func<InventoryItem, string?> owner)
    {
        var groups = new Dictionary<string, ImmutableArray<InventoryItem>.Builder>(comparer: StringComparer.Ordinal);
        foreach (InventoryItem item in _items)
        {
            if (owner(arg: item) is not { } id)
            {
                continue;
            }

            if (!groups.TryGetValue(key: id, value: out ImmutableArray<InventoryItem>.Builder? group))
            {
                group = ImmutableArray.CreateBuilder<InventoryItem>();
                groups.Add(key: id, value: group);
            }

            group.Add(item: item);
        }

        return groups.ToDictionary(keySelector: group => group.Key,
                elementSelector: group => group.Value.ToImmutable(), comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Walks from the item to its outermost container, gets that location and collects the walked items when asked;
    /// null for a missing container or a cycle. A walk that comes back to its first item, or that has more steps than
    /// there are IDs, is a cycle.
    /// </summary>
    private InventoryLocation? Root(InventoryItem item, ImmutableArray<InventoryItem>.Builder? path = null)
    {
        InventoryItem? current = item;
        for (int steps = 0; current is not null && steps < _byId.Count; steps++)
        {
            path?.Add(item: current);
            if (current.Location is not ContainerCell cell)
            {
                return current.Location;
            }

            current = cell.ContainerId == item.Id ? null : Find(itemId: cell.ContainerId);
        }

        return null;
    }
}

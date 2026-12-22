using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Inventory;

/// <summary>Validates a complete ownership and placement candidate against the current run.</summary>
internal static class RunInventoryRules
{
    internal static bool IsValid(RunInventory inventory, RunDefinitions definitions, RunPopulation population)
    {
        if (inventory.Items.IsDefault || !RunSavedLayout.ValidSize(size: inventory.StashGrid)
                || inventory.SavedLayout is null && inventory.StashGrid != definitions.StashGrid
                || inventory.StashPageCount <= 0 || inventory.NextItemId <= 0)
        {
            return false;
        }

        var items = new Dictionary<long, InventoryItem>();
        foreach (InventoryItem item in inventory.Items)
        {
            if (item.Id <= 0 || item.Id >= inventory.NextItemId || !items.TryAdd(key: item.Id, value: item))
            {
                return false;
            }
        }

        var living = population.Survivors.Where(predicate: survivor => survivor.Health > 0)
                .Select(selector: survivor => survivor.Id).ToHashSet(comparer: StringComparer.Ordinal);
        var equipment = new Dictionary<Equipment, string>();
        var corpses = new Dictionary<Equipment, string>();
        var occupied = new HashSet<(GridKind kind, long id, int x, int y)>();
        var sources = new Dictionary<string, bool>(comparer: StringComparer.Ordinal);
        foreach (InventoryItem item in inventory.Items)
        {
            if (!definitions.Items.TryGetValue(key: item.DefinitionId, value: out ItemDefinition? current))
            {
                return false;
            }

            ItemDefinition rule = inventory.SavedLayout?.RuleFor(item: item, current: current) ?? current;
            if (!MatchesDefinition(item: item, definition: rule))
            {
                return false;
            }

            bool valid = item.Location switch
            {
                Equipment slot => AcceptsDefinition(slot: slot.Slot, definition: rule)
                        && living.Contains(item: slot.SurvivorId)
                        && equipment.TryAdd(key: slot, value: rule.Id),
                CorpseEquipment corpse => CorpseSlotAccepts(location: corpse, definition: rule, known: sources)
                        && corpses.TryAdd(key: new Equipment(survivorId: corpse.CorpseId,
                                slot: corpse.Slot), value: rule.Id),
                GridCell cell => AddGridPlacement(cell: cell, definition: rule,
                        bounds: GridBounds(inventory: inventory, cell: cell, items: items), occupied: occupied),
                Ground ground => IsPileId(pileId: ground.PileId, known: sources),
                AnimalBody body => IsPileId(pileId: body.AnimalId)
                        && StringComparer.Ordinal.Equals(x: rule.Id, y: definitions.Camp.Wildlife.MeatItemId),
                _ => false,
            };
            if (!valid)
            {
                return false;
            }
        }

        return ValidHandPairs(equipment: equipment) && ValidHandPairs(equipment: corpses)
                && ValidContainerDepth(items: items, maximum: inventory.SavedLayout?.MaximumContainerLevels
                        ?? definitions.MaximumContainerLevels);
    }

    internal static GridSize Footprint(ItemDefinition definition, bool rotated)
    {
        return rotated
                ? new GridSize(width: definition.Footprint.Height, height: definition.Footprint.Width)
                : definition.Footprint;
    }

    internal static bool InBounds(GridCell cell, GridSize bounds)
    {
        return cell.X >= 0 && cell.Y >= 0 && cell.X <= bounds.Width - cell.Footprint.Width
                && cell.Y <= bounds.Height - cell.Footprint.Height;
    }

    internal static bool KeepsIdentities(RunInventory current, RunInventory candidate)
    {
        if (candidate.Items.IsDefault || candidate.NextItemId < current.NextItemId)
        {
            return false;
        }

        foreach (InventoryItem item in candidate.Items)
        {
            if (item.Id < current.NextItemId && (current.Find(itemId: item.Id) is not { } old
                    || !StringComparer.Ordinal.Equals(x: old.DefinitionId, y: item.DefinitionId)
                    || old.StorageGrid != item.StorageGrid))
            {
                return false;
            }
        }

        return true;
    }

    internal static bool SlotAccepts(Equipment location, ItemDefinition definition,
            RunPopulation population)
    {
        return AcceptsDefinition(slot: location.Slot, definition: definition)
                && population.Survivors.Any(predicate: survivor => survivor.Health > 0
                        && StringComparer.Ordinal.Equals(x: survivor.Id, y: location.SurvivorId));
    }

    internal static bool CorpseSlotAccepts(CorpseEquipment location, ItemDefinition definition)
    {
        return IsPileId(pileId: location.CorpseId) && AcceptsDefinition(slot: location.Slot, definition: definition);
    }

    private static readonly FrozenSet<string> _slots =
            RunDefinitions.EquipmentSlots.ToFrozenSet(comparer: StringComparer.Ordinal);

    private static bool CorpseSlotAccepts(CorpseEquipment location, ItemDefinition definition,
            Dictionary<string, bool> known)
    {
        return IsPileId(pileId: location.CorpseId, known: known)
                && AcceptsDefinition(slot: location.Slot, definition: definition);
    }

    private static bool AcceptsDefinition(string slot, ItemDefinition definition)
    {
        return _slots.Contains(item: slot)
                && (StringComparer.Ordinal.Equals(x: definition.Slot, y: slot)
                        || definition.Slot is "either-logical-hand" && slot is "left-hand" or "right-hand");
    }

    private static bool MatchesDefinition(InventoryItem item, ItemDefinition definition)
    {
        return item.Quantity > 0 && item.Quantity <= definition.MaxStack && item.StorageGrid == definition.Storage
                && (definition.MaximumCondition is { } maximum
                        ? item.Condition >= 0 && item.Condition <= maximum : item.Condition is null);
    }

    private static GridSize? GridBounds(RunInventory inventory, GridCell cell,
            Dictionary<long, InventoryItem> items)
    {
        return cell switch
        {
            StashCell stash when stash.Page >= 0 && stash.Page < inventory.StashPageCount =>
                    inventory.StashGrid,
            ContainerCell container => items.GetValueOrDefault(key: container.ContainerId)?.StorageGrid,
            _ => null,
        };
    }

    private static bool AddGridPlacement(GridCell cell, ItemDefinition definition,
            GridSize? bounds, HashSet<(GridKind kind, long id, int x, int y)> occupied)
    {
        GridSize size = cell.Footprint;
        if (bounds is not { } grid || cell.Rotated && !definition.Rotatable
                || size != Footprint(definition: definition, rotated: cell.Rotated)
                || !InBounds(cell: cell, bounds: grid))
        {
            return false;
        }

        (GridKind kind, long id) = cell.Grid;
        for (int y = cell.Y; y < cell.Y + size.Height; y++)
        {
            for (int x = cell.X; x < cell.X + size.Width; x++)
            {
                if (!occupied.Add(item: (kind, id, x, y)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Checks each ID once; the items of one corpse or pile share it.</summary>
    private static bool IsPileId(string pileId, Dictionary<string, bool> known)
    {
        if (string.IsNullOrEmpty(value: pileId))
        {
            return false;
        }

        if (!known.TryGetValue(key: pileId, value: out bool valid))
        {
            valid = IsPileId(pileId: pileId);
            known.Add(key: pileId, value: valid);
        }

        return valid;
    }

    private static bool IsPileId(string pileId)
    {
        if (string.IsNullOrWhiteSpace(value: pileId))
        {
            return false;
        }

        try
        {
            _ = new StableIdentity(value: pileId);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool ValidContainerDepth(Dictionary<long, InventoryItem> items, int maximum)
    {
        var depths = new Dictionary<long, int>();
        foreach (InventoryItem item in items.Values)
        {
            if (item.StorageGrid.HasValue
                    && !SaveDepth(item: item, items: items, depths: depths, maximum: maximum))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SaveDepth(InventoryItem item, Dictionary<long, InventoryItem> items,
            Dictionary<long, int> depths, int maximum)
    {
        var pending = new List<long>();
        var visited = new HashSet<long>();
        InventoryItem current = item;
        while (!depths.ContainsKey(key: current.Id) && current.Location is ContainerCell cell)
        {
            if (!visited.Add(item: current.Id) || pending.Count >= maximum)
            {
                return false;
            }

            pending.Add(item: current.Id);
            current = items[cell.ContainerId];
        }

        if (!depths.TryGetValue(key: current.Id, value: out int depth))
        {
            depth = 1;
            depths.Add(key: current.Id, value: depth);
        }

        if (pending.Count > maximum - depth)
        {
            return false;
        }

        for (int index = pending.Count - 1; index >= 0; index--)
        {
            depths.Add(key: pending[index], value: ++depth);
        }

        return true;
    }

    private static bool ValidHandPairs(Dictionary<Equipment, string> equipment)
    {
        foreach ((Equipment location, string definition) in equipment)
        {
            if (definition is "IT-07")
            {
                string opposite = location.Slot is "left-hand" ? "right-hand" : "left-hand";
                var oppositeHand = new Equipment(survivorId: location.SurvivorId, slot: opposite);
                if (equipment.TryGetValue(key: oppositeHand, value: out string? held) && held is not "IT-02")
                {
                    return false;
                }
            }
        }

        return true;
    }
}

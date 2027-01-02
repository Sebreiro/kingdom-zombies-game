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
                || inventory.SavedLayout is { Refused: true }
                || inventory.SavedLayout is null && inventory.StashGrid != definitions.StashGrid
                || inventory.StashPageCount <= 0 || inventory.NextItemId <= 0)
        {
            return false;
        }

        if (Counted(inventory: inventory) is not (int worn, int dead, int cells))
        {
            return false;
        }

        var living = population.Survivors.Where(predicate: survivor => survivor.Health > 0)
                .Select(selector: survivor => survivor.Id).ToHashSet(comparer: StringComparer.Ordinal);
        var equipment = new Dictionary<Equipment, string>(capacity: worn);
        var corpses = new Dictionary<Equipment, string>(capacity: dead);
        var occupied = new HashSet<(GridKind kind, long id, int x, int y)>(capacity: cells);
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
                        bounds: GridBounds(inventory: inventory, cell: cell), occupied: occupied),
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
                && ValidContainerDepth(inventory: inventory, maximum: inventory.SavedLayout?.MaximumContainerLevels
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

    /// <summary>
    /// Is true when each known item is still the same thing. Its storage may change once: from the one of an older save
    /// to the present one, after somebody has emptied it (<see cref="RunSavedLayout"/>).
    /// </summary>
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
                    || old.StorageGrid != item.StorageGrid
                            && current.SavedLayout?.HasPresentStorage(item: item) != true))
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

    /// <summary>
    /// Counts the items that people wear, that corpses wear and that lie in a grid. Null when an ID is outside of the
    /// issued ones or stands twice.
    /// </summary>
    private static (int worn, int dead, int cells)? Counted(RunInventory inventory)
    {
        (int worn, int dead, int cells) = (0, 0, 0);
        foreach (InventoryItem item in inventory.Items)
        {
            if (item.Id <= 0 || item.Id >= inventory.NextItemId)
            {
                return null;
            }

            worn += item.Location is Equipment ? 1 : 0;
            dead += item.Location is CorpseEquipment ? 1 : 0;
            cells += item.Location is GridCell ? 1 : 0;
        }

        return inventory.RepeatsAnId ? null : (worn, dead, cells);
    }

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

    private static GridSize? GridBounds(RunInventory inventory, GridCell cell)
    {
        return cell switch
        {
            StashCell stash when stash.Page >= 0 && stash.Page < inventory.StashPageCount =>
                    inventory.StashGrid,
            ContainerCell container => inventory.Find(itemId: container.ContainerId)?.StorageGrid,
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

    /// <summary>
    /// Is true when each container reaches a place outside of all containers within the allowed levels. A ring of
    /// containers never reaches one. No chain is longer than the number of items, so that number ends a ring also when
    /// a save allows more levels. The placement check ran before, so every container of an item exists. The levels of
    /// a container are counted once, so a deep chain costs no more than its length.
    /// </summary>
    private static bool ValidContainerDepth(RunInventory inventory, int maximum)
    {
        int most = Math.Min(val1: maximum, val2: inventory.Items.Length);
        var known = new Dictionary<long, int>();
        var chain = new Stack<long>();
        foreach (InventoryItem item in inventory.Items)
        {
            if (!item.StorageGrid.HasValue)
            {
                continue;
            }

            int levels = 0;
            for (InventoryItem? current = item; current is not null
                    && !known.TryGetValue(key: current.Id, value: out levels); current = current.Location is
                            ContainerCell cell ? inventory.Find(itemId: cell.ContainerId) : null)
            {
                chain.Push(item: current.Id);
                if (chain.Count > most)
                {
                    return false;
                }
            }

            while (chain.TryPop(result: out long id))
            {
                known.Add(key: id, value: ++levels);
            }

            if (levels > most)
            {
                return false;
            }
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

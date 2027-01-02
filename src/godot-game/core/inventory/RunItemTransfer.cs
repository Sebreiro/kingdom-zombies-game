using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Inventory;

/// <summary>Proposes one detached item edit from exact current source and destination state.</summary>
internal static class RunItemTransfer
{
    internal static StashCell Stash(ItemDefinition definition, int page, int x, int y,
            bool rotated = false)
    {
        return new StashCell(page: page, x: x, y: y, rotated: rotated,
                footprint: RunInventoryRules.Footprint(definition: definition, rotated: rotated));
    }

    internal static ContainerCell Container(ItemDefinition definition, long containerId,
            int x, int y, bool rotated = false)
    {
        return new ContainerCell(containerId: containerId, x: x, y: y, rotated: rotated,
                footprint: RunInventoryRules.Footprint(definition: definition, rotated: rotated));
    }

    internal static RunInventory? Move(RunInventory inventory, ItemPath? expected,
            InventoryLocation destination)
    {
        return destination is Ground ? null
                : MoveTo(inventory: inventory, expected: expected, destination: destination);
    }

    internal static RunInventory? Drop(RunInventory inventory, ItemPath? expected, string pileId)
    {
        return MoveTo(inventory: inventory, expected: expected, destination: new Ground(pileId: pileId));
    }

    internal static RunInventory? Split(RunInventory inventory, ItemPath? expected, decimal quantity,
            InventoryLocation destination)
    {
        InventoryItem? source = Current(inventory: inventory, expected: expected);
        if (source is null || destination is Ground || quantity <= 0 || quantity >= source.Quantity
                || quantity != decimal.Truncate(d: quantity) || inventory.NextItemId == long.MaxValue)
        {
            return null;
        }

        int count = (int)quantity;
        var extracted = new InventoryItem(id: inventory.NextItemId, definitionId: source.DefinitionId,
                quantity: count, condition: source.Condition, location: destination, storageGrid: source.StorageGrid);
        ImmutableArray<InventoryItem> items = inventory.Items.Replace(oldValue: source,
                newValue: source with { Quantity = source.Quantity - count });
        return inventory.WithItems(items: items.Add(item: extracted), nextItemId: inventory.NextItemId + 1);
    }

    internal static RunInventory? Merge(RunInventory inventory, RunDefinitions definitions,
            ItemPath? expectedSource, ItemPath? expectedDestination, int? amount = null)
    {
        InventoryItem? source = Current(inventory: inventory, expected: expectedSource);
        InventoryItem? destination = Current(inventory: inventory, expected: expectedDestination);
        if (source is null || destination is null || source.Id == destination.Id
                || !StringComparer.Ordinal.Equals(x: source.DefinitionId, y: destination.DefinitionId)
                || source.Condition != destination.Condition || amount is { } count
                        && (count <= 0 || count >= source.Quantity))
        {
            return null;
        }

        int transferred = Math.Min(val1: amount ?? source.Quantity,
                val2: definitions.Items[source.DefinitionId].MaxStack - destination.Quantity);
        if (transferred <= 0)
        {
            return null;
        }

        ImmutableArray<InventoryItem> items = inventory.Items.Replace(oldValue: destination,
                newValue: destination with { Quantity = destination.Quantity + transferred });
        return inventory.WithItems(items: transferred == source.Quantity ? items.Remove(item: source)
                : items.Replace(oldValue: source, newValue: source with { Quantity = source.Quantity - transferred }));
    }

    internal static RunInventory? RemoveOne(RunInventory inventory, ItemPath? expected)
    {
        InventoryItem? source = Current(inventory: inventory, expected: expected);
        if (source is null)
        {
            return null;
        }

        return inventory.WithItems(items: source.Quantity == 1 ? inventory.Items.Remove(item: source)
                : inventory.Items.Replace(oldValue: source, newValue: source with { Quantity = source.Quantity - 1 }));
    }

    internal static ItemActionStatus CheckPlacement(RunInventory inventory, ItemDefinition definition,
            RunPopulation population, InventoryItem source, InventoryLocation destination, bool split)
    {
        if (destination is Equipment equipment)
        {
            if (!RunInventoryRules.SlotAccepts(location: equipment, definition: definition, population: population))
            {
                return ItemActionStatus.Incompatible;
            }

            return inventory.Equipped(survivorId: equipment.SurvivorId, slot: equipment.Slot) is not null
                    ? ItemActionStatus.Capacity : ItemActionStatus.Ready;
        }

        if (destination is CorpseEquipment corpse)
        {
            if (!RunInventoryRules.CorpseSlotAccepts(location: corpse, definition: definition))
            {
                return ItemActionStatus.Incompatible;
            }

            return inventory.Items.Any(predicate: item => item.Location == corpse) ? ItemActionStatus.Capacity
                    : ItemActionStatus.Ready;
        }

        if (destination is not GridCell cell || cell.X < 0 || cell.Y < 0
                || cell.Rotated && !definition.Rotatable || cell.Footprint != RunInventoryRules.Footprint(
                        definition: definition, rotated: cell.Rotated))
        {
            return ItemActionStatus.Incompatible;
        }

        GridSize? bounds = cell switch
        {
            StashCell stash when stash.Page >= 0 && stash.Page < inventory.StashPageCount =>
                    InventoryCellSearch.StashRoom(inventory: inventory),
            ContainerCell nested when inventory.Find(itemId: nested.ContainerId) is { } container =>
                    InventoryCellSearch.RoomIn(inventory: inventory, container: container, definition: definition),
            _ => null,
        };
        if (bounds is not { } grid)
        {
            return ItemActionStatus.Incompatible;
        }

        return !RunInventoryRules.InBounds(cell: cell, bounds: grid)
                || inventory.Items.Any(predicate: item => (split || item.Id != source.Id)
                        && item.Location is GridCell occupied && Overlaps(first: cell, second: occupied))
                ? ItemActionStatus.Capacity : ItemActionStatus.Ready;
    }

    internal static bool Overlaps(GridCell first, GridCell second)
    {
        return first.Grid == second.Grid && first.X < second.X + second.Footprint.Width
                && second.X < first.X + first.Footprint.Width && first.Y < second.Y + second.Footprint.Height
                && second.Y < first.Y + first.Footprint.Height;
    }

    internal static InventoryItem? Current(RunInventory inventory, ItemPath? expected)
    {
        if (expected is null || expected.Items.IsDefaultOrEmpty)
        {
            return null;
        }

        ItemPath? actual = inventory.PathTo(itemId: expected.Item.Id);
        return actual is not null && Enumerable.SequenceEqual(first: actual.Items, second: expected.Items)
                ? actual.Item : null;
    }

    private static RunInventory? MoveTo(RunInventory inventory, ItemPath? expected,
            InventoryLocation destination)
    {
        InventoryItem? source = Current(inventory: inventory, expected: expected);
        return source is null || source.Location == destination ? null
                : inventory.WithItems(items: inventory.Items.Replace(oldValue: source,
                        newValue: source with { Location = destination }));
    }
}

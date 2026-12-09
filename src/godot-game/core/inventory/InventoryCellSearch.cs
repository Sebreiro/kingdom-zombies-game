using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Finds the first free cell an item fits in: on a stash page (or the next new page), in a carried container, or in
/// any bounded grid, trying the rotated footprint as well.
/// </summary>
internal static class InventoryCellSearch
{
    internal static StashCell? FindStashCell(RunInventory inventory, ItemDefinition definition)
    {
        ILookup<int, StashCell> pages = inventory.Items
                .Select(selector: item => item.Location).OfType<StashCell>()
                .ToLookup(keySelector: cell => cell.Page);
        for (int page = 0; page < inventory.StashPageCount; page++)
        {
            StashCell? cell = FindOnPage(bounds: inventory.StashGrid, occupied: pages[page],
                    definition: definition, page: page);
            if (cell is not null)
            {
                return cell;
            }
        }

        return inventory.StashPageCount < int.MaxValue ? FindOnPage(bounds: inventory.StashGrid, occupied: [],
                definition: definition, page: inventory.StashPageCount) : null;
    }

    internal static RunInventory.ContainerCell? FindCarriedCell(RunInventory inventory,
            IEnumerable<RunInventory.Item> containers, ItemDefinition definition)
    {
        ILookup<long, RunInventory.ContainerCell> grids = inventory.Items
                .Select(selector: item => item.Location).OfType<RunInventory.ContainerCell>()
                .ToLookup(keySelector: cell => cell.ContainerId);
        foreach (RunInventory.Item container in containers)
        {
            if (container.StorageGrid is { } bounds && FindCell(bounds: bounds, occupied: grids[container.Id],
                    definition: definition, cellAt: (x, y, rotated) => RunItemTransfer.Container(
                            definition: definition, containerId: container.Id, x: x, y: y, rotated: rotated))
                    is RunInventory.ContainerCell cell)
            {
                return cell;
            }
        }

        return null;
    }

    internal static GridCell? FindCell(GridSize bounds,
            IEnumerable<GridCell> occupied, ItemDefinition definition,
            Func<int, int, bool, GridCell> cellAt)
    {
        bool tryRotation = definition.Rotatable && definition.Footprint.Width != definition.Footprint.Height;
        for (int y = 0; y < bounds.Height; y++)
        {
            for (int x = 0; x < bounds.Width; x++)
            {
                GridCell cell = cellAt(arg1: x, arg2: y, arg3: false);
                if (Fits(cell: cell, bounds: bounds, occupied: occupied))
                {
                    return cell;
                }

                if (tryRotation)
                {
                    GridCell rotated = cellAt(arg1: x, arg2: y, arg3: true);
                    if (Fits(cell: rotated, bounds: bounds, occupied: occupied))
                    {
                        return rotated;
                    }
                }
            }
        }

        return null;
    }

    private static StashCell? FindOnPage(GridSize bounds,
            IEnumerable<StashCell> occupied, ItemDefinition definition, int page)
    {
        return (StashCell?)FindCell(bounds: bounds, occupied: occupied, definition: definition,
                cellAt: (x, y, rotated) => RunItemTransfer.Stash(definition: definition, page: page,
                        x: x, y: y, rotated: rotated));
    }

    private static bool Fits(GridCell cell, GridSize bounds,
            IEnumerable<GridCell> occupied)
    {
        return RunInventoryRules.InBounds(cell: cell, bounds: bounds) && !occupied.Any(predicate: other =>
                RunItemTransfer.Overlaps(first: cell, second: other));
    }
}

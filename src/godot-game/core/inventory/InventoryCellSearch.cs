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
    /// <summary>
    /// Finds the first free place in the stash, or the first one on a new page. A thing that fits no empty page fits
    /// nowhere, so no page is looked at for it. Any other thing fits the first empty page at the latest, so the search
    /// never looks at more pages than have things on them, plus one, however many pages the stash counts.
    /// </summary>
    internal static StashCell? FindStashCell(RunInventory inventory, ItemDefinition definition)
    {
        ILookup<int, StashCell> pages = inventory.Items
                .Select(selector: item => item.Location).OfType<StashCell>()
                .ToLookup(keySelector: cell => cell.Page);
        GridSize room = StashRoom(inventory: inventory);
        if (FindOnPage(bounds: room, occupied: [], definition: definition, page: 0) is null)
        {
            return null;
        }

        for (int page = 0; page < inventory.StashPageCount; page++)
        {
            StashCell? cell = FindOnPage(bounds: room, occupied: pages[page],
                    definition: definition, page: page);
            if (cell is not null)
            {
                return cell;
            }
        }

        return inventory.StashPageCount < int.MaxValue ? FindOnPage(bounds: room, occupied: [],
                definition: definition, page: inventory.StashPageCount) : null;
    }

    /// <summary>
    /// Gets the grid of a stash page for a new placement. After the load of an older save it can be smaller than the
    /// page, because a thing outside of the present grid still lies there.
    /// </summary>
    internal static GridSize StashRoom(RunInventory inventory)
    {
        return inventory.SavedLayout?.StashRoom(inventory: inventory) ?? inventory.StashGrid;
    }

    /// <summary>
    /// Gets the grid of the container for a new placement of this kind of thing. Null when the thing is no container,
    /// or when the present rules let nothing more into a container of an older save.
    /// </summary>
    internal static GridSize? RoomIn(RunInventory inventory, InventoryItem container, ItemDefinition definition)
    {
        return inventory.SavedLayout is { } saved
                ? saved.RoomIn(inventory: inventory, container: container, definition: definition)
                : container.StorageGrid;
    }

    internal static ContainerCell? FindCarriedCell(RunInventory inventory,
            IEnumerable<InventoryItem> containers, ItemDefinition definition)
    {
        ILookup<long, ContainerCell> grids = inventory.Items
                .Select(selector: item => item.Location).OfType<ContainerCell>()
                .ToLookup(keySelector: cell => cell.ContainerId);
        foreach (InventoryItem container in containers)
        {
            if (RoomIn(inventory: inventory, container: container, definition: definition) is { } bounds
                    && FindCell(bounds: bounds, occupied: grids[container.Id],
                            definition: definition, cellAt: (x, y, rotated) => RunItemTransfer.Container(
                                    definition: definition, containerId: container.Id, x: x, y: y, rotated: rotated))
                            is ContainerCell cell)
            {
                return cell;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the first free cell in one grid: row before column, and the turned item before the next column. The
    /// contents are read once into the squares they take, so a full grid costs no comparison of each cell with each
    /// item. Contents of another grid than the one of <paramref name="cellAt"/> take no place, and a part of an item
    /// outside the bounds is left out, because no fitting cell reaches there.
    /// </summary>
    internal static GridCell? FindCell(GridSize bounds,
            IEnumerable<GridCell> occupied, ItemDefinition definition,
            Func<int, int, bool, GridCell> cellAt)
    {
        return FindFree(taken: Taken(bounds: bounds, occupied: occupied, grid: cellAt(arg1: 0, arg2: 0,
                arg3: false).Grid), bounds: bounds, definition: definition, cellAt: cellAt);
    }

    /// <summary>Finds the first free cell like <see cref="FindCell"/> where the taken squares are known.</summary>
    internal static GridCell? FindFree(bool[] taken, GridSize bounds, ItemDefinition definition,
            Func<int, int, bool, GridCell> cellAt)
    {
        GridSize upright = definition.Footprint;
        GridSize turned = RunInventoryRules.Footprint(definition: definition, rotated: true);
        bool tryRotation = definition.Rotatable && upright.Width != upright.Height;
        for (int y = 0; y < bounds.Height; y++)
        {
            for (int x = 0; x < bounds.Width; x++)
            {
                if (taken[(y * bounds.Width) + x])
                {
                    continue;
                }

                if (Fits(taken: taken, bounds: bounds, size: upright, x: x, y: y))
                {
                    return cellAt(arg1: x, arg2: y, arg3: false);
                }

                if (tryRotation && Fits(taken: taken, bounds: bounds, size: turned, x: x, y: y))
                {
                    return cellAt(arg1: x, arg2: y, arg3: true);
                }
            }
        }

        return null;
    }

    /// <summary>Marks the squares that one thing takes. A part of it outside the bounds is left out.</summary>
    internal static void Mark(bool[] taken, GridSize bounds, GridCell cell)
    {
        int left = Math.Max(val1: 0, val2: cell.X);
        int width = Math.Min(val1: bounds.Width, val2: cell.X + cell.Footprint.Width) - left;
        for (int y = Math.Max(val1: 0, val2: cell.Y); width > 0 && y < bounds.Height
                && y < cell.Y + cell.Footprint.Height; y++)
        {
            taken.AsSpan(start: (y * bounds.Width) + left, length: width).Fill(value: true);
        }
    }

    private static StashCell? FindOnPage(GridSize bounds,
            IEnumerable<StashCell> occupied, ItemDefinition definition, int page)
    {
        return (StashCell?)FindCell(bounds: bounds, occupied: occupied, definition: definition,
                cellAt: (x, y, rotated) => RunItemTransfer.Stash(definition: definition, page: page,
                        x: x, y: y, rotated: rotated));
    }

    /// <summary>Marks the squares of the grid that its contents take, row by row.</summary>
    private static bool[] Taken(GridSize bounds, IEnumerable<GridCell> occupied, (GridKind kind, long id) grid)
    {
        bool[] taken = new bool[bounds.Width * bounds.Height];
        foreach (GridCell cell in occupied)
        {
            if (cell.Grid == grid)
            {
                Mark(taken: taken, bounds: bounds, cell: cell);
            }
        }

        return taken;
    }

    private static bool Fits(bool[] taken, GridSize bounds, GridSize size, int x, int y)
    {
        if (x > bounds.Width - size.Width || y > bounds.Height - size.Height)
        {
            return false;
        }

        for (int row = y; row < y + size.Height; row++)
        {
            if (taken.AsSpan(start: (row * bounds.Width) + x, length: size.Width).Contains(value: true))
            {
                return false;
            }
        }

        return true;
    }
}

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Inventory;

internal sealed class ItemTransferChange
{
    internal ItemTransferChange(RunInventory before, RunInventory after)
    {
        Before = before;
        After = after;
    }

    internal RunInventory Before { get; }
    internal RunInventory After { get; }

    /// <summary>
    /// Is true when the change moves only what the survivor carries before and after it, so nothing outside its own
    /// gear changes.
    /// </summary>
    internal bool StaysOn(string survivorId)
    {
        return Others(inventory: Before, survivorId: survivorId).SetEquals(other: Others(inventory: After,
                survivorId: survivorId));
    }

    internal ImmutableArray<(GridKind kind, long id, int x, int y)> ChangedCells()
    {
        var cells = new HashSet<(GridKind kind, long id, int x, int y)>();
        var live = After.Items.ToDictionary(keySelector: item => item.Id);
        foreach (InventoryItem previous in Before.Items)
        {
            _ = live.Remove(key: previous.Id, value: out InventoryItem? next);
            if (previous == next)
            {
                continue;
            }

            AddCells(location: previous.Location, cells: cells);
            AddCells(location: next?.Location, cells: cells);
        }

        foreach (InventoryItem added in live.Values)
        {
            AddCells(location: added.Location, cells: cells);
        }

        return [.. cells.OrderBy(keySelector: cell => (cell.kind, cell.id, cell.y, cell.x))];
    }

    /// <summary>Gets every item that the survivor does not carry.</summary>
    private static HashSet<InventoryItem> Others(RunInventory inventory, string survivorId)
    {
        return [.. inventory.Items.Except(second: inventory.CarriedBy(survivorId: survivorId))];
    }

    private static void AddCells(InventoryLocation? location,
            HashSet<(GridKind kind, long id, int x, int y)> cells)
    {
        if (location is not GridCell cell)
        {
            return;
        }

        (GridKind kind, long id) = cell.Grid;
        for (int y = cell.Y; y < cell.Y + cell.Footprint.Height; y++)
        {
            for (int x = cell.X; x < cell.X + cell.Footprint.Width; x++)
            {
                cells.Add(item: (kind, id, x, y));
            }
        }
    }
}

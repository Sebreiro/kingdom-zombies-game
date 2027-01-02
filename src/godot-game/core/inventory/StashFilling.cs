using System.Collections.Generic;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Gives many new things their places in an empty stash, one after another. Each gets the place that
/// <see cref="InventoryCellSearch.FindStashCell"/> gives in a stash with the things before it, but the taken squares of
/// each page are kept, so the things before it are not read again.
/// </summary>
internal sealed class StashFilling
{
    internal StashFilling(GridSize bounds)
    {
        _bounds = bounds;
    }

    /// <summary>
    /// Gets the first free place and takes it. A thing that fits on no page so far opens a new one. Null means that it
    /// fits on no empty page either.
    /// </summary>
    internal StashCell? Take(ItemDefinition definition)
    {
        for (int page = 0; page < _pages.Count; page++)
        {
            if (TakeOn(taken: _pages[index: page], page: page, definition: definition) is { } cell)
            {
                return cell;
            }
        }

        bool[] empty = new bool[_bounds.Width * _bounds.Height];
        StashCell? first = TakeOn(taken: empty, page: _pages.Count, definition: definition);
        if (first is not null)
        {
            _pages.Add(item: empty);
        }

        return first;
    }

    private readonly GridSize _bounds;
    private readonly List<bool[]> _pages = [];

    private StashCell? TakeOn(bool[] taken, int page, ItemDefinition definition)
    {
        var cell = (StashCell?)InventoryCellSearch.FindFree(taken: taken, bounds: _bounds, definition: definition,
                cellAt: (x, y, rotated) => RunItemTransfer.Stash(definition: definition, page: page, x: x, y: y,
                        rotated: rotated));
        if (cell is not null)
        {
            InventoryCellSearch.Mark(taken: taken, bounds: _bounds, cell: cell);
        }

        return cell;
    }
}

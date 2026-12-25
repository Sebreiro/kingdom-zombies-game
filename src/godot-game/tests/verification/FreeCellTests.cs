using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the search for the first free cell of a grid against a plain comparison of all rectangles.</summary>
[Trait("Tier", "1")]
public sealed class FreeCellTests
{
    /// <summary>
    /// For each kind of item and 4 000 grids with random contents, the search gives the cell of the plain rule: row
    /// before column, and the turned item before the next column. The contents overlap, lie partly outside the grid, as
    /// a saved layout of another size can, and some belong to another container, which takes no place here.
    /// </summary>
    [Fact]
    public void FindCell_RandomContents_EqualsThePlainRule()
    {
        ItemDefinition[] kinds = [.. RunDefinitions.Default.Items.Values.OrderBy(keySelector: item => item.Id,
                comparer: StringComparer.Ordinal)];
        var random = new Random(Seed: 4207);
        var answers = new HashSet<(int x, int y, bool rotated)?>();
        int turned = 0;
        for (int index = 0; index < 4000; index++)
        {
            var bounds = new GridSize(width: random.Next(minValue: 1, maxValue: 13),
                    height: random.Next(minValue: 1, maxValue: 9));
            GridCell[] occupied = [.. Enumerable.Range(start: 0, count: random.Next(maxValue: 30)).Select(
                    selector: _ => Placed(random: random, bounds: bounds))];
            ItemDefinition kind = kinds[index % kinds.Length];
            GridCell? found = Find(kind: kind, bounds: bounds, occupied: occupied);
            found.ShouldBe(expected: Plain(kind: kind, bounds: bounds, occupied: occupied), customMessage:
                    $"grid {index} of {bounds.Width} x {bounds.Height} for {kind.Id}");
            _ = answers.Add(item: found is null ? null : (found.X, found.Y, found.Rotated));
            turned += found is { Rotated: true } ? 1 : 0;
        }

        answers.ShouldContain(expected: null);
        answers.Count.ShouldBeGreaterThan(expected: 40);
        turned.ShouldBeGreaterThan(expected: 40);
    }

    /// <summary>
    /// The search reads the contents of the grid once and not again for each cell, also when nothing is free. A new
    /// run places its starting stash with this search, so its cost decides how long the start of a run takes.
    /// </summary>
    /// <param name="full">Whether the contents take every cell.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FindCell_Contents_AreReadOnce(bool full)
    {
        var bounds = new GridSize(width: 10, height: 6);
        ItemDefinition kind = RunDefinitions.Default.Items["IT-01"];
        GridCell[] squares = [.. Enumerable.Range(start: 0, count: full ? 60 : 59).Select(selector: index =>
                new ContainerCell(containerId: 1, x: index % 10, y: index / 10, rotated: false,
                        footprint: new GridSize(width: 1, height: 1)))];
        var contents = new Counted(cells: squares);
        (Find(kind: kind, bounds: bounds, occupied: contents) is null).ShouldBe(expected: full);
        contents.Reads.ShouldBe(expected: 1);
    }

    private static GridCell? Find(ItemDefinition kind, GridSize bounds, IEnumerable<GridCell> occupied)
    {
        return InventoryCellSearch.FindCell(bounds: bounds, occupied: occupied, definition: kind,
                cellAt: (x, y, rotated) => RunItemTransfer.Container(definition: kind, containerId: 1, x: x, y: y,
                        rotated: rotated));
    }

    private static ContainerCell Placed(Random random, GridSize bounds)
    {
        return new ContainerCell(containerId: random.Next(maxValue: 5) == 0 ? 2 : 1,
                x: random.Next(minValue: -1, maxValue: bounds.Width + 1),
                y: random.Next(minValue: -1, maxValue: bounds.Height + 1), rotated: false,
                footprint: new GridSize(width: random.Next(minValue: 1, maxValue: 4),
                        height: random.Next(minValue: 1, maxValue: 4)));
    }

    private static ContainerCell? Plain(ItemDefinition kind, GridSize bounds, GridCell[] occupied)
    {
        bool turns = kind.Rotatable && kind.Footprint.Width != kind.Footprint.Height;
        for (int place = 0; place < bounds.Width * bounds.Height * 2; place++)
        {
            ContainerCell cell = RunItemTransfer.Container(definition: kind, containerId: 1,
                    x: place / 2 % bounds.Width, y: place / 2 / bounds.Width, rotated: place % 2 == 1);
            if ((turns || !cell.Rotated) && RunInventoryRules.InBounds(cell: cell, bounds: bounds)
                    && !occupied.Any(predicate: other => RunItemTransfer.Overlaps(first: cell, second: other)))
            {
                return cell;
            }
        }

        return null;
    }

    /// <summary>Counts how often somebody goes through the cells.</summary>
    private sealed class Counted : IEnumerable<GridCell>
    {
        public IEnumerator<GridCell> GetEnumerator()
        {
            Reads++;
            return ((IEnumerable<GridCell>)_cells).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        internal Counted(GridCell[] cells)
        {
            _cells = cells;
        }

        internal int Reads { get; private set; }

        private readonly GridCell[] _cells;
    }
}

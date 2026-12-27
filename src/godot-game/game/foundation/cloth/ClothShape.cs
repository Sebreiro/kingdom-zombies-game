using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// The cut of a cloth: a grid of points at rest in units, y downward, the cells between them that have cloth, and the
/// points that something holds. Points and cells are numbered row by row from the upper left.
/// </summary>
internal sealed record ClothShape
{
    /// <summary>Gets the number of points in a row.</summary>
    internal required int Columns { get; init; }

    /// <summary>Gets the number of rows of points.</summary>
    internal required int Rows { get; init; }

    internal required ImmutableArray<Vector2> Points { get; init; }

    /// <summary>Gets which cells have cloth; a cell without it is a hole of the cut.</summary>
    internal required ImmutableArray<bool> Cells { get; init; }

    internal required ImmutableArray<int> Pins { get; init; }

    /// <summary>
    /// Cuts a cloth after a picture: every character is a square cell and a dot is a cell without cloth. The upper
    /// left corner is at the origin.
    /// </summary>
    internal static ClothShape Of(ImmutableArray<string> picture, float cell, ImmutableArray<int> pins)
    {
        (int columns, int rows) = (picture[0].Length + 1, picture.Length + 1);
        return new ClothShape
        {
            Columns = columns,
            Rows = rows,
            Points = [.. Enumerable.Range(start: 0, count: columns * rows).Select(selector: index =>
                    new Vector2(x: index % columns, y: index / columns) * cell)],
            Cells = [.. picture.SelectMany(selector: row => row.Select(selector: mark => mark is not '.'))],
            Pins = pins,
        };
    }

    /// <summary>Gets the same cloth turned over, so that it runs to the left from the origin.</summary>
    internal ClothShape Turned()
    {
        return this with { Points = [.. Points.Select(selector: point => new Vector2(x: -point.X, y: point.Y))] };
    }

    /// <summary>Gets the points at the corners of a cell, around it from the upper left one.</summary>
    internal (int UpperLeft, int UpperRight, int LowerRight, int LowerLeft) Corners(int cell)
    {
        int first = (cell / (Columns - 1) * Columns) + (cell % (Columns - 1));
        return (first, first + 1, first + Columns + 1, first + Columns);
    }

    /// <summary>
    /// Gets the threads: along the rows, down the columns, and across every cell, so that a square does not fold flat.
    /// </summary>
    internal ImmutableArray<ClothLink> Links()
    {
        var links = new List<ClothLink>();
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                int point = (row * Columns) + column;
                if (column + 1 < Columns)
                {
                    links.Add(item: Link(from: point, to: point + 1, cell: Cell(column: column, row: row - 1),
                            other: Cell(column: column, row: row)));
                }

                if (row + 1 < Rows)
                {
                    links.Add(item: Link(from: point, to: point + Columns, cell: Cell(column: column - 1, row: row),
                            other: Cell(column: column, row: row)));
                }

                if (Cell(column: column, row: row) is >= 0 and var inside)
                {
                    links.Add(item: Link(from: point, to: point + Columns + 1, cell: inside, other: -1));
                    links.Add(item: Link(from: point + 1, to: point + Columns, cell: inside, other: -1));
                }
            }
        }

        return [.. links];
    }

    private int Cell(int column, int row)
    {
        return column < 0 || row < 0 || column >= Columns - 1 || row >= Rows - 1 ? -1 : (row * (Columns - 1)) + column;
    }

    private ClothLink Link(int from, int to, int cell, int other)
    {
        return new ClothLink
        {
            From = from,
            To = to,
            Rest = Vector2.Distance(value1: Points[from], value2: Points[to]),
            Cell = cell,
            Other = other,
        };
    }
}

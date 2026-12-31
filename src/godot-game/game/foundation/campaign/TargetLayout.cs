using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Places the list of targets and its rows. The list ends above the ground line and grows upwards. Its rows are at
/// least 44 px high, and a text of more lines makes its row higher. Five rows show at once; more of them scroll.
/// </summary>
internal static class TargetLayout
{
    internal const int Width = 320;
    internal const int Padding = 16;

    /// <summary>The left edge of the list left of the figure, and right of it, in a view of 1280 px.</summary>
    internal const int Left = 200;
    internal const int Right = 656;

    /// <summary>The lower edge of the list, 28 px above the ground line.</summary>
    internal const int Bottom = WorldCamera.GroundScreenPixels - 28;

    internal const int TitleSize = 20;
    internal const int TitleHeight = 28;

    /// <summary>The height of one line of a row.</summary>
    internal const int TextLine = 20;

    internal const int TextMargin = 12;
    internal const int RowWidth = Width - (2 * Padding);

    /// <summary>The top of the rows inside the list.</summary>
    internal const int RowsTop = Padding + TitleHeight + 8;

    /// <summary>The nodes that give way to the open list. The victory card does not: the list is drawn above it.
    /// </summary>
    internal static ImmutableArray<string> Yielding { get; } = ["RallyPanel"];

    /// <summary>
    /// Gets whether a panel gives way to the open list, because the list would cover a part of it. For the prompt of a
    /// rally only texts much longer than ours bring this about.
    /// </summary>
    internal static bool Hides(string panel, InventoryModelRect at, InventoryModelRect list)
    {
        var inner = new InventoryModelRect(x: list.X + Padding, y: list.Y + Padding, width: list.Width - (2 * Padding),
                height: list.Height - (2 * Padding));
        return Yielding.Contains(value: panel, comparer: StringComparer.Ordinal) && at.Intersects(other: inner);
    }

    /// <summary>Gets the height of a row whose text has this many lines.</summary>
    internal static int Row(int lines)
    {
        return Math.Max(val1: LeastRow, val2: (lines * TextLine) + 4);
    }

    /// <summary>Gets the height of the area that shows the rows: all of them, or as much as five need.</summary>
    internal static int Shown(ImmutableArray<int> rows)
    {
        return Math.Min(val1: MostShown, val2: rows.Sum() - (LeastRow * Math.Max(val1: 0, val2: rows.Length
                - MostRows)));
    }

    /// <summary>Gets the frame of the list at a left edge, for an area of rows with this height.</summary>
    internal static InventoryModelRect Frame(int left, int shown, int viewWidth)
    {
        int height = RowsTop + shown + Padding;
        return new InventoryModelRect(x: left + ((viewWidth - ViewPlaces.Width) / 2), y: Bottom - height, width: Width,
                height: height);
    }

    /// <summary>Gets how far the rows are scrolled, moved only as far as the whole focused row needs.</summary>
    internal static int Scroll(int present, ImmutableArray<int> rows, int focus)
    {
        int shown = Shown(rows: rows);
        int top = rows.Take(count: focus).Sum();
        int moved = Math.Min(val1: top, val2: Math.Max(val1: present, val2: top + rows[focus] - shown));
        return Clamp(scroll: moved, rows: rows);
    }

    /// <summary>Gets a scroll that the rows allow, for the wheel of the mouse.</summary>
    internal static int Clamp(int scroll, ImmutableArray<int> rows)
    {
        return Math.Clamp(value: scroll, min: 0, max: rows.Sum() - Shown(rows: rows));
    }

    /// <summary>Gets the row at a height inside the area of the rows, or null outside of it.</summary>
    internal static int? At(double y, int scroll, ImmutableArray<int> rows)
    {
        if (y < 0 || y >= Shown(rows: rows))
        {
            return null;
        }

        double left = y + scroll;
        for (int index = 0; index < rows.Length; index++)
        {
            left -= rows[index];
            if (left < 0)
            {
                return index;
            }
        }

        return null;
    }

    private const int LeastRow = 44;
    private const int MostRows = 5;

    /// <summary>The list ends below the lines of the HUD, also with texts that are much longer than ours.</summary>
    private const int MostShown = 388;
}

using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the layout numbers of the People tab, without the engine, so that the tab, the script that measures the texts
/// and a test read the same ones. Every frame is local to its parent, in logical pixels: the header row, the reason
/// line, the job list on the left and the people of the selected row on the right. The smallest content is
/// <see cref="MinimumWidth"/> x <see cref="MinimumHeight"/>; a taller window only makes both lists longer.
/// </summary>
internal static class CampPeopleFrames
{
    /// <summary>The space at the left and at the right of the content.</summary>
    internal const int Left = 16;

    /// <summary>The height of the header row and of the reason line, and the size of minus and plus.</summary>
    internal const int Slot = 48;

    /// <summary>The space between two values of the header row, wide enough to read them as separate values.</summary>
    internal const int HeaderGap = 24;

    internal const int ReasonTop = 56;
    internal const int ListTop = 112;

    /// <summary>The space below both lists.</summary>
    internal const int Margin = 16;

    internal const int ColumnGap = 16;
    internal const int PeopleWidth = 384;

    /// <summary>The height of one row of both lists.</summary>
    internal const int Row = 52;

    internal const int RowGap = 4;

    /// <summary>
    /// The part of a job line that stays free for the scroll bar, so that no button moves when the bar comes.
    /// </summary>
    internal const int Bar = 12;

    /// <summary>The space beside the texts of a row.</summary>
    internal const int Inset = 12;

    internal const int ToggleGap = 8;
    internal const int ButtonGap = 4;
    internal const int HeadingHeight = 32;
    internal const int HintHeight = 24;
    internal const int EmptyHeight = 72;
    internal const int TitleTop = 1;
    internal const int TitleHeight = 26;
    internal const int NoteTop = 27;
    internal const int NoteHeight = 22;
    internal const int MinimumWidth = 1232;
    internal const int MinimumHeight = 480;

    /// <summary>Gets the reason line below the header row, which has room for two lines.</summary>
    internal static InventoryModelRect Reason(int width)
    {
        return new InventoryModelRect(x: Left, y: ReasonTop, width: Wide(width: width) - (2 * Left), height: Slot);
    }

    /// <summary>Gets the scrolling job list.</summary>
    internal static InventoryModelRect Jobs(int width, int height)
    {
        return new InventoryModelRect(x: Left, y: ListTop, width: Wide(width: width) - (2 * Left) - ColumnGap
                - PeopleWidth, height: Bottom(height: height) - ListTop);
    }

    /// <summary>Gets the heading of the people list, which does not scroll.</summary>
    internal static InventoryModelRect Heading(int width)
    {
        return new InventoryModelRect(x: Wide(width: width) - Left - PeopleWidth, y: ListTop, width: PeopleWidth,
                height: HeadingHeight);
    }

    /// <summary>Gets the line below the heading that says what a selected person does.</summary>
    internal static InventoryModelRect Hint(int width)
    {
        return Heading(width: width) with { Y = ListTop + HeadingHeight, Height = HintHeight };
    }

    /// <summary>Gets the text of a row with nobody in it, in the place of the hint and of the list.</summary>
    internal static InventoryModelRect Empty(int width)
    {
        return Hint(width: width) with { Height = EmptyHeight };
    }

    /// <summary>Gets the scrolling list of the people of the selected row.</summary>
    internal static InventoryModelRect People(int width, int height)
    {
        const int Top = ListTop + HeadingHeight + HintHeight;
        return Heading(width: width) with { Y = Top, Height = Bottom(height: height) - Top };
    }

    /// <summary>Gets the part of a job line that selects the row. It ends before minus, also without buttons.</summary>
    internal static InventoryModelRect Toggle(int list)
    {
        return new InventoryModelRect(x: 0, y: 0, width: Minus(list: list).X - ToggleGap, height: Row);
    }

    /// <summary>Gets the minus button of a job line.</summary>
    internal static InventoryModelRect Minus(int list)
    {
        InventoryModelRect plus = Plus(list: list);
        return plus with { X = plus.X - ButtonGap - Slot };
    }

    /// <summary>Gets the plus button of a job line.</summary>
    internal static InventoryModelRect Plus(int list)
    {
        return new InventoryModelRect(x: list - Bar - Slot, y: (Row - Slot) / 2, width: Slot, height: Slot);
    }

    /// <summary>Gets the lower end of both lists.</summary>
    internal static int Bottom(int height)
    {
        return Math.Max(val1: height, val2: MinimumHeight) - Margin;
    }

    /// <summary>Gets the height of a list of so many rows.</summary>
    internal static int Length(int rows)
    {
        return Math.Max(val1: 0, val2: (rows * (Row + RowGap)) - RowGap);
    }

    /// <summary>Gets how many rows show whole in a list of this height at its top.</summary>
    internal static int WholeRows(int viewport)
    {
        return (viewport + RowGap) / (Row + RowGap);
    }

    /// <summary>
    /// Gets the scroll place that shows a row whole and moves the list the least: a row above comes to the top, a row
    /// below comes to the lower end, and a row that shows leaves the list where it is.
    /// </summary>
    internal static int Reveal(int index, int scroll, int viewport)
    {
        int top = index * (Row + RowGap);
        return Math.Max(val1: Math.Min(val1: scroll, val2: top), val2: top + Row - viewport);
    }

    private static int Wide(int width)
    {
        return Math.Max(val1: width, val2: MinimumWidth);
    }
}

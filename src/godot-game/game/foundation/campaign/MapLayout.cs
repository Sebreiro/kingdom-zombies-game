using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Places the rows of the large map inside its frame of 1232 to 528 px. Longer text pushes the rows below it down. The
/// band with the ground gives up height first; when it is as low as it may be, the part below the header scrolls.
/// </summary>
internal sealed record MapLayout
{
    /// <summary>The backing of the frame lets nothing of the world through, no label and no light place.</summary>
    internal const float Opacity = 1;

    /// <summary>The header with the title and the button. It never moves.</summary>
    internal const int HeaderTop = 4;
    internal const int HeaderBottom = 46;

    /// <summary>The height of one line of text and of the row of one player.</summary>
    internal const int TextLine = 24;
    internal const int LaneHeight = 32;

    /// <summary>The width of the column of a portal name. Two known portals stand 171 px or more apart.</summary>
    internal const int NameWidth = 152;

    /// <summary>The longest name of a player; the rest is cut.</summary>
    internal const int LaneNameWidth = 240;

    /// <summary>The width of the note. It ends before the notices at the lower edge.</summary>
    internal const int NoteWidth = 552;

    /// <summary>The entries of the legend in one row, and the width of an entry and of the space after it.</summary>
    internal const int LegendColumns = 5;
    internal const int LegendWidth = 224;
    internal const int LegendGap = 16;

    /// <summary>Gets the visible part below the header. It scrolls when the rows are higher.</summary>
    internal static InventoryModelRect Body { get; } = new(x: 0, y: HeaderBottom, width: FrameWidth,
            height: Bottom - HeaderBottom);

    internal required InventoryModelRect Names { get; init; }

    /// <summary>Gets the band with the ground and the fixed markers. It is as wide as the whole axis.</summary>
    internal required InventoryModelRect Band { get; init; }
    internal required InventoryModelRect Lanes { get; init; }
    internal required InventoryModelRect Legend { get; init; }
    internal required InventoryModelRect Note { get; init; }

    /// <summary>Gets whether the rows are higher than <see cref="Body"/>.</summary>
    internal bool Scrolls { get; init; }

    /// <summary>Gets the height of all rows, counted from the top of <see cref="Body"/>.</summary>
    internal int BodyHeight => Note.Y + Note.Height - HeaderBottom;

    /// <summary>
    /// Gets the places for the measured heights of the portal names, the legend and the note, and for a number of
    /// players with a living survivor.
    /// </summary>
    internal static MapLayout Of(double names, int lanes, double legend, double note)
    {
        int text = Math.Max(val1: TextLine, val2: (int)Math.Ceiling(a: names));
        int legendHeight = (int)Math.Ceiling(a: legend);
        int noteHeight = (int)Math.Ceiling(a: note);
        int bandTop = NamesTop + text + Gap;
        int below = Gap + (lanes * LaneHeight) + LegendSpace + legendHeight + Gap + noteHeight;
        int band = Math.Clamp(value: Bottom - bandTop - below, min: LeastBand, max: MostBand);
        int lanesTop = bandTop + band + Gap;
        int legendTop = lanesTop + (lanes * LaneHeight) + LegendSpace;
        int noteTop = legendTop + legendHeight + Gap;
        return new MapLayout
        {
            Names = new InventoryModelRect(x: 0, y: NamesTop, width: FrameWidth, height: text),
            Band = new InventoryModelRect(x: Edge, y: bandTop, width: FrameWidth - (2 * Edge), height: band),
            Lanes = new InventoryModelRect(x: Edge, y: lanesTop, width: FrameWidth - (2 * Edge),
                    height: lanes * LaneHeight),
            Legend = new InventoryModelRect(x: Margin, y: legendTop, width: FrameWidth - (2 * Margin),
                    height: legendHeight),
            Note = new InventoryModelRect(x: Margin, y: noteTop, width: NoteWidth, height: noteHeight),
            Scrolls = noteTop + noteHeight > Bottom,
        };
    }

    /// <summary>
    /// Gets how wide the line of a player may be. A line with a name is cut; the own line has only fixed text and is
    /// never cut, because half of the frame always has room for it beside the token.
    /// </summary>
    internal static int LaneTextWidth(bool own)
    {
        return own ? (FrameWidth / 2) - Margin : LaneNameWidth;
    }

    /// <summary>
    /// Gets the X of the column with the name of a portal: centred on the portal, but never outside the frame.
    /// </summary>
    internal static double NameColumn(double portalX)
    {
        return Math.Clamp(value: portalX - (NameWidth / 2.0), min: Edge, max: FrameWidth - Edge - NameWidth);
    }

    private const int FrameWidth = 1232;

    /// <summary>The lowest place of a row: 16 px above the lower edge of the frame.</summary>
    private const int Bottom = 512;
    private const int NamesTop = 56;
    private const int Gap = 8;
    private const int LegendSpace = 16;
    private const int MostBand = 128;
    private const int LeastBand = 64;

    /// <summary>The space beside the axis and beside the texts.</summary>
    private const int Edge = 8;
    private const int Margin = 24;
}

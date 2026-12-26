using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Places the rows of the rally prompt. The lower edge of the panel never moves; each more line of text makes the
/// panel one line higher. All places except <see cref="Panel"/> count from the upper left corner of the panel. It
/// is the one in a view of 1280 to 720 px; <see cref="ViewPlaces"/> moves it to its place in a view of another size.
/// </summary>
internal sealed record RallyLayout
{
    /// <summary>The height of one line of text.</summary>
    internal const int TextLine = 24;

    /// <summary>The columns of the first two rows.</summary>
    internal const int ColumnLeft = 16;
    internal const int ColumnRight = 328;
    internal const int ColumnWidth = 296;

    /// <summary>The left edge and the width of the message, the offer and a reason below the offer.</summary>
    internal const int TextLeft = 24;
    internal const int TextWidth = 592;

    /// <summary>The top of the first row.</summary>
    internal const int TitleTop = 8;

    internal required InventoryModelRect Panel { get; init; }

    /// <summary>Gets the top of the row with the counts and the squad.</summary>
    internal required int SquadTop { get; init; }

    /// <summary>Gets the top of the message row.</summary>
    internal required int MessageTop { get; init; }

    /// <summary>Gets the box of the action line.</summary>
    internal required InventoryModelRect Action { get; init; }

    /// <summary>Gets the top of the offer, and of a reason beside it.</summary>
    internal int OfferTop => Action.Y + Inset;

    /// <summary>
    /// Gets where the reason starts, how wide it may be and whether it stands beside the offer. With too little room
    /// there it goes below the offer.
    /// </summary>
    internal static (int left, int width, bool beside) Reason(double offerWidth)
    {
        int taken = (int)Math.Ceiling(a: offerWidth) + ReasonGap;
        return TextWidth - taken >= LeastReason ? (TextLeft + taken, TextWidth - taken, true)
                : (TextLeft, TextWidth, false);
    }

    /// <summary>
    /// Gets the places for the line counts of the texts: the higher text of each of the first two rows, the message (0
    /// for none), and the offer with its reason (0 for none).
    /// </summary>
    internal static RallyLayout Of(int title, int squad, int message, int offer, int reason, bool beside)
    {
        int squadTop = TitleTop + (title * TextLine);
        int messageTop = squadTop + (squad * TextLine);
        int actionTop = messageTop + (message * TextLine);
        int action = ((beside ? Math.Max(val1: offer, val2: reason) : offer + reason) * TextLine) + (2 * Inset);
        int height = actionTop + action + Under;
        return new RallyLayout
        {
            Panel = new InventoryModelRect(x: PanelLeft, y: PanelBottom - height, width: PanelWidth, height: height),
            SquadTop = squadTop,
            MessageTop = messageTop,
            Action = new InventoryModelRect(x: ColumnLeft, y: actionTop, width: ActionWidth, height: action),
        };
    }

    private const int PanelLeft = 320;
    private const int PanelWidth = 640;
    private const int PanelBottom = 640;
    private const int ActionWidth = 608;

    /// <summary>The room above and below the text of the action line.</summary>
    private const int Inset = 4;

    /// <summary>The room below the action line.</summary>
    private const int Under = 8;

    private const int ReasonGap = 16;
    private const int LeastReason = 200;
}

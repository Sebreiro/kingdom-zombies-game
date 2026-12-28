using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Places the rows of the rally prompt. The upper edge of the panel does not move with the text; each more line makes
/// the panel one line longer at its lower edge. It lies in the sky, so it covers nobody who stands on the ground. All
/// places except <see cref="Panel"/> count from the upper left corner of the panel. It is the one in a view of 1280 to
/// 720 px; <see cref="ViewPlaces"/> moves it to its place in a view of another size.
/// </summary>
internal sealed record RallyLayout
{
    /// <summary>
    /// The draw layer of the panel: over the world, but under the cues of the camp, so a work bar or a waiting sign
    /// beside a rally stays readable. The aim of a bow, the HUD and every panel lie higher still.
    /// </summary>
    internal const int PanelLayer = 12;

    /// <summary>The height of one line of text.</summary>
    internal const int TextLine = 24;

    /// <summary>The columns of the first two rows.</summary>
    internal const int ColumnLeft = 16;
    internal const int ColumnRight = 328;
    internal const int ColumnWidth = 296;

    /// <summary>The left edge and the width of the message, the offer and a reason below the offer.</summary>
    internal const int TextLeft = 24;
    internal const int TextWidth = 592;

    /// <summary>The upper edge of the panel in the view.</summary>
    internal const int PanelTop = 140;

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
    /// Gets how far the panel goes down from its place in a frame: normally 0. A clock of several lines moves the hint
    /// down, a transfer notice lies below the hint, a notice of several lines reaches below its slot and a waiting
    /// row makes the roster longer; the panel then begins below the lowest of them. An edge is null while its element
    /// does not show.
    /// </summary>
    internal static int Drop(double? hint, double? transfer, double? notice, double? roster)
    {
        double lowest = Math.Max(val1: Math.Max(val1: hint ?? 0, val2: transfer ?? 0),
                val2: Math.Max(val1: notice ?? 0, val2: roster ?? 0));
        return Math.Max(val1: 0, val2: (int)Math.Ceiling(a: lowest) + Clearance - PanelTop);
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
            Panel = new InventoryModelRect(x: PanelLeft, y: PanelTop, width: PanelWidth, height: height),
            SquadTop = squadTop,
            MessageTop = messageTop,
            Action = new InventoryModelRect(x: ColumnLeft, y: actionTop, width: ActionWidth, height: action),
        };
    }

    /// <summary>The space below the hint, the notices and the roster.</summary>
    private const int Clearance = 4;

    private const int PanelLeft = 320;
    private const int PanelWidth = 640;
    private const int ActionWidth = 608;

    /// <summary>The room above and below the text of the action line.</summary>
    private const int Inset = 4;

    /// <summary>The room below the action line.</summary>
    private const int Under = 8;

    private const int ReasonGap = 16;
    private const int LeastReason = 200;
}

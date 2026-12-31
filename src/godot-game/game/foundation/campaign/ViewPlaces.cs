using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Moves the surfaces of the campaign to their places in a view of any size. Their layouts are made for a view of 1280
/// to 720 px, which every window of 16:9 has. A wider window makes the view wider and a higher one makes it higher; the
/// view is never smaller.
/// </summary>
internal static class ViewPlaces
{
    /// <summary>The size of the view that the layouts are made for.</summary>
    internal const int Width = 1280;
    internal const int Height = 720;

    /// <summary>How far the two edges of the action row are above the lower edge of the view.</summary>
    internal const int ActionsTop = 72;
    internal const int ActionsBottom = 24;

    /// <summary>How far the box of the player list reaches beyond its rows, to the sides and up and down.</summary>
    internal const int RosterAcross = 8;
    internal const int RosterDown = 4;

    /// <summary>The lines of the player list with its head line and four players.</summary>
    internal const int RosterLines = 5;

    /// <summary>Where the map and the panel of a building begin.</summary>
    internal const int PanelTop = 112;

    /// <summary>
    /// The rows of the player list: a head line and four players. The box around them begins as high as the clock and
    /// ends 24 px before the right edge, as the notices below it.
    /// </summary>
    internal static readonly InventoryModelRect Roster = new(x: 940, y: 12, width: 308, height: 120);

    /// <summary>
    /// Gets whether the player list keeps its head line. The map and the panel of a building begin at y 112, and a list
    /// of four players with its head line reaches below that. Then the names matter more than the head line.
    /// </summary>
    /// <param name="players">How many players the list shows.</param>
    /// <param name="panel">Whether the map or the panel of a building is open.</param>
    internal static bool RosterHasHead(int players, bool panel)
    {
        int lines = players + 1;
        return !panel || Roster.Y + (Roster.Height / RosterLines * lines) + RosterDown <= PanelTop;
    }

    /// <summary>
    /// Gets whether the hint has to hide for a surface that begins below it. Only a text much longer than ours does
    /// this. The buttons and the offer of a surface matter more than the names of the keys.
    /// </summary>
    /// <param name="hint">The lower edge of the hint, or null while it does not show.</param>
    /// <param name="height">The height of the surface.</param>
    /// <param name="floor">The lowest place that the surface may reach.</param>
    internal static bool HintGivesWay(double? hint, double height, double floor)
    {
        return hint + HintClearance + height > floor;
    }

    /// <summary>Gets how many lines of the hint fit into the room for its text.</summary>
    /// <param name="room">The height for the text.</param>
    /// <param name="line">The height of one line.</param>
    /// <param name="gap">The room between two lines.</param>
    internal static int HintLines(float room, float line, float gap)
    {
        return Math.Max(val1: 1, val2: (int)((room + gap) / (line + gap)));
    }

    /// <summary>
    /// Gets where the message about the control begins: 8 px below the hint, or at its upper edge while the hint gives
    /// its place to a surface. The message is wider than the hint, so it never begins above the end of the values.
    /// </summary>
    internal static float BelowHint(float top, float bottom, bool gone)
    {
        return gone ? Math.Max(val1: top, val2: ValuesBottom) : bottom + 8;
    }

    /// <summary>
    /// Gets the height of the message about the control. One line has the delivered 42 px, and more lines keep
    /// some room above and below them.
    /// </summary>
    /// <param name="lines">The lines of the text.</param>
    /// <param name="line">The height of one line.</param>
    /// <param name="gap">The room between two lines.</param>
    internal static float MessageHeight(int lines, float line, float gap)
    {
        return Math.Max(val1: 42, val2: (lines * line) + ((lines - 1) * gap) + 13);
    }

    /// <summary>
    /// Gets the place of the map strip: in the middle and below the action row, 4 px above the lower edge.
    /// </summary>
    internal static InventoryModelRect Strip((int width, int height) view)
    {
        return Low(frame: new InventoryModelRect(x: 24, y: 700, width: 1232, height: 16), view: view);
    }

    /// <summary>Gets a frame in the middle that keeps its distance to the lower edge.</summary>
    internal static InventoryModelRect Low(InventoryModelRect frame, (int width, int height) view)
    {
        return frame with { X = frame.X + ((view.width - Width) / 2), Y = frame.Y + view.height - Height };
    }

    /// <summary>Gets a frame in the middle that keeps its distance to the upper edge.</summary>
    internal static InventoryModelRect High(InventoryModelRect frame, (int width, int height) view)
    {
        return frame with { X = frame.X + ((view.width - Width) / 2) };
    }

    /// <summary>Gets a frame in the middle of both directions.</summary>
    internal static InventoryModelRect Middle(InventoryModelRect frame, (int width, int height) view)
    {
        return frame with
        {
            X = frame.X + ((view.width - Width) / 2),
            Y = frame.Y + ((view.height - Height) / 2),
        };
    }

    /// <summary>
    /// Gets the left edge of the victory card: in the middle, but for a spectator never under the spectator card at the
    /// left edge.
    /// </summary>
    internal static int CardLeft(int width, (int width, int height) view, bool spectator)
    {
        int middle = (view.width / 2) - (width / 2);
        return spectator ? Math.Max(val1: SpectatorLeft, val2: middle) : middle;
    }

    /// <summary>
    /// Gets the place of the spectator card: at the left edge in a view of any width, and as far above the lower edge
    /// as the action row.
    /// </summary>
    internal static InventoryModelRect Spectator((int width, int height) card, (int width, int height) view)
    {
        return Low(frame: new InventoryModelRect(x: 24, y: Height - ActionsBottom - card.height, width: card.width,
                height: card.height), view: view with { width = Width });
    }

    /// <summary>Gets the left edge of the map inside its frame, so it lies above the strip.</summary>
    internal static int MapLeft(int frame)
    {
        return Math.Max(val1: 0, val2: (frame - MapLayout.Body.Width) / 2);
    }

    private const int SpectatorLeft = 512;

    /// <summary>The space between the hint and a surface below it.</summary>
    private const int HintClearance = 8;

    /// <summary>The lower edge of the values at the top left, with one pixel below it.</summary>
    private const int ValuesBottom = 106;
}

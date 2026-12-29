using System;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Notices;

/// <summary>
/// Gives the place of the notices for what the screen shows, in pixels and without the engine. The edges come from the
/// nodes that are drawn, so nothing has to move or hide for a notice.
/// </summary>
internal sealed record NoticeFrame
{
    /// <summary>Gets the size of the view.</summary>
    internal required (int width, int height) View { get; init; }

    /// <summary>Gets whether the defeat screen shows.</summary>
    internal bool Defeat { get; init; }

    /// <summary>Gets whether the inventory or the camp window covers the screen.</summary>
    internal bool Covered { get; init; }

    /// <summary>Gets whether the large map shows.</summary>
    internal bool Map { get; init; }

    /// <summary>Gets whether the panel of a construction site shows.</summary>
    internal bool Site { get; init; }

    /// <summary>Gets the lower edge of the player roster, or null while it does not show.</summary>
    internal int? Roster { get; init; }

    /// <summary>Gets the lower edge of the victory card, or null while it does not show.</summary>
    internal int? Card { get; init; }

    /// <summary>Gets the right edge of the alarm sign, or null while it does not show.</summary>
    internal int? Alarm { get; init; }

    /// <summary>Gets whether the clock has more than one line.</summary>
    internal bool TallClock { get; init; }

    /// <summary>Gets where the notices stand. The screen that covers the most decides.</summary>
    internal NoticePlace Place => this switch
    {
        { Defeat: true } => NoticePlace.Hidden,
        { Covered: true } => NoticePlace.LowerBand,
        { Map: true } => NoticePlace.Map,
        { Site: true } => NoticePlace.SitePanel,
        _ => NoticePlace.Stack,
    };

    /// <summary>
    /// Gets the area of the notices. A stack keeps its distance to the right edge of the view and has all the height
    /// that is left below its top.
    /// </summary>
    internal InventoryModelRect Area => Place switch
    {
        NoticePlace.LowerBand => Band(),
        NoticePlace.Map => new InventoryModelRect(x: MapFrame + MapLeft + ViewPlaces.MapLeft(
                frame: View.width - (2 * MapFrame)), y: MapTop, width: MapWidth, height: MapHeight),
        NoticePlace.SitePanel => Stack(right: SiteRight, top: Math.Max(val1: SiteTop, val2: (Card ?? 0) + EdgeGap)),
        NoticePlace.Stack => Stack(right: PlayRight, top: (Roster ?? 0) + EdgeGap),
        _ => default,
    };

    /// <summary>Between a stack and what stands above it.</summary>
    private const int EdgeGap = 12;
    private const int StackWidth = 272;

    /// <summary>How far a stack ends from the right edge of the view, in play and beside a site.</summary>
    private const int PlayRight = 24;
    private const int SiteRight = 480;
    private const int SiteTop = 184;

    /// <summary>The row below the key hints of a full screen, from the top of the sign of the camp alarm.</summary>
    private const int BandTop = 2;
    private const int BandLeft = 138;
    private const int BandHeight = 24;

    /// <summary>Between the row and the sign of the alarm at its left, and a tall clock at its right.</summary>
    private const int AlarmGap = 16;
    private const int ClockGap = 18;

    /// <summary>The margin of the map in the view, and the row inside of it.</summary>
    private const int MapFrame = 24;
    private const int MapLeft = 592;
    private const int MapTop = 592;
    private const int MapWidth = 632;
    private const int MapHeight = 36;

    private InventoryModelRect Stack(int right, int top)
    {
        return new InventoryModelRect(x: View.width - right - StackWidth, y: top, width: StackWidth,
                height: View.height - top);
    }

    /// <summary>Gives the free strip between the drop field and the lower edge of the view.</summary>
    private InventoryModelRect Band()
    {
        var parts = new InventoryScreenFrames(width: View.width, height: View.height, external: false);
        int left = Math.Max(val1: parts.AlarmSign.X + BandLeft, val2: (Alarm ?? 0) + AlarmGap);
        int right = TallClock ? parts.Clock.X - ClockGap : parts.Clock.X + parts.Clock.Width;
        return new InventoryModelRect(x: left, y: parts.AlarmSign.Y + BandTop, width: right - left,
                height: BandHeight);
    }
}

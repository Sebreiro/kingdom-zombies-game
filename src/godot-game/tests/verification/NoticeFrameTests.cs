using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Notices;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the place of the notices for each state of the screen, and that they cover nothing there.</summary>
[Trait("Tier", "1")]
public sealed class NoticeFrameTests
{
    /// <summary>In play the stack stands at the upper right, below the roster of a LAN run.</summary>
    [Theory]
    [InlineData(1280, 720, null, 984, 12)]
    [InlineData(1280, 720, 170, 984, 182)]
    [InlineData(1920, 1080, null, 1624, 12)]
    [InlineData(1920, 1080, 170, 1624, 182)]
    public void Play_SoloOrLan_IsTheStackAtTheRight(int width, int height, int? roster, int left, int top)
    {
        Of(frame: new NoticeFrame { View = (width, height), Roster = roster, Card = 352, Alarm = 126 }).ShouldBe(
                expected: (NoticePlace.Stack, new InventoryModelRect(x: left, y: top, width: 272,
                        height: height - top)));
    }

    /// <summary>On the map the notices stand right of the note about explored places, however long it is.</summary>
    [Fact]
    public void Map_LongNote_EndsBeforeTheNotices()
    {
        const int FrameLeft = 24;
        InventoryModelRect note = MapLayout.Of(names: 24, lanes: 4, legend: 144, note: 96).Note;
        (FrameLeft + note.X + note.Width).ShouldBeLessThan(expected: new NoticeFrame
        {
            View = (1280, 720),
            Map = true,
        }.Area.X);
    }

    /// <summary>Beside the panel of a site the stack ends 12 px before it, below the victory card.</summary>
    [Theory]
    [InlineData(1280, 720, null, 528, 184)]
    [InlineData(1280, 720, 352, 528, 364)]
    [InlineData(1920, 1080, null, 1168, 184)]
    public void SitePanel_WithOrWithoutACard_IsBesideIt(int width, int height, int? card, int left, int top)
    {
        Of(frame: new NoticeFrame { View = (width, height), Site = true, Card = card, Roster = 170 }).ShouldBe(
                expected: (NoticePlace.SitePanel, new InventoryModelRect(x: left, y: top, width: 272,
                        height: height - top)));
    }

    /// <summary>
    /// Under a full screen the notices are a row in the free strip at the lower edge. A long alarm sign moves its start
    /// and a clock of several lines its end.
    /// </summary>
    [Theory]
    [InlineData(null, false, 456, 1256)]
    [InlineData(426, false, 456, 1256)]
    [InlineData(440, false, 456, 1256)]
    [InlineData(441, false, 457, 1256)]
    [InlineData(600, true, 616, 948)]
    [InlineData(null, true, 456, 948)]
    public void LowerBand_AlarmAndClock_KeepTheirPlaces(int? alarm, bool tall, int left, int right)
    {
        var frame = new NoticeFrame { View = (1280, 720), Covered = true, Alarm = alarm, TallClock = tall, Card = 352 };
        Of(frame: frame).ShouldBe(expected: (NoticePlace.LowerBand, new InventoryModelRect(x: left, y: 692,
                width: right - left, height: 24)));
    }

    /// <summary>
    /// UI 25, without the engine: in both window sizes the band is free of every other part of a full screen and inside
    /// the window.
    /// </summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    public void LowerBand_BothSizes_CoversNothing(int width, int height)
    {
        InventoryModelRect band = new NoticeFrame { View = (width, height), Covered = true }.Area;
        var parts = new InventoryScreenFrames(width: width, height: height, external: true);
        foreach (InventoryModelRect part in new[] { parts.WindowLimit, parts.QuickSlot(number: 4), parts.KeyHints,
            parts.GroundField, parts.Clock, parts.TopRow })
        {
            band.Intersects(other: part).ShouldBeFalse(customMessage: part.ToString());
        }

        (band.Y + band.Height).ShouldBeLessThanOrEqualTo(expected: height);
        (band.Y - parts.GroundField.Y - parts.GroundField.Height).ShouldBe(expected: 4);
        (band.X + band.Width).ShouldBe(expected: parts.Clock.X + parts.Clock.Width);
    }

    /// <summary>
    /// The sentence about a new control has the left end of the lower band. Alone it can have all of it. Beside other
    /// notices it leaves the 240 px of a lost connection, also in the shortest band.
    /// </summary>
    [Theory]
    [InlineData(800, 200, false, 224, 560)]
    [InlineData(800, 200, true, 224, 560)]
    [InlineData(800, 600, true, 544, 240)]
    [InlineData(800, 900, false, 800, 0)]
    [InlineData(492, 400, true, 236, 240)]
    [InlineData(332, 300, true, 76, 240)]
    public void LowerBand_NewControl_StandsAtTheLeft(int width, int text, bool shared, int own, int rest)
    {
        var band = new InventoryModelRect(x: 456, y: 692, width: width, height: 24);
        NoticeBand.Split(band: band, text: text, shared: shared).ShouldBe(expected: (
                new InventoryModelRect(x: 456, y: 692, width: own, height: 24),
                new InventoryModelRect(x: 456 + width - rest, y: 692, width: rest, height: 24)));
    }

    /// <summary>
    /// On the map the notices are a row at its lower right end, and they stay there in a larger view.
    /// </summary>
    [Theory]
    [InlineData(1280, 720, 616)]
    [InlineData(1920, 1080, 936)]
    public void Map_BothSizes_KeepsItsPlaceInTheMap(int width, int height, int left)
    {
        Of(frame: new NoticeFrame { View = (width, height), Map = true, Roster = 170 }).ShouldBe(expected:
                (NoticePlace.Map, new InventoryModelRect(x: left, y: 592, width: 632, height: 36)));
        (left - 24 - ViewPlaces.MapLeft(frame: width - 48)).ShouldBe(expected: 592);
    }

    /// <summary>The most covering screen decides.</summary>
    [Fact]
    public void Place_SeveralAtOnce_IsThatOfTheUpperOne()
    {
        var frame = new NoticeFrame { View = (1280, 720), Defeat = true, Covered = true, Map = true, Site = true };
        frame.Place.ShouldBe(expected: NoticePlace.Hidden);
        frame = frame with { Defeat = false };
        frame.Place.ShouldBe(expected: NoticePlace.LowerBand);
        frame = frame with { Covered = false };
        frame.Place.ShouldBe(expected: NoticePlace.Map);
        (frame with { Map = false }).Place.ShouldBe(expected: NoticePlace.SitePanel);
    }

    private static (NoticePlace place, InventoryModelRect area) Of(NoticeFrame frame)
    {
        return (frame.Place, frame.Area);
    }
}

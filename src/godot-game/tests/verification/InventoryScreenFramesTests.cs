using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;
using Frames = KingdomZombies.Foundation.Inventory.InventoryScreenFrames;
using Model = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the engine-free geometry of the full-screen inventory and camp window.</summary>
[Trait("Tier", "1")]
public sealed class InventoryScreenFramesTests
{
    /// <summary>The approved layout at 1280x720 with an external inventory open.</summary>
    [Fact]
    public void Frames_BaseWindowWithExternal_MatchTheApprovedLayout()
    {
        var frames = new Frames(width: 1280, height: 720, external: true);
        Frames.Pitch.ShouldBe(expected: 44);
        frames.TopRow.ShouldBe(expected: At(x: 24, y: 16, width: 1232, height: 34));
        frames.ScreenTitle.ShouldBe(expected: At(x: 24, y: 21, width: 484, height: 24));
        frames.Health.ShouldBe(expected: At(x: 516, y: 16, width: 144, height: 34));
        frames.Stamina.ShouldBe(expected: At(x: 678, y: 16, width: 158, height: 34));
        frames.Load.ShouldBe(expected: At(x: 854, y: 16, width: 248, height: 34));
        frames.HazardLine.ShouldBe(expected: At(x: 24, y: 56, width: 1232, height: 6));
        frames.Equipment.ShouldBe(expected: At(x: 24, y: 68, width: 372, height: 576));
        frames.Carried.ShouldBe(expected: At(x: 408, y: 68, width: 372, height: 576));
        frames.Nearby.ShouldBe(expected: At(x: 792, y: 68, width: 464, height: 576));
        Frames.Heading(panel: frames.Equipment).ShouldBe(expected: At(x: 40, y: 80, width: 340, height: 24));
        Frames.Heading(panel: frames.Nearby).ShouldBe(expected: At(x: 808, y: 80, width: 432, height: 24));
        frames.Figure.ShouldBe(expected: At(x: 136, y: 140, width: 148, height: 336));
        frames.CarriedArea.ShouldBe(expected: At(x: 424, y: 114, width: 340, height: 470));
        frames.Feedback.ShouldBe(expected: At(x: 424, y: 590, width: 340, height: 46));
        foreach (bool stash in new[] { true, false })
        {
            frames.NearbyArea(stash: stash).ShouldBe(expected: At(x: 804, y: 114, width: 440, height: 440));
            frames.Pager(stash: stash).ShouldBe(expected: At(x: 804, y: 560, width: 440, height: 32));
            frames.NearbyFeedback(stash: stash).ShouldBe(expected: At(x: 804, y: 596, width: 440, height: 42));
        }

        frames.QuickLabel.ShouldBe(expected: At(x: 24, y: 652, width: 44, height: 50));
        Quick(frames: frames).ShouldBe(expected: [At(x: 76, y: 652, width: 50, height: 50),
            At(x: 132, y: 652, width: 50, height: 50), At(x: 188, y: 652, width: 50, height: 50),
            At(x: 244, y: 652, width: 50, height: 50)]);
        frames.KeyHints.ShouldBe(expected: At(x: 318, y: 664, width: 632, height: 22));
        frames.GroundField.ShouldBe(expected: At(x: 318, y: 654, width: 632, height: 34));
        frames.AlarmSign.ShouldBe(expected: At(x: 318, y: 690, width: 632, height: 22));
        frames.Clock.ShouldBe(expected: At(x: 966, y: 662, width: 290, height: 24));
        frames.WindowLimit.ShouldBe(expected: At(x: 24, y: 68, width: 1232, height: 576));
        frames.CampPanel.ShouldBe(expected: At(x: 24, y: 68, width: 1232, height: 576));
        frames.CampContent.ShouldBe(expected: At(x: 24, y: 112, width: 1232, height: 480));
    }

    /// <summary>Every equipment slot has its place in the approved layout, and an unknown slot has none.</summary>
    [Fact]
    public void Slots_BaseWindow_MatchTheApprovedLayout()
    {
        var frames = new Frames(width: 1280, height: 720, external: true);
        var expected = new Dictionary<string, Rect>(comparer: StringComparer.Ordinal)
        {
            ["headwear"] = At(x: 36, y: 114, width: 96, height: 74),
            ["face"] = At(x: 36, y: 194, width: 96, height: 74),
            ["torso-clothing"] = At(x: 36, y: 274, width: 96, height: 96),
            ["gloves"] = At(x: 36, y: 376, width: 96, height: 74),
            ["legs"] = At(x: 36, y: 456, width: 96, height: 74),
            ["body-armor"] = At(x: 288, y: 114, width: 96, height: 96),
            ["backpack"] = At(x: 288, y: 216, width: 96, height: 96),
            ["belt"] = At(x: 288, y: 318, width: 96, height: 64),
            ["cloak"] = At(x: 288, y: 388, width: 96, height: 62),
            ["boots"] = At(x: 288, y: 456, width: 96, height: 74),
            ["left-hand"] = At(x: 36, y: 538, width: 170, height: 94),
            ["right-hand"] = At(x: 214, y: 538, width: 170, height: 94),
        };
        expected.Keys.ShouldBe(expected: Model.Slots, ignoreOrder: true);
        foreach ((string slot, Rect frame) in expected)
        {
            frames.Slot(slot: slot).ShouldBe(expected: frame, customMessage: slot);
        }

        Should.Throw<ArgumentOutOfRangeException>(actual: () => frames.Slot(slot: "crown"));
    }

    /// <summary>Without an external inventory the carried panel takes the room of the third one.</summary>
    [Fact]
    public void Frames_BaseWindowOwnMode_WidenTheCarriedPanel()
    {
        var frames = new Frames(width: 1280, height: 720, external: false);
        frames.Equipment.ShouldBe(expected: At(x: 24, y: 68, width: 372, height: 576));
        frames.Carried.ShouldBe(expected: At(x: 408, y: 68, width: 848, height: 576));
        frames.CarriedArea.ShouldBe(expected: At(x: 424, y: 114, width: 816, height: 470));
        frames.Feedback.ShouldBe(expected: At(x: 424, y: 590, width: 816, height: 46));
        frames.ShouldNotBe(expected: new Frames(width: 1280, height: 720, external: true));
        frames.ShouldBe(expected: new Frames(width: 1280, height: 720, external: false));
    }

    /// <summary>A wider window moves the block to its middle and keeps every size.</summary>
    [Fact]
    public void Frames_WiderWindow_CentreTheBlock()
    {
        var narrow = new Frames(width: 1280, height: 720, external: true);
        var wide = new Frames(width: 1706, height: 720, external: true);
        wide.TopRow.ShouldBe(expected: At(x: 237, y: 16, width: 1232, height: 34));
        ImmutableArray<Rect> before = All(frames: narrow);
        ImmutableArray<Rect> after = All(frames: wide);
        after.ShouldBe(expected: before.Select(selector: frame => frame with { X = frame.X + 213 }));
    }

    /// <summary>
    /// A taller window makes the panels taller and keeps the bottom row at its distance to the lower edge. Slots stay
    /// at the top, and the stash grid stops at its ten rows with the pager close under it.
    /// </summary>
    [Fact]
    public void Frames_TallerWindow_GrowPanelsAndKeepTheBottomRow()
    {
        var frames = new Frames(width: 1280, height: 960, external: true);
        new[] { frames.Equipment, frames.Carried, frames.Nearby, frames.WindowLimit, frames.CampPanel }
                .ShouldAllBe(elementPredicate: panel => panel.Height == 816);
        frames.BottomRow.Y.ShouldBe(expected: 892);
        frames.Clock.Y.ShouldBe(expected: 902);
        frames.Slot(slot: "left-hand").ShouldBe(expected: At(x: 36, y: 538, width: 170, height: 94));
        frames.Figure.ShouldBe(expected: At(x: 136, y: 140, width: 148, height: 336));
        frames.CarriedArea.Height.ShouldBe(expected: 710);
        frames.Feedback.Y.ShouldBe(expected: 830);
        frames.NearbyArea(stash: true).Height.ShouldBe(expected: 440);
        frames.Pager(stash: true).Y.ShouldBe(expected: 560);
        frames.NearbyFeedback(stash: true).Y.ShouldBe(expected: 596);
        frames.NearbyArea(stash: false).Height.ShouldBe(expected: 680);
        frames.Pager(stash: false).Y.ShouldBe(expected: 800);
        frames.NearbyFeedback(stash: false).Y.ShouldBe(expected: 836);
        frames.CampContent.Height.ShouldBe(expected: 720);
    }

    /// <summary>
    /// In a small window the storage panels share the rest in their ratio, stay at least 200 px wide and stay on the
    /// screen. Slots, figure and top row do not fit there; the interface scale setting has to solve that.
    /// </summary>
    [Fact]
    public void Frames_SmallWindow_KeepPanelsAndAreasOnScreen()
    {
        foreach (bool external in new[] { true, false })
        {
            var frames = new Frames(width: 853, height: 480, external: external);
            frames.Equipment.Width.ShouldBe(expected: 372);
            Rect[] storage = external
                    ? [frames.Carried, frames.Nearby, frames.NearbyArea(stash: true), frames.NearbyArea(stash: false)]
                    : [frames.Carried];
            var screen = new Rect(x: 0, y: 0, width: 853, height: 480);
            foreach (Rect frame in storage.Concat(second: [frames.Equipment, frames.CarriedArea, frames.WindowLimit,
                frames.CampPanel, frames.CampContent]))
            {
                (frame.Width > 0 && frame.Height > 0).ShouldBeTrue(customMessage: frame.ToString());
                Inside(outer: screen, inner: frame).ShouldBeTrue(customMessage: frame.ToString());
            }

            frames.Carried.Width.ShouldBeGreaterThanOrEqualTo(expected: 200);
        }

        new Frames(width: 853, height: 480, external: true).Nearby.Width.ShouldBe(expected: 209);
        All(frames: new Frames(width: 1, height: 1, external: true)).ShouldAllBe(elementPredicate: frame =>
                frame.Width > 0 && frame.Height > 0);
    }

    /// <summary>From 1280x720 up no two parts cross, and every inner part lies inside its panel or row.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1706, 720)]
    [InlineData(1280, 960)]
    public void Frames_SupportedWindows_NeverCross(int width, int height)
    {
        foreach (bool external in new[] { true, false })
        {
            var frames = new Frames(width: width, height: height, external: external);
            Apart(frames: external ? [frames.TopRow, frames.HazardLine, frames.Equipment, frames.Carried,
                frames.Nearby, frames.BottomRow]
                    : [frames.TopRow, frames.HazardLine, frames.Equipment, frames.Carried, frames.BottomRow]);
            Rect[] top = [frames.ScreenTitle, frames.Health, frames.Stamina, frames.Load];
            Fits(outer: frames.TopRow, inner: top);
            Fits(outer: frames.BottomRow, inner: [frames.QuickLabel, .. Quick(frames: frames), frames.KeyHints,
                frames.Clock]);
            Apart(frames: [frames.AlarmSign, frames.KeyHints, frames.Clock, .. Quick(frames: frames)]);
            Fits(outer: frames.BottomRow, inner: [frames.QuickLabel, .. Quick(frames: frames), frames.GroundField,
                frames.Clock]);
            Fits(outer: frames.GroundField, inner: [frames.KeyHints]);
            Apart(frames: [frames.AlarmSign, frames.GroundField]);
            (frames.AlarmSign.Y + frames.AlarmSign.Height).ShouldBeLessThan(expected: height);
            Rect[] slots = [.. Model.Slots.Select(selector: frames.Slot)];
            Fits(outer: frames.Equipment, inner: [Frames.Heading(panel: frames.Equipment), frames.Figure, .. slots]);
            Fits(outer: frames.Carried, inner: [Frames.Heading(panel: frames.Carried), frames.CarriedArea,
                frames.Feedback]);
            foreach (bool stash in external ? new[] { true, false } : [])
            {
                Fits(outer: frames.Nearby, inner: [Frames.Heading(panel: frames.Nearby),
                    .. Third(frames: frames, stash: stash)]);
            }

            Fits(outer: frames.CampPanel, inner: [Frames.Heading(panel: frames.CampPanel), frames.CampContent]);
            (frames.TopRow.X + frames.TopRow.Width - 138 - frames.Load.X - frames.Load.Width).ShouldBe(expected: 16);
        }
    }

    /// <summary>
    /// A bag window is as large as its cells need, opens beside its source, and is moved into the panel area.
    /// </summary>
    [Fact]
    public void BagWindow_FiveBySixCells_FitsItsCellsInsideTheLimit()
    {
        Rect limit = new Frames(width: 1280, height: 720, external: true).WindowLimit;
        var bag = new InventoryModelItem(id: 24, stamp: "s24", definition: "IT-24", name: "Bag", icon: "bag",
                quantity: 1, maxStack: 1, weight: 1, condition: null, maximumCondition: null, width: 3, height: 4,
                storageWidth: 5, storageHeight: 6, equipmentSlot: "backpack", food: false, rotatable: false,
                location: new InventoryModelLocation(kind: "equipment", targetId: "survivor-01", slot: "backpack"));
        var workspace = new Model();
        workspace.Show(external: false);
        workspace.OpenBag(item: bag, parent: null, external: false, source: At(x: 288, y: 216, width: 96, height: 96),
                bounds: limit).ShouldNotBeNull().Frame.ShouldBe(expected: At(x: 392, y: 216, width: 352, height: 356));
        workspace.MoveBag(id: bag.Id, x: 5000, y: 5000, bounds: limit).ShouldNotBeNull().Frame
                .ShouldBe(expected: At(x: 904, y: 288, width: 352, height: 356));
        workspace.MoveBag(id: bag.Id, x: 0, y: 0, bounds: limit).ShouldNotBeNull().Frame
                .ShouldBe(expected: At(x: 24, y: 68, width: 352, height: 356));
    }

    private static Rect At(int x, int y, int width, int height)
    {
        return new Rect(x: x, y: y, width: width, height: height);
    }

    private static ImmutableArray<Rect> Quick(Frames frames)
    {
        return [.. Enumerable.Range(start: 1, count: 4).Select(selector: frames.QuickSlot)];
    }

    private static ImmutableArray<Rect> All(Frames frames)
    {
        return [frames.TopRow, frames.ScreenTitle, frames.Health, frames.Stamina, frames.Load, frames.HazardLine,
            frames.Equipment, frames.Carried, frames.Nearby, frames.Figure, frames.CarriedArea, frames.Feedback,
            frames.BottomRow, frames.QuickLabel, frames.KeyHints, frames.Clock, frames.WindowLimit, frames.CampPanel,
            frames.CampContent, .. Quick(frames: frames), .. Model.Slots.Select(selector: frames.Slot),
            .. Third(frames: frames, stash: true), .. Third(frames: frames, stash: false)];
    }

    private static Rect[] Third(Frames frames, bool stash)
    {
        return [frames.NearbyArea(stash: stash), frames.Pager(stash: stash), frames.NearbyFeedback(stash: stash)];
    }

    private static bool Inside(Rect outer, Rect inner)
    {
        return inner.X >= outer.X && inner.Y >= outer.Y && inner.X + inner.Width <= outer.X + outer.Width
                && inner.Y + inner.Height <= outer.Y + outer.Height;
    }

    private static void Fits(Rect outer, Rect[] inner)
    {
        foreach (Rect frame in inner)
        {
            Inside(outer: outer, inner: frame).ShouldBeTrue(customMessage: frame + " leaves " + outer);
        }

        Apart(frames: inner);
    }

    private static void Apart(Rect[] frames)
    {
        for (int first = 0; first < frames.Length; first++)
        {
            foreach (Rect other in frames.Skip(count: first + 1))
            {
                frames[first].Intersects(other: other).ShouldBeFalse(
                        customMessage: frames[first] + " crosses " + other);
            }
        }
    }
}

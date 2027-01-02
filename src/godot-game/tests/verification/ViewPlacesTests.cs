using System;
using System.Collections.Generic;
using System.Globalization;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the strip, the rally prompt, the victory card, the defeat screen, the map and the spectator card keep
/// their places in a window of any shape (U-89, U-99). At 16:9 every place is the one of the layouts.
/// </summary>
[Trait("Tier", "1")]
public sealed class ViewPlacesTests
{
    /// <summary>
    /// The map and the panel of a building begin at y 112. The box of the player list ends there at the latest, so no
    /// name lies under them. Without such a panel the head line always shows.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Roster_MapOrBuildingOpen_EndsAboveIt(int players)
    {
        const int PanelTop = 112;
        int row = ViewPlaces.Roster.Height / 5;
        int rows = players + (ViewPlaces.RosterHasHead(players: players, panel: true) ? 1 : 0);
        (ViewPlaces.Roster.Y + (rows * row) + ViewPlaces.RosterDown).ShouldBeLessThanOrEqualTo(expected: PanelTop);
        ViewPlaces.RosterHasHead(players: players, panel: false).ShouldBeTrue();
        ViewPlaces.RosterHasHead(players: players, panel: true).ShouldBe(expected: players < 4);
    }

    /// <summary>At 16:9 nothing moves, whatever the texts need.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    public void Places_At16To9_AreThoseOfTheLayouts(int width, int height)
    {
        (int width, int height) view = View(width: width, height: height);
        view.ShouldBe(expected: (1280, 720));
        ViewPlaces.Strip(view: view).ShouldBe(expected: Rect(x: 24, y: 700, width: 1232, height: 16));
        Prompt(message: 0, view: view).ShouldBe(expected: Rect(x: 320, y: 140, width: 640, height: 96));
        Prompt(message: 1, view: view).ShouldBe(expected: Rect(x: 320, y: 140, width: 640, height: 120));
        ViewPlaces.CardLeft(width: 432, view: view, spectator: false).ShouldBe(expected: 424);
        ViewPlaces.CardLeft(width: 473, view: view, spectator: false).ShouldBe(expected: 404);
        ViewPlaces.CardLeft(width: 560, view: view, spectator: false).ShouldBe(expected: 360);
        ViewPlaces.CardLeft(width: 416, view: view, spectator: true).ShouldBe(expected: 512);
        ViewPlaces.CardLeft(width: 560, view: view, spectator: true).ShouldBe(expected: 512);
        Defeat(lines: 1, view: view).ShouldBe(expected: Rect(x: 344, y: 204, width: 592, height: 312));
        ViewPlaces.MapLeft(frame: view.width - 48).ShouldBe(expected: 0);
        ViewPlaces.Spectator(card: (400, 304), view: view).ShouldBe(expected: Rect(x: 24, y: 392, width: 400,
                height: 304));
    }

    /// <summary>
    /// The spectator card keeps its 24 px to the left and to the lower edge in a window of any shape. It stays inside
    /// the view and beside the victory card.
    /// </summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1280, 800)]
    [InlineData(1920, 1200)]
    [InlineData(1600, 1200)]
    [InlineData(3440, 1440)]
    public void SpectatorCard_EveryWindow_KeepsItsDistanceToTheCorner(int width, int height)
    {
        (int width, int height) view = View(width: width, height: height);
        foreach (int need in new[] { 304, 340 })
        {
            InventoryModelRect card = ViewPlaces.Spectator(card: (447, need), view: view);
            card.ShouldBe(expected: Rect(x: 24, y: view.height - 24 - need, width: 447, height: need));
            card.Y.ShouldBeGreaterThanOrEqualTo(expected: 0);
            card.Intersects(other: Card(width: 416, height: 424, view: view, spectator: true)).ShouldBeFalse();
        }
    }

    /// <summary>
    /// In a window of any shape no surface leaves the view, none touches the action row, and the strip, the prompt, the
    /// card and the defeat screen are in the middle. The strip keeps its 4 px below the row and above the edge.
    /// </summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(1920, 1129)]
    [InlineData(1920, 1200)]
    [InlineData(1600, 1200)]
    [InlineData(2560, 1080)]
    [InlineData(3440, 1440)]
    public void Places_EveryWindow_StayInTheViewAndClearOfTheActions(int width, int height)
    {
        (int width, int height) view = View(width: width, height: height);
        InventoryModelRect actions = Rect(x: 0, y: view.height - ViewPlaces.ActionsTop, width: view.width,
                height: ViewPlaces.ActionsTop - ViewPlaces.ActionsBottom);
        InventoryModelRect strip = ViewPlaces.Strip(view: view);
        (strip.Y - actions.Y - actions.Height).ShouldBe(expected: 4);
        (view.height - strip.Y - strip.Height).ShouldBe(expected: 4);
        (24 + ViewPlaces.MapLeft(frame: view.width - 48)).ShouldBeInRange(from: strip.X - 1, to: strip.X + 1);
        var middle = new Dictionary<string, InventoryModelRect>(comparer: StringComparer.Ordinal)
        {
            ["strip"] = strip,
            ["prompt"] = Prompt(message: 0, view: view),
            ["prompt with a message"] = Prompt(message: 1, view: view),
            ["card"] = Card(width: 432, height: 192, view: view, spectator: false),
            ["wide card"] = Card(width: 560, height: 424, view: view, spectator: false),
            ["defeat"] = Defeat(lines: 1, view: view),
            ["long defeat"] = Defeat(lines: 2, view: view),
        };
        foreach ((string name, InventoryModelRect at) in middle)
        {
            Inside(name: name, at: at, view: view, actions: actions);
            ((2 * at.X) + at.Width).ShouldBeInRange(from: view.width - 2, to: view.width + 2, customMessage: name);
        }

        foreach (int need in new[] { 416, 560 })
        {
            InventoryModelRect card = Card(width: need, height: 424, view: view, spectator: true);
            Inside(name: "card of a spectator", at: card, view: view, actions: actions);
            card.X.ShouldBeGreaterThanOrEqualTo(expected: 512);
        }

        InventoryModelRect defeat = middle[key: "defeat"];
        ((2 * defeat.Y) + defeat.Height).ShouldBeInRange(from: view.height - 2, to: view.height + 2);
        (middle[key: "prompt"].Y, middle[key: "prompt with a message"].Y).ShouldBe(expected: (140, 140));
    }

    /// <summary>
    /// The prompt ends above the action row and the card in the view. With a hint so long that they do not fit below
    /// it, the hint gives way. Our own hint of three lines never does this, also under a clock of two lines.
    /// </summary>
    [Theory]
    [InlineData(157d, 288, 648, false)]
    [InlineData(352d, 288, 648, false)]
    [InlineData(352.5, 288, 648, true)]
    [InlineData(445d, 288, 648, true)]
    [InlineData(172d, 0, 180, false)]
    [InlineData(173d, 0, 180, true)]
    [InlineData(null, 700, 648, false)]
    public void HintGivesWay_NoRoomBelowIt_IsTrue(double? hint, double height, double floor, bool expected)
    {
        ViewPlaces.HintGivesWay(hint: hint, height: height, floor: floor).ShouldBe(expected: expected);
    }

    /// <summary>
    /// The message about the control begins 8 px below the hint. When the hint gives its place away, the message does
    /// not keep the surface below it down: it stands where the hint stood, but below the values at the top left.
    /// </summary>
    [Theory]
    [InlineData(false, 173)]
    [InlineData(true, 106)]
    public void Message_BelowTheHint_TakesItsPlaceWhenItGivesWay(bool gone, float expected)
    {
        ViewPlaces.BelowHint(top: 68, bottom: 165, gone: gone).ShouldBe(expected: expected);
    }

    /// <summary>The hint gets only whole lines, and the last one ends in the room above the action row.</summary>
    [Theory]
    [InlineData(550, 23)]
    [InlineData(547, 23)]
    [InlineData(546, 22)]
    [InlineData(10, 1)]
    public void HintLines_GivenRoom_AreWholeLines(float room, int expected)
    {
        ViewPlaces.HintLines(room: room, line: 19, gap: 5).ShouldBe(expected: expected);
    }

    /// <summary>One line has the delivered box. A second line makes the box higher, so no text touches the frame.
    /// </summary>
    [Theory]
    [InlineData(1, 42)]
    [InlineData(2, 56)]
    [InlineData(3, 80)]
    [InlineData(5, 128)]
    public void Message_MoreLines_GrowsDown(int lines, float expected)
    {
        ViewPlaces.MessageHeight(lines: lines, line: 19, gap: 5).ShouldBe(expected: expected);
    }

    private static void Inside(string name, InventoryModelRect at, (int width, int height) view,
            InventoryModelRect actions)
    {
        at.X.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: name);
        at.Y.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: name);
        (at.X + at.Width).ShouldBeLessThanOrEqualTo(expected: view.width, customMessage: name);
        (at.Y + at.Height).ShouldBeLessThanOrEqualTo(expected: view.height, customMessage: name);
        if (!name.EndsWith(value: "defeat", comparisonType: StringComparison.Ordinal))
        {
            at.Intersects(other: actions).ShouldBeFalse(customMessage: name);
        }
    }

    /// <summary>
    /// Gets the view that the engine makes for a window: 1280 to 720 px, scaled to fit and longer in one direction.
    /// </summary>
    private static (int width, int height) View(int width, int height)
    {
        ProjectSetting(name: "window/size/viewport_width").ShouldBe(expected: "1280");
        ProjectSetting(name: "window/size/viewport_height").ShouldBe(expected: "720");
        ProjectSetting(name: "window/stretch/aspect").ShouldBe(expected: "\"expand\"");
        double scale = Math.Min(val1: width / 1280.0, val2: height / 720.0);
        return ((int)Math.Round(value: width / scale, digits: 6), (int)Math.Round(value: height / scale, digits: 6));
    }

    private static string ProjectSetting(string name)
    {
        string[] lines = System.IO.File.ReadAllLines(path: System.IO.Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/project.godot"));
        return Array.Find(array: lines, match: line => line.StartsWith(value: name + "=",
                comparisonType: StringComparison.Ordinal)).ShouldNotBeNull(customMessage: string.Create(
                        provider: CultureInfo.InvariantCulture, handler: $"project.godot has no {name}"))[
                                (name.Length + 1)..];
    }

    private static InventoryModelRect Prompt(int message, (int width, int height) view)
    {
        return ViewPlaces.High(frame: RallyLayout.Of(title: 1, squad: 1, message: message, offer: 1, reason: 0,
                beside: true).Panel, view: view);
    }

    private static InventoryModelRect Card(int width, int height, (int width, int height) view, bool spectator)
    {
        return Rect(x: ViewPlaces.CardLeft(width: width, view: view, spectator: spectator),
                y: OutcomeLayout.CardTop(right: 0, hint: 157, notice: 207, roster: (932, 172)), width: width,
                height: height);
    }

    private static InventoryModelRect Defeat(int lines, (int width, int height) view)
    {
        return ViewPlaces.Middle(frame: OutcomeLayout.Defeat(lines: [lines, lines, lines, lines, lines, lines, lines],
                causes: 2, buttons: [104, 104]).Frame, view: view);
    }

    private static InventoryModelRect Rect(int x, int y, int width, int height)
    {
        return new InventoryModelRect(x: x, y: y, width: width, height: height);
    }
}

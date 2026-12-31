using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Pins the look that the scene file gives to the start screens and to the player list, and the reading direction of
/// the texts that can begin with the name of a player. How it all looks is seen only in a picture.
/// </summary>
[Trait("Tier", "1")]
public sealed class StartSceneTests
{
    /// <summary>The frame of the focus leaves four pixels of the background free around a button. Without them it
    /// melts into the main button, which has the same color.</summary>
    [Fact]
    public void Focus_Button_LeavesAGap()
    {
        string[] frame = Part(head: "[sub_resource type=\"StyleBoxFlat\" id=\"Focus\"]");
        foreach (string side in _sides)
        {
            (Number(part: frame, key: "expand_margin_" + side) - Number(part: frame, key: "border_width_" + side))
                    .ShouldBe(expected: 4);
        }
    }

    /// <summary>A field and the profile list have the colors of the start screens, and their text keeps away from the
    /// edge.</summary>
    [Fact]
    public void Fields_StartScreens_HaveTheirOwnLook()
    {
        string[] theme = Part(head: "[sub_resource type=\"Theme\"");
        Has(part: theme, line: "LineEdit/styles/normal = SubResource(\"Field\")");
        Has(part: theme, line: "LineEdit/styles/focus = SubResource(\"FieldFocus\")");
        Has(part: theme, line: "OptionButton/styles/normal = SubResource(\"List\")");
        Number(part: Part(head: "[sub_resource type=\"StyleBoxFlat\" id=\"Field\"]"), key: "content_margin_left")
                .ShouldBe(expected: 8);
        Number(part: Part(head: "[sub_resource type=\"StyleBoxFlat\" id=\"FieldFocus\"]"), key: "border_width_left")
                .ShouldBe(expected: 4);
        Number(part: Part(head: "[sub_resource type=\"StyleBoxFlat\" id=\"List\"]"), key: "content_margin_left")
                .ShouldBe(expected: 12);
    }

    /// <summary>Letters of another font are higher. A row of the player list puts its text in the middle, so all rows
    /// have the same distance.</summary>
    [Theory]
    [InlineData("Header")]
    [InlineData("Player1")]
    [InlineData("Player2")]
    [InlineData("Player3")]
    [InlineData("Player4")]
    public void Roster_EachRow_StandsInTheMiddle(string row)
    {
        Has(part: Part(head: "[node name=\"" + row + "\" type=\"Label\" parent=\"Roster\"]"),
                line: "vertical_alignment = 1");
    }

    /// <summary>The box of the player list begins as high as the clock, ends 24 px before the edge of the view and
    /// leaves the rally prompt in its place.</summary>
    [Fact]
    public void Roster_Box_StandsBesideTheClock()
    {
        InventoryModelRect rows = ViewPlaces.Roster;
        string[] list = Part(head: "[node name=\"Roster\" type=\"VBoxContainer\"");
        double[] edges = [.. _sides.Select(selector: side => Number(part: list, key: "offset_" + side))];
        edges.ShouldBe(expected: [rows.X, rows.Y, rows.X + rows.Width, rows.Y + rows.Height]);
        (rows.Y - ViewPlaces.RosterDown).ShouldBe(expected: 8);
        (rows.X + rows.Width + ViewPlaces.RosterAcross).ShouldBe(expected: 1256);
        RallyLayout.Drop(hint: 133, transfer: null, notice: null, roster: rows.Y + rows.Height
                + ViewPlaces.RosterDown).ShouldBe(expected: 0);
    }

    /// <summary>The theme of the in-run menu has only wide boxes for a scroll bar. Each scroll area of the menu takes
    /// the slim bar, and its handle shows on the card and on its track.</summary>
    [Theory]
    [InlineData("menu/RunMenuMainPane.cs")]
    [InlineData("menu/RunMenuControlsPane.cs")]
    public void ScrollBar_InRunMenu_IsSlimAndShows(string file)
    {
        string text = File.ReadAllText(path: Path.Combine(path1: Folder, path2: file));
        text.Split(separator: "new ScrollContainer").Length.ShouldBe(expected: text.Split(
                separator: "StyleScroll.Slim(").Length);
        foreach (string ground in new[] { "StartGround", "EmptySlot" })
        {
            ((Light(color: "MenuHandle") + 0.05) / (Light(color: ground) + 0.05)).ShouldBeGreaterThan(expected: 3);
        }
    }

    /// <summary>The engine takes the direction of a line from its first letter. An Arabic name in front would turn the
    /// whole English sentence around.</summary>
    [Fact]
    public void Direction_RecoveryText_IsLeftToRight()
    {
        Has(part: Part(head: "[node name=\"Text\" type=\"Label\" parent=\"Menu/Recovery\"]"),
                line: "text_direction = 1");
    }

    /// <summary>The same for each view that makes its texts in the code and shows sentences with a name.</summary>
    [Theory]
    [InlineData("notices/NoticePanel.cs")]
    [InlineData("menu/RunMenuPanel.cs")]
    [InlineData("menu/MenuBrowserPane.cs")]
    [InlineData("style/StartLook.cs")]
    [InlineData("hud/FoundationSpectatorPanel.cs")]
    public void Direction_TextsWithAName_AreLeftToRight(string file)
    {
        string[] made = File.ReadAllText(path: Path.Combine(path1: Folder, path2: file))
                .Split(separator: "new Label");
        made.Length.ShouldBeGreaterThan(expected: 1);
        foreach (string label in made.Skip(count: 1))
        {
            label[..label.IndexOf(value: '}', comparisonType: StringComparison.Ordinal)]
                    .ShouldContain(expected: "TextDirection = Control.TextDirection.Ltr");
        }
    }

    private static readonly string[] _sides = ["left", "top", "right", "bottom"];

    private static string Folder => Path.Combine(path1: ProofProtocol.Root,
            path2: "src/godot-game/game/foundation");

    private static string[] Part(string head)
    {
        IEnumerable<string> rest = File.ReadAllLines(path: Path.Combine(path1: Folder, path2: "Foundation.tscn"))
                .SkipWhile(predicate: line => !line.StartsWith(value: head,
                        comparisonType: StringComparison.Ordinal));
        string[] part = [.. rest.Skip(count: 1).TakeWhile(predicate: line => !line.StartsWith(value: '['))];
        part.ShouldNotBeEmpty();
        return part;
    }

    /// <summary>Gets the relative luminance of a color of the palette, as the contrast rules define it.</summary>
    private static double Light(string color)
    {
        string start = " " + color + " = new(code: \"#";
        string text = File.ReadAllText(path: Path.Combine(path1: Folder, path2: "style/StylePalette.cs"));
        int at = text.IndexOf(value: start, comparisonType: StringComparison.Ordinal) + start.Length;
        at.ShouldBeGreaterThan(expected: start.Length);
        double[] parts = [.. Enumerable.Range(start: 0, count: 3).Select(selector: index => int.Parse(s: text.AsSpan(
                start: at + (2 * index), length: 2), style: NumberStyles.HexNumber,
                provider: CultureInfo.InvariantCulture) / 255d).Select(selector: part => part <= 0.04045 ? part / 12.92
                        : Math.Pow(x: (part + 0.055) / 1.055, y: 2.4))];
        return (0.2126 * parts[0]) + (0.7152 * parts[1]) + (0.0722 * parts[2]);
    }

    private static void Has(string[] part, string line)
    {
        part.Contains(value: line, comparer: StringComparer.Ordinal).ShouldBeTrue(customMessage: line);
    }

    private static double Number(string[] part, string key)
    {
        string start = key + " = ";
        return double.Parse(s: part.First(predicate: line => line.StartsWith(value: start,
                comparisonType: StringComparison.Ordinal))[start.Length..], provider: CultureInfo.InvariantCulture);
    }
}

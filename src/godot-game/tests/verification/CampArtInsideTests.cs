using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;
using Layer = KingdomZombies.Foundation.Camp.Cues.CampArtLayer;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the dark inside of the main hall without Godot: the player does not see the hills behind the camp through
/// the door, the windows and the holes of a damaged hall. The openings of a picture are the empty cells that the walls
/// and the ground line close; only they are painted, so nothing shows outside the walls and the roof, and rubble, a
/// frame and crates get no inside at all.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampArtInsideTests
{
    /// <summary>A window that the walls close on every side is an opening; the space around the walls is not.</summary>
    [Fact]
    public void Openings_OfAClosedWindow_AreItsCells()
    {
        Marked(rows: [".......", ".#####.", ".#...#.", ".#...#.", ".#####.", "......."]).ShouldBe(
                expected: [".......", ".#####.", ".#ooo#.", ".#ooo#.", ".#####.", "......."]);
    }

    /// <summary>The ground line closes a picture from below: a door that is open down to it is an opening.</summary>
    [Fact]
    public void Openings_OfADoorDownToTheGround_AreItsCells()
    {
        Marked(rows: [".#####.", ".#...#.", ".#...#."]).ShouldBe(expected: [".#####.", ".#ooo#.", ".#ooo#."]);
    }

    /// <summary>
    /// A gap that leads to the upper edge or to a side of the picture is the outside, and so is the room it leads to:
    /// a picture whose wall is broken through has nothing painted behind it.
    /// </summary>
    [Theory]
    [InlineData("#.###|#...#|#####")]
    [InlineData("#####|....#|#####")]
    [InlineData("#####|#....|#####")]
    [InlineData(".....|.....|.....")]
    [InlineData("#####|#####|#####")]
    public void Openings_ThatTheOutsideReaches_AreNone(string picture)
    {
        string[] rows = picture.Split(separator: '|');
        Marked(rows: rows).ShouldBe(expected: rows);
    }

    /// <summary>The outside does not pass between two walls that touch only at a corner.</summary>
    [Fact]
    public void Openings_BehindACorner_StayClosed()
    {
        Marked(rows: [".###", "#.##", "####"]).ShouldBe(expected: [".###", "#o##", "####"]);
    }

    /// <summary>A picture without cells is refused.</summary>
    [Theory]
    [InlineData(0, 3)]
    [InlineData(3, 0)]
    [InlineData(-1, 3)]
    public void Openings_OfNoCells_AreRefused(int width, int height)
    {
        Should.Throw<ArgumentOutOfRangeException>(actual: () => CampArtInside.Openings(width: width, height: height,
                solid: (_, _) => false));
    }

    /// <summary>
    /// The shade is deepest in the two rows under the upper edge of an opening. Only a doorway, an opening of 16 rows
    /// or more, has the lighter floor in its three lowest rows; a window and a hole have none.
    /// </summary>
    [Theory]
    [InlineData(0, 35, 36, CampArtInside.Lintel)]
    [InlineData(1, 34, 36, CampArtInside.Lintel)]
    [InlineData(2, 33, 36, CampArtInside.Room)]
    [InlineData(32, 3, 36, CampArtInside.Room)]
    [InlineData(33, 2, 36, CampArtInside.Floor)]
    [InlineData(35, 0, 36, CampArtInside.Floor)]
    [InlineData(13, 2, 16, CampArtInside.Floor)]
    [InlineData(12, 2, 15, CampArtInside.Room)]
    [InlineData(5, 0, 6, CampArtInside.Room)]
    [InlineData(0, 0, 1, CampArtInside.Lintel)]
    [InlineData(1, 0, 2, CampArtInside.Lintel)]
    public void Shade_OfACell_FollowsItsPlaceInTheOpening(int above, int below, int rows, int shade)
    {
        CampArtInside.Shade(above: above, below: below, rows: rows).ShouldBe(expected: shade);
    }

    /// <summary>
    /// The picture of the inside is solid and dark in every opening and empty everywhere else, so the walls, the roof
    /// and the space around them stay as they are.
    /// </summary>
    [Fact]
    public void Picture_IsSolidOnlyInTheOpenings()
    {
        string[] rows = [.. Enumerable.Repeat(element: "#..#.", count: 20).Prepend(element: "####.")
                .Append(element: "####.")];
        byte[] picture = CampArtInside.Picture(width: 5, height: rows.Length, solid: (x, y) => rows[y][x] is '#');
        picture.Length.ShouldBe(expected: 5 * rows.Length * 4);
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                bool opening = x is 1 or 2 && y is > 0 and < 21;
                int shade = y < 3 ? CampArtInside.Lintel : y > 17 ? CampArtInside.Floor : CampArtInside.Room;
                Cell(picture: picture, cell: (y * 5) + x).ShouldBe(expected: opening ? (shade << 8) | 0xff : 0,
                        customMessage: $"{x},{y}");
            }
        }
    }

    /// <summary>
    /// Every picture of the wooden and of the metal hall has its door and its two windows as openings, with the
    /// holes of its damage: the hills are not seen through any of them. The metal door is open down to the ground
    /// line. The numbers are the cells of all openings of the packaged sheet.
    /// </summary>
    [Theory]
    [InlineData("wood", 927, false)]
    [InlineData("wood-damage-light", 936, false)]
    [InlineData("wood-damage-heavy", 962, false)]
    [InlineData("metal", 953, true)]
    [InlineData("metal-damage-light", 978, true)]
    [InlineData("metal-damage-heavy", 1004, true)]
    public void Openings_OfAHall_AreItsDoorItsWindowsAndItsHoles(string key, int cells, bool toGround)
    {
        (Rect rect, bool[] solid, bool[] openings) = Hall(key: key);
        openings.Count(predicate: opening => opening).ShouldBe(expected: cells);
        foreach ((int x, int y) in new[] { (62, 40), (29, 33), (98, 33) })
        {
            openings[(y * rect.Width) + x].ShouldBeTrue(customMessage: $"{key} {x},{y}");
        }

        openings[((rect.Height - 1) * rect.Width) + 62].ShouldBe(expected: toGround);
        solid.Length.ShouldBe(expected: openings.Length);
    }

    /// <summary>
    /// Nothing of the inside shows beyond the walls and the roof: every cell of it is empty in the picture and has a
    /// part of the picture above it, on its left and on its right.
    /// </summary>
    [Theory]
    [InlineData("wood")]
    [InlineData("wood-damage-light")]
    [InlineData("wood-damage-heavy")]
    [InlineData("metal")]
    [InlineData("metal-damage-light")]
    [InlineData("metal-damage-heavy")]
    public void Openings_OfAHall_LieInsideItsWallsAndUnderItsRoof(string key)
    {
        (Rect rect, bool[] solid, bool[] openings) = Hall(key: key);
        for (int cell = 0; cell < openings.Length; cell++)
        {
            if (!openings[cell])
            {
                continue;
            }

            (int x, int y) = (cell % rect.Width, cell / rect.Width);
            solid[cell].ShouldBeFalse();
            Enumerable.Range(start: 0, count: y).Any(predicate: row => solid[(row * rect.Width) + x]).ShouldBeTrue(
                    customMessage: $"{key} above {x},{y}");
            Enumerable.Range(start: 0, count: x).Any(predicate: column => solid[(y * rect.Width) + column])
                    .ShouldBeTrue(customMessage: $"{key} left of {x},{y}");
            Enumerable.Range(start: x + 1, count: rect.Width - x - 1).Any(predicate: column =>
                    solid[(y * rect.Width) + column]).ShouldBeTrue(customMessage: $"{key} right of {x},{y}");
        }
    }

    /// <summary>The rubble of a hall has no opening, so a destroyed hall would get no dark box behind it.</summary>
    [Theory]
    [InlineData("wood-rubble")]
    [InlineData("metal-rubble")]
    [InlineData("tier-2-defeated")]
    [InlineData("tier-3-defeated")]
    public void Openings_OfRubble_AreNone(string key)
    {
        Hall(key: key).Openings.ShouldAllBe(elementPredicate: opening => !opening);
    }

    /// <summary>
    /// The standing hall of tier 2 and 3 has an inside in each of its three states, and only the hall: its crates,
    /// its fire and its chest have none.
    /// </summary>
    [Theory]
    [InlineData(2, 1000, "wood")]
    [InlineData(2, 500, "wood-damage-light")]
    [InlineData(2, 300, "wood-damage-heavy")]
    [InlineData(3, 1000, "metal")]
    [InlineData(3, 500, "metal-damage-light")]
    [InlineData(3, 300, "metal-damage-heavy")]
    public void Layers_OfAStandingHall_GiveOnlyTheHallAnInside(int tier, double health, string hall)
    {
        ImmutableArray<Layer> layers = Layers(site: Site(tier: tier, state: "Completed", health: health));
        layers.Where(predicate: layer => layer.Inside).Select(selector: layer => layer.Key).ShouldBe(
                expected: [hall]);
        layers[0].Key.ShouldBe(expected: hall);
    }

    /// <summary>
    /// The crates of tier 1, a frame under construction, a destroyed main building, a wall and a tower have no
    /// inside: they are open or solid as their pictures are.
    /// </summary>
    [Theory]
    [InlineData("Main", 1, "Completed", 1000)]
    [InlineData("Main", 1, "Completed", 300)]
    [InlineData("Main", 1, "Destroyed", 0)]
    [InlineData("Main", 2, "Frame", 1000)]
    [InlineData("Main", 3, "Frame", 100)]
    [InlineData("Main", 2, "Destroyed", 0)]
    [InlineData("Main", 3, "Destroyed", 0)]
    [InlineData("Wall", 2, "Completed", 1000)]
    [InlineData("Tower", 1, "Completed", 1000)]
    public void Layers_OfEveryOtherPicture_HaveNoInside(string kind, int tier, string state, double health)
    {
        ImmutableArray<Layer> layers = Layers(site: Site(tier: tier, state: state, health: health) with
        {
            Kind = kind,
            Id = kind is "Main" ? "main" : "right." + kind.ToLowerInvariant() + ".1",
            Side = kind is "Main" ? "Center" : "Right",
            X = kind is "Main" ? 0 : 25_000,
        });
        layers.ShouldNotBeEmpty();
        layers.ShouldAllBe(elementPredicate: layer => !layer.Inside);
    }

    private static readonly Lazy<(int Width, byte[] Rows)> _sheet = new(valueFactory: () => PlantArtTests.Atlas(
            path: "buildings/main-tiers.png"));

    /// <summary>Marks the openings of a made-up picture with "o"; "#" is a visible pixel.</summary>
    private static string[] Marked(string[] rows)
    {
        int width = rows[0].Length;
        bool[] openings = CampArtInside.Openings(width: width, height: rows.Length, solid: (x, y) =>
                rows[y][x] is '#');
        return [.. rows.Select(selector: (row, y) => string.Concat(values: row.Select(selector: (cell, x) =>
                openings[(y * width) + x] ? 'o' : cell)))];
    }

    /// <summary>Gets the visible cells and the openings of one picture of the packaged main building sheet.</summary>
    private static (Rect Rect, bool[] Solid, bool[] Openings) Hall(string key)
    {
        Rect rect = CampWorldCueTests.Packaged().Region(pack: Art.MainBuildings, key: key).ShouldNotBeNull();
        (int width, byte[] rows) = _sheet.Value;
        bool[] solid = [.. from y in Enumerable.Range(start: 0, count: rect.Height)
                           from x in Enumerable.Range(start: 0, count: rect.Width)
                           select rows[((((rect.Y + y) * width) + rect.X + x) * 4) + 3] > 0];
        return (rect, solid, CampArtInside.Openings(width: rect.Width, height: rect.Height, solid: (x, y) =>
                solid[(y * rect.Width) + x]));
    }

    private static ImmutableArray<Layer> Layers(CampCueSite site)
    {
        Art art = CampWorldCueTests.Packaged();
        return CampArtLayout.Layers(model: art.Model, part: art.Structure(site: site).ShouldNotBeNull());
    }

    private static CampCueSite Site(int tier, string state, double health)
    {
        return new CampCueSite(id: "main", kind: "Main", side: "Center", x: 0, tier: tier, state: state,
                health: health, maximum: 1000, order: null, orderTier: null, workDone: null, workTotal: null,
                workers: 0, waiting: null);
    }

    /// <summary>Gets the four bytes of one cell of a picture as one number: red, green, blue and how solid.</summary>
    private static int Cell(byte[] picture, int cell)
    {
        int at = cell * 4;
        return (picture[at] << 24) | (picture[at + 1] << 16) | (picture[at + 2] << 8) | picture[at + 3];
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what the minimap strip and the large map show, where they show it, and that neither tells more than the team
/// has explored (AC-50 to AC-52).
/// </summary>
[Trait("Tier", "1")]
public sealed class MapViewTests
{
    /// <summary>
    /// Nothing of the world shows through the open map. Its text would mix with the label of the own player.
    /// </summary>
    [Fact]
    public void OpenMap_Backing_IsOpaque()
    {
        MapLayout.Opacity.ShouldBe(expected: 1);
    }

    /// <summary>One explored span, one known portal and two players come out as they are in the public world.</summary>
    [Fact]
    public void MapTracer_PublicWorld_GivesTerrainPortalAndPlayer()
    {
        MapContent content = Read(world: World(spans: [(-40_000, 40_000)]) with
        {
            Portals = [Portal(id: "right.portal.1", x: 30_000)],
            Players = [Person(slot: 1, x: -2_500, own: true), Person(slot: 3, x: 12_000)],
        });
        content.State.ShouldBe(expected: MapState.Ready);
        content.Spans.ShouldBe(expected: [(-40_000, 40_000)]);
        content.Markers.Where(predicate: marker => marker.Kind is "portal").ShouldBe(expected:
                [new MapMarker { Kind = "portal", Id = "right.portal.1", X = 30_000 }]);
        content.Markers.Where(predicate: marker => marker.Kind is "player").ShouldBe(expected:
        [
            new MapMarker { Kind = "player", Id = "player-1", X = -2_500, Slot = 1, Name = "Name 1", Own = true },
            new MapMarker { Kind = "player", Id = "player-3", X = 12_000, Slot = 3, Name = "Name 3" },
        ]);
        Kinds(content: content).ShouldBe(expected: ["border", "border", "camp", "portal", "player", "player"]);
    }

    /// <summary>The strip shows the whole axis with the scale of the UI contract.</summary>
    [Fact]
    public void Scale_KnownPlaces_LandOnTheContractPixels()
    {
        (double units, double pixel)[] places = [(-320, 32), (-280, 108), (-190, 279), (-100, 450), (0, 640),
            (100, 830), (190, 1001), (280, 1172), (320, 1248)];
        foreach ((double units, double pixel) in places)
        {
            MapModel.Strip(units: units).ShouldBe(expected: pixel, tolerance: 1e-9);
            (MapModel.Window(units: units) + 24).ShouldBe(expected: pixel, tolerance: 1e-9);
        }
    }

    /// <summary>
    /// The window of the scrolled map is built again in two pictures in a row, as when a player drags its edge. The
    /// rows of the first one never took the place and still stand at the top, and the rows of the second one get it.
    /// </summary>
    [Fact]
    public void Place_TwoSizesInTwoPictures_IsKept()
    {
        var place = new MapPlace();
        place.Leave(scrolled: 240);
        place.Leave(scrolled: 0);
        place.Take().ShouldBe(expected: 240);
        place.Take().ShouldBeNull();
        place.Leave(scrolled: 96);
        place.Take().ShouldBe(expected: 96);
    }

    /// <summary>A map that is closed forgets its place, so it opens at the top.</summary>
    [Fact]
    public void Place_ClosedMap_IsForgotten()
    {
        var place = new MapPlace();
        place.Leave(scrolled: 240);
        place.Forget();
        place.Take().ShouldBeNull();
        place.Leave(scrolled: 0);
        place.Take().ShouldBe(expected: 0);
    }

    /// <summary>The ground between two explored spans stays unexplored, however narrow it is.</summary>
    [Fact]
    public void Spans_WithGaps_StayApart()
    {
        Read(world: World(spans: [(-60_000, -5_000), (5_000, 20_000)])).Spans
                .ShouldBe(expected: [(-60_000, -5_000), (5_000, 20_000)]);
        Read(world: World(spans: [(-320_000, 320_000)])).Spans.ShouldBe(expected: [(-320_000, 320_000)]);
    }

    /// <summary>A destroyed portal changes only its picture, in the first world that says so.</summary>
    [Fact]
    public void Portal_Destroyed_ChangesTheKind()
    {
        PortalRow portal = Portal(id: "left.portal.2", x: -190_000);
        foreach ((long? destroyed, string kind) in new[] { ((long?)null, "portal"), (0, "ruin"), (5_000, "ruin") })
        {
            MapMarker marker = Read(world: World() with { Portals = [portal with { DestroyedAt = destroyed }] })
                    .Markers.Single(predicate: marker => marker.Id is "left.portal.2");
            (marker.Kind, marker.X).ShouldBe(expected: (kind, -190_000));
        }
    }

    /// <summary>Only a finished wall or tower on explored ground has a marker. Both ends of a span belong to it.
    /// </summary>
    [Fact]
    public void Defenses_OnlyCompleteOnes_AreMarked()
    {
        CampaignWorld world = World(spans: [(-75_000, 30_000)]) with
        {
            Sites =
            [
                Site(id: "left.wall.1", kind: "Wall", x: -25_000), Site(id: "left.tower.1", kind: "Tower", x: -21_000),
                Site(id: "left.wall.2", kind: "Wall", x: -75_000), Site(id: "right.tower.2", kind: "Tower", x: 30_000),
                Site(id: "left.wall.3", kind: "Wall", x: -75_001), Site(id: "right.tower.3", kind: "Tower", x: 71_000),
                Site(id: "right.wall.1", kind: "Wall", x: 25_000, state: "Unbuilt"),
                Site(id: "right.wall.2", kind: "Wall", x: 26_000, state: "Frame"),
                Site(id: "right.tower.1", kind: "Tower", x: 21_000, state: "Destroyed"),
                Site(id: "left.clearing.1", kind: "Clearing", x: -10_000),
                Site(id: "main", kind: "Main", x: 0),
            ],
        };
        Read(world: world).Markers.Where(predicate: marker => marker.Kind is not ("border" or "camp"))
                .Select(selector: marker => (marker.Kind, marker.Id)).ShouldBe(expected:
                [
                    ("tower", "left.tower.1"), ("tower", "right.tower.2"), ("wall", "left.wall.1"),
                    ("wall", "left.wall.2"),
                ]);
    }

    /// <summary>The world has no row for a player whose survivor died, and so has the map.</summary>
    [Fact]
    public void Player_WithoutLivingSurvivor_HasNoMarker()
    {
        CampaignWorld both = World() with { Players = [Person(slot: 1, x: 0, own: true), Person(slot: 2, x: 9_000)] };
        Read(world: both).Markers.Where(predicate: marker => marker.Kind is "player")
                .Select(selector: marker => marker.Id).ShouldBe(expected: ["player-1", "player-2"]);
        Read(world: both with { Players = [both.Players[index: 1]] }).Markers.Where(predicate: marker =>
                marker.Kind is "player").Select(selector: marker => marker.Id).ShouldBe(expected: ["player-2"]);
        Kinds(content: Read(world: both with { Players = [] })).ShouldBe(expected: ["border", "border", "camp"]);
    }

    /// <summary>
    /// Four tokens at one place stand side by side with their true place marked. Near the edge the row stays inside,
    /// and tokens that do not touch keep their places.
    /// </summary>
    [Fact]
    public void Tokens_AtOnePlace_SpreadInSlotOrder()
    {
        ImmutableArray<MapToken> camp = Tokens(places: [(4, 0), (2, 0), (1, 0), (3, 0)]);
        camp.Select(selector: token => token.Slot).ShouldBe(expected: [1, 2, 3, 4]);
        camp.Select(selector: token => token.Center).ShouldBe(expected: [604, 628, 652, 676]);
        camp.ShouldAllBe(elementPredicate: token => token.Tick == 640);

        foreach ((double units, double first) in new[] { (319.0, 1172.0), (-319, 36) })
        {
            ImmutableArray<MapToken> edge = Tokens(places: [(1, units), (2, units), (3, units), (4, units)]);
            edge.Select(selector: token => token.Center).ShouldBe(expected: [first, first + 24, first + 48,
                first + 72], tolerance: 1e-9);
            edge.ShouldAllBe(elementPredicate: token => Math.Abs(value: token.Tick - (640 + (1.9 * units))) < 1e-9);
            (edge[index: 0].Center - 12).ShouldBeGreaterThanOrEqualTo(expected: 24);
            (edge[index: 3].Center + 12).ShouldBeLessThanOrEqualTo(expected: 1256);
        }

        ImmutableArray<MapToken> apart = Tokens(places: [(2, 30 / 1.9), (1, 0)]);
        apart.ShouldAllBe(elementPredicate: token => Math.Abs(value: token.Center - token.Tick) < 1e-9);
        Tokens(places: []).ShouldBeEmpty();
    }

    /// <summary>A row that grows into its neighbour takes it in, so no two tokens ever overlap.</summary>
    [Fact]
    public void Tokens_GrowingRow_TakesInItsNeighbour()
    {
        ImmutableArray<MapToken> tokens = Tokens(places: [(1, 0), (2, 0), (3, 30 / 1.9), (4, 200)]);
        double[] centers = [.. tokens.Select(selector: token => token.Center)];
        centers[..3].ShouldBe(expected: [626, 650, 674], tolerance: 1e-9);
        centers[3].ShouldBe(expected: 1020, tolerance: 1e-9);
    }

    /// <summary>The own token lies over the others, wherever its number stands in the row.</summary>
    [Fact]
    public void Tokens_OwnPlayer_IsDrawnLast()
    {
        ImmutableArray<MapToken> tokens = Tokens(places: [(1, 0), (2, 0), (3, 0)], own: 2);
        tokens.Select(selector: token => (token.Slot, token.Own, token.Center)).ShouldBe(expected:
                [(1, false, 616), (3, false, 664), (2, true, 640)]);
    }

    /// <summary>
    /// The strip is part of the HUD. Only the two full screens and the defeat screen hide it, and it is back when they
    /// close. The site panel, the large map and the state of a spectator are no reason, so they are no question here.
    /// </summary>
    [Fact]
    public void Strip_CoveredScreen_Hides()
    {
        MapModel.ShowsStrip(inventory: false, camp: false, defeated: false).ShouldBeTrue();
        MapModel.ShowsStrip(inventory: true, camp: false, defeated: false).ShouldBeFalse();
        MapModel.ShowsStrip(inventory: false, camp: true, defeated: false).ShouldBeFalse();
        MapModel.ShowsStrip(inventory: false, camp: false, defeated: true).ShouldBeFalse();
        MapModel.ShowsStrip(inventory: true, camp: true, defeated: true).ShouldBeFalse();
    }

    /// <summary>With the usual text every row stands where the UI contract puts it.</summary>
    [Fact]
    public void Layout_UsualText_MeetsTheContractRows()
    {
        var places = MapLayout.Of(names: 24, lanes: 4, legend: 64, note: 24);
        (places.Names.Y, places.Names.Height).ShouldBe(expected: (56, 24));
        (places.Band.X, places.Band.Y, places.Band.Width, places.Band.Height).ShouldBe(expected: (8, 88, 1216, 128));
        (places.Lanes.Y, places.Lanes.Height).ShouldBe(expected: (224, 128));
        (places.Legend.Y, places.Legend.Height).ShouldBe(expected: (368, 64));
        (places.Note.Y, places.Note.Height).ShouldBe(expected: (440, 24));
        places.Scrolls.ShouldBeFalse();
        MapLayout.Of(names: 0, lanes: 4, legend: 64, note: 24).ShouldBe(expected: places);
        (places.Legend.X, places.Legend.Width).ShouldBe(expected: (24, (5 * MapLayout.LegendWidth)
                + (4 * MapLayout.LegendGap)));
    }

    /// <summary>
    /// Longer text takes height from the band down to 64 px. Only one pixel more makes the body scroll, and the header
    /// stands above the body in every case.
    /// </summary>
    [Fact]
    public void Layout_LongText_ShrinksTheBandFirst()
    {
        (int more, int band, bool scrolls)[] cases = [(0, 128, false), (48, 128, false), (60, 116, false),
            (112, 64, false), (113, 64, true), (400, 64, true)];
        foreach ((int more, int band, bool scrolls) in cases)
        {
            foreach ((int names, int legend, int note) in new[] { (more, 0, 0), (0, more, 0), (0, 0, more) })
            {
                var places = MapLayout.Of(names: 24 + names, lanes: 4, legend: 64 + legend, note: 24 + note);
                (places.Band.Height, places.Scrolls).ShouldBe(expected: (band, scrolls));
                places.Lanes.Y.ShouldBe(expected: places.Band.Y + band + 8);
                places.Legend.Y.ShouldBe(expected: places.Lanes.Y + 128 + 16);
                places.Note.Y.ShouldBe(expected: places.Legend.Y + 64 + legend + 8);
                (places.BodyHeight > MapLayout.Body.Height).ShouldBe(expected: scrolls);
            }
        }

        (MapLayout.HeaderTop, MapLayout.HeaderBottom).ShouldBe(expected: (4, 46));
        (MapLayout.Body.Y, MapLayout.Body.Y + MapLayout.Body.Height).ShouldBe(expected: (46, 512));
    }

    /// <summary>Fewer players leave no empty rows behind.</summary>
    [Fact]
    public void Layout_OneAndTwoPlayers_MoveTheLegendUp()
    {
        MapLayout.Of(names: 24, lanes: 1, legend: 64, note: 24).Legend.Y.ShouldBe(expected: 272);
        MapLayout.Of(names: 24, lanes: 2, legend: 64, note: 24).Legend.Y.ShouldBe(expected: 304);
    }

    /// <summary>Each living player has one row, by number, with the token at the true place.</summary>
    [Fact]
    public void Lanes_LivingPlayers_InSlotOrder()
    {
        MapContent content = Read(world: World() with
        {
            Players = [Person(slot: 3, x: 7_000), Person(slot: 1, x: 7_000, own: true)],
        });
        MapModel.Lanes(content: content).Select(selector: lane => (lane.Slot, lane.X)).ShouldBe(expected:
                [(1, 7_000), (3, 7_000)]);
        FoundationCampCopy copy = Copy(file: "en.json", id: "TXT-01");
        MapModel.Lanes(content: content).Select(selector: lane => MapModel.LaneName(copy: copy, player: lane))
                .ShouldBe(expected: ["P1 · You", "P3 · Name 3"]);
        MapModel.LaneName(copy: copy, player: new MapMarker { Slot = 2, Name = "Élodie" })
                .ShouldBe(expected: "P2 · Élodie");
        MapModel.Lanes(content: Read(world: World())).ShouldBeEmpty();
    }

    /// <summary>
    /// The line of another player is cut at 240 px, the own line is not: it has only fixed text, which needs 338 px in
    /// the expanded catalog. Beside its token it stays inside the frame everywhere.
    /// </summary>
    [Fact]
    public void LaneText_OwnLine_IsNotCut()
    {
        MapLayout.LaneTextWidth(own: false).ShouldBe(expected: 240);
        int own = MapLayout.LaneTextWidth(own: true);
        own.ShouldBeGreaterThanOrEqualTo(expected: 338);
        for (int units = -320; units <= 320; units++)
        {
            double left = MapModel.NameLeft(tokenX: MapModel.Window(units: units), width: own);
            left.ShouldBeGreaterThanOrEqualTo(expected: 0);
            (left + own).ShouldBeLessThanOrEqualTo(expected: 1224);
        }
    }

    /// <summary>A name beside a token near the right edge stands left of it, so it never leaves the frame.</summary>
    [Fact]
    public void LaneName_NearTheRightEdge_StandsLeftOfTheToken()
    {
        MapModel.NameLeft(tokenX: 616, width: 240).ShouldBe(expected: 636);
        double token = MapModel.Window(units: 300);
        MapModel.NameLeft(tokenX: token, width: 240).ShouldBe(expected: token - 20 - 240);
        for (int units = -320; units <= 320; units++)
        {
            double at = MapModel.Window(units: units);
            double left = MapModel.NameLeft(tokenX: at, width: 240);
            left.ShouldBeGreaterThanOrEqualTo(expected: 0);
            (left + 240).ShouldBeLessThanOrEqualTo(expected: 1224);
            (left >= at + 12 || left + 240 <= at - 12).ShouldBeTrue();
        }
    }

    /// <summary>The names of the six portals have columns of their own, and say the side and the number of the row.
    /// </summary>
    [Fact]
    public void PortalNames_SixKnown_NeverOverlap()
    {
        MapContent content = Read(world: Known());
        MapMarker[] portals = [.. content.Markers.Where(predicate: marker => marker.Kind is "portal")
                .OrderBy(keySelector: marker => marker.X)];
        FoundationCampCopy copy = Copy(file: "en.json", id: "TXT-01");
        portals.Select(selector: portal => MapModel.PortalName(copy: copy, portal: portal.Id)).ShouldBe(expected:
        [
            "Portal 3 (left)", "Portal 2 (left)", "Portal 1 (left)", "Portal 1 (right)", "Portal 2 (right)",
            "Portal 3 (right)",
        ]);
        double[] columns = [.. portals.Select(selector: portal => MapLayout.NameColumn(portalX: MapModel.Window(
                units: portal.X / 1000)))];
        columns[0].ShouldBe(expected: 8, tolerance: 1e-9);
        for (int index = 1; index < columns.Length; index++)
        {
            (columns[index] - columns[index - 1] - 152).ShouldBeGreaterThanOrEqualTo(expected: 19 - 1e-9);
        }

        columns[^1].ShouldBe(expected: 1072, tolerance: 1e-9);
        MapLayout.NameColumn(portalX: 1224).ShouldBe(expected: 1072);
    }

    /// <summary>A tower stands 4 u behind its wall and never touches it, on neither map.</summary>
    [Fact]
    public void Markers_WallAndTower_KeepTheirGap()
    {
        foreach ((MapSizes sizes, double gap) in new[] { (MapSizes.Strip, 2.6), (MapSizes.Band, 1.6) })
        {
            (MapModel.Window(units: -21) - (sizes.TowerWidth / 2.0) - MapModel.Window(units: -25)
                    - (sizes.WallWidth / 2.0)).ShouldBe(expected: gap, tolerance: 1e-9);
        }
    }

    /// <summary>
    /// With every portal known and every wall and tower of the packaged map finished, no two fixed markers overlap. The
    /// outer wall may lie over the camp border.
    /// </summary>
    [Fact]
    public void Markers_WholeMapKnown_NeverOverlap()
    {
        MapContent content = Read(world: Known());
        MapMarker[] markers = [.. content.Markers.Where(predicate: marker => marker.Kind is not "border")
                .OrderBy(keySelector: marker => marker.X)];
        markers.Length.ShouldBe(expected: 1 + 6 + 8 + 8);
        foreach (MapSizes sizes in new[] { MapSizes.Strip, MapSizes.Band })
        {
            for (int index = 1; index < markers.Length; index++)
            {
                double free = MapModel.Window(units: markers[index].X / 1000) - MapModel.Window(
                        units: markers[index - 1].X / 1000) - ((Width(marker: markers[index], sizes: sizes)
                                + Width(marker: markers[index - 1], sizes: sizes)) / 2);
                free.ShouldBeGreaterThanOrEqualTo(expected: 1.6 - 1e-9, customMessage: markers[index].Id);
            }
        }

        static double Width(MapMarker marker, MapSizes sizes)
        {
            return marker.Kind switch
            {
                "wall" => sizes.WallWidth,
                "tower" => sizes.TowerWidth,
                "camp" => (13 + 2) * sizes.Picture,
                _ => (15 + 2) * sizes.Picture,
            };
        }
    }

    /// <summary>
    /// The light line around the camp, a portal and a ruin closes every edge of the packed picture, lies beside the
    /// picture and not on it, and stays inside the strip.
    /// </summary>
    [Theory]
    [InlineData("camp-map")]
    [InlineData("portal-map")]
    [InlineData("portal-map-ruin")]
    public void Outline_PackedPicture_ClosesEveryEdge(string key)
    {
        using var pack = JsonDocument.Parse(json: File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/packs/world.json")));
        int[] part = [.. pack.RootElement.GetProperty(propertyName: "parts").EnumerateArray().Single(predicate: row =>
                row.GetProperty(propertyName: "key").ValueEquals(text: key)).GetProperty(propertyName: "atlasRect")
                .EnumerateArray().Select(selector: number => number.GetInt32())];
        (int width, byte[] rows) = PlantArtTests.Atlas(path: "world/environment.png");
        HashSet<(int x, int y)> picture = [.. from y in Enumerable.Range(start: 0, count: part[3])
                                              from x in Enumerable.Range(start: 0, count: part[2])
                                              where rows[((((part[1] + y) * width) + part[0] + x) * 4) + 3] > 127
                                              select (x, y)];
        ImmutableArray<(int x, int y)> outline = MapOutline.Pixels(width: part[2], height: part[3], opaque: (x, y) =>
                picture.Contains(item: (x, y)));
        outline.Distinct().Count().ShouldBe(expected: outline.Length);
        outline.ShouldNotContain(elementPredicate: place => picture.Contains(item: place));
        HashSet<(int x, int y)> around = [.. picture.SelectMany(selector: Beside)];
        around.ExceptWith(other: picture);
        outline.ToHashSet().SetEquals(other: around).ShouldBeTrue();

        double foot = (ViewPlaces.Strip(view: (ViewPlaces.Width, ViewPlaces.Height)).Height
                + MapSizes.Strip.WallHeight) / 2.0;
        (foot - part[3] + outline.Min(selector: place => place.y)).ShouldBeGreaterThanOrEqualTo(expected: 0);
        (foot - part[3] + outline.Max(selector: place => place.y) + 1).ShouldBeLessThanOrEqualTo(expected: 16);

        static (int x, int y)[] Beside((int x, int y) place)
        {
            return [(place.x, place.y - 1), (place.x - 1, place.y), (place.x + 1, place.y), (place.x, place.y + 1)];
        }
    }

    /// <summary>
    /// A step of a teammate, new ground, a finished wall and a destroyed portal need no new text. A new portal, a new
    /// player, a new name and another state do.
    /// </summary>
    [Fact]
    public void Rows_OnlyNewTexts_ChangeThem()
    {
        CampaignWorld world = World(spans: [(-150_000, 150_000)]) with
        {
            Portals = [Portal(id: "left.portal.1", x: -100_000)],
            Players = [Person(slot: 1, x: 0, own: true), Person(slot: 2, x: 5_000)],
        };
        MapContent rows = Rows(shown: world);
        CampaignWorld[] same =
        [
            world with { Players = [Person(slot: 1, x: 0, own: true), Person(slot: 2, x: 5_016)] },
            world with { Explored = [(-150_000, 200_000)] },
            world with { Sites = [Site(id: "left.wall.1", kind: "Wall", x: -25_000)] },
            world with { Portals = [world.Portals[index: 0] with { Health = 0, DestroyedAt = 9 }] },
        ];
        foreach (CampaignWorld next in same)
        {
            Read(world: next).ShouldNotBe(expected: Read(world: world));
            Rows(shown: next).ShouldBe(expected: rows);
        }

        CampaignWorld[] other =
        [
            world with { Portals = [.. world.Portals, Portal(id: "right.portal.1", x: 100_000)] },
            world with { Players = [Person(slot: 1, x: 0, own: true)] },
            world with { Players = [world.Players[index: 0], Person(slot: 2, x: 5_000) with { Name = "Other" }] },
            world with { Borders = null }, new CampaignWorld(),
        ];
        foreach (CampaignWorld next in other)
        {
            Rows(shown: next).ShouldNotBe(expected: rows);
        }

        static MapContent Rows(CampaignWorld shown)
        {
            return MapModel.Rows(content: Read(world: shown));
        }
    }

    /// <summary>Before the first world, and before the host sent the ground, nothing is on the map.</summary>
    [Fact]
    public void Content_BeforeTheFirstState_IsLoading()
    {
        foreach (CampaignWorld world in new[] { new CampaignWorld(), Known() with { Explored = null },
            Known() with { Exists = false } })
        {
            MapContent content = Read(world: world);
            content.State.ShouldBe(expected: MapState.Loading);
            (content.Spans.IsEmpty, content.Markers.IsEmpty).ShouldBe(expected: (true, true));
            content.ShouldBe(expected: new MapContent());
        }
    }

    /// <summary>The content holds nothing of an earlier world, so a new run starts with a dark map.</summary>
    [Fact]
    public void Content_AfterReset_ForgetsTheOldRun()
    {
        Read(world: Known()).Markers.Length.ShouldBeGreaterThan(expected: 20);
        Read(world: new CampaignWorld()).ShouldBe(expected: new MapContent());
        MapModel.Report(content: Read(world: new CampaignWorld()), open: false).ShouldSatisfyAllConditions(
                report => report.Open.ShouldBeFalse(), report => report.Explored.ShouldBeEmpty(),
                report => report.Markers.ShouldBeEmpty());
    }

    /// <summary>
    /// A world that cannot be drawn makes the map unavailable, without a marker and without an error, and the next good
    /// one is shown again. A guest already refuses an odd number of span ends, so the reader never hands one over.
    /// </summary>
    [Fact]
    public void Content_BrokenSpansOrBorders_IsUnavailable()
    {
        CampaignWorld good = Known();
        CampaignWorld[] broken =
        [
            good with { Explored = [(-5_000, 5_000), (9_000, 8_999)] },
            good with { Explored = [(double.NaN, 5_000)] },
            good with { Explored = [(0, double.PositiveInfinity)] },
            good with { Borders = null },
            good with { Borders = (double.NegativeInfinity, 25_000) },
            good with { Borders = (-25_000, double.NaN) },
        ];
        foreach (CampaignWorld world in broken)
        {
            Read(world: world).ShouldBe(expected: new MapContent { State = MapState.Unavailable });
            Read(world: good).State.ShouldBe(expected: MapState.Ready);
        }

        Read(world: good with { Explored = null }).State.ShouldBe(expected: MapState.Loading);
        const string Odd = "{\"Id\":\"explored\",\"Spans\":[-5000,5000,9000]}";
        Should.Throw<InvalidDataException>(actual: () => CampaignProtocol.ValidateRow(collection: "Explored",
                row: JsonElement.Parse(json: Odd))).Message.ShouldBe(expected: "WIRE_CAMPAIGN_EXPLORED");
        Seen(json: "{\"CampLeft\":-25000,\"CampRight\":25000,\"Explored\":[" + Odd + "]}").Explored
                .ShouldNotBeNull().ShouldBe(expected: [(-5_000, 5_000)]);
    }

    /// <summary>The line below the legend says what the map can show now.</summary>
    [Fact]
    public void Note_EachState_HasItsText()
    {
        (MapState state, string id, string text)[] notes =
        [
            (MapState.Loading, "campaign.map.loading", "Loading the map…"),
            (MapState.Unavailable, "campaign.map.unavailable", "Map unavailable. Close it and press M to try again."),
            (MapState.Ready, "campaign.map.note", "Only explored places are shown. Zombies never appear on the map."),
        ];
        FoundationCampCopy copy = Copy(file: "en.json", id: "TXT-01");
        foreach ((MapState state, string id, string text) in notes)
        {
            MapModel.Note(content: new MapContent { State = state }).ShouldBe(expected: id);
            copy.Text(id: id).ShouldBe(expected: text);
        }
    }

    /// <summary>What happened while the map was closed is on it when it opens again.</summary>
    [Fact]
    public void Content_MapOpensAgain_ShowsTheCurrentWorld()
    {
        CampaignWorld before = World(spans: [(-30_000, 110_000)]) with
        {
            Portals = [Portal(id: "right.portal.1", x: 100_000)],
        };
        CampaignWorld after = before with
        {
            Explored = [(-120_000, 110_000)],
            Portals = [Portal(id: "left.portal.1", x: -100_000), before.Portals[index: 0] with { DestroyedAt = 7 }],
        };
        var workspace = new CampaignWorkspace(panels: new NoPanels(), interrupt: () => { });
        MapContent opened = Frame(world: before);
        MapContent closed = Frame(world: before);
        MapContent again = Frame(world: after);
        workspace.MapOpen.ShouldBeTrue();
        opened.ShouldBe(expected: closed);
        again.ShouldBe(expected: Read(world: after));
        again.Markers.Where(predicate: marker => marker.Kind is "portal" or "ruin").Select(selector: marker =>
                (marker.Kind, marker.Id)).ShouldBe(expected: [("portal", "left.portal.1"), ("ruin", "right.portal.1")]);

        MapContent Frame(CampaignWorld world)
        {
            var frame = new CampaignViewFrame
            {
                World = world,
                Survivor = "survivor-01",
                Generation = 7,
                Connected = true,
            };
            workspace.Observe(frame: frame);
            workspace.Handle(command: KingdomZombies.Foundation.InputWorkspaceCommand.Map).ShouldBeTrue();
            return MapModel.Read(frame: frame with { MapOpen = workspace.MapOpen });
        }
    }

    /// <summary>A driver reads exactly the markers and spans that are drawn.</summary>
    [Fact]
    public void Report_ReadyMap_ListsTheDrawnMarkers()
    {
        MapContent content = Read(world: Known() with
        {
            Explored = [(-300_000, -10_000), (-9_000, 300_000)],
            Players = [Person(slot: 1, x: 100, own: true), Person(slot: 2, x: 200)],
        });
        foreach (bool open in new[] { false, true })
        {
            MapReport report = MapModel.Report(content: content, open: open);
            report.Open.ShouldBe(expected: open);
            report.Explored.ShouldBe(expected: [-300_000, -10_000, -9_000, 300_000]);
            report.Markers.Select(selector: marker => (marker.Kind, marker.Id, marker.X)).ShouldBe(expected:
                    content.Markers.Select(selector: marker => (marker.Kind, marker.Id, marker.X)));
            string text = JsonSerializer.Serialize(value: report);
            text.ShouldContain(expected: "player-2");
            text.ShouldNotContain(expected: "Name");
        }
    }

    /// <summary>
    /// Two of the six portals are known. Even when a host sends the rows of all six, no report, marker or text names
    /// one of the other four, says how many there are or where they stand.
    /// </summary>
    [Fact]
    public void Report_UnknownPortal_IsNowhere()
    {
        CampaignWorld whole = Known();
        CampaignWorld filtered = whole with
        {
            Explored = [(-124_000, 124_000)],
            Portals = [.. whole.Portals.Where(predicate: portal => Math.Abs(value: portal.X) == 100_000)],
        };
        filtered.Portals.Length.ShouldBe(expected: 2);
        MapContent content = Read(world: filtered);
        Read(world: filtered with { Portals = whole.Portals }).ShouldBe(expected: content);
        foreach ((string file, string id) in new[] { ("en.json", "TXT-01"), ("expanded.json", "TXT-02") })
        {
            FoundationCampCopy copy = Copy(file: file, id: id);
            string shown = string.Join(separator: "\n", values: Texts(copy: copy, content: content))
                    + JsonSerializer.Serialize(value: MapModel.Report(content: content, open: true))
                    + string.Join(separator: "\n", values: content.Markers);
            shown.ShouldContain(expected: "Portal 1 (left");
            shown.ShouldContain(expected: "right.portal.1");
            foreach (PortalRow hidden in whole.Portals.Except(second: filtered.Portals))
            {
                shown.ShouldNotContain(expected: hidden.Id);
                shown.ShouldNotContain(expected: MapModel.PortalName(copy: copy, portal: hidden.Id));
                shown.ShouldNotContain(expected: hidden.X.ToString(provider: CultureInfo.InvariantCulture));
            }

            shown.ShouldNotContain(expected: "?");
            Texts(copy: copy, content: content).Length.ShouldBe(expected: 2 + 9 + 1);
        }
    }

    /// <summary>
    /// A real camp with 40 zombies, corpses, animals, loot and a squad on its way has the same map as the same camp
    /// without them.
    /// </summary>
    [Fact]
    public void Content_ZombiesAndSquads_LeaveNoMark()
    {
        FoundationSession session = CampCoherenceTests.Populated(read: CampCoherenceTests.Packaged);
        HostileRowsTests.Crowd(session: session, zombies: 40, corpses: 8, survivors: 100);
        (FoundationSnapshot roster, JsonElement sent) = session.ReadRunPublic().ShouldNotBeNull();
        JsonObject world = JsonNode.Parse(json: sent.GetRawText()).ShouldNotBeNull().AsObject();
        JsonObject rally = Row(name: "Rallies");
        rally[propertyName: "State"] = "Out";
        rally[propertyName: "Order"] = "order-1";
        rally[propertyName: "Out"] = 8;
        Row(name: "Hostiles");
        MapContent full = Content();
        full.Markers.Length.ShouldBeGreaterThan(expected: 10);
        full.Markers.ShouldAllBe(elementPredicate: marker => marker.Kind == "border" || marker.Kind == "camp"
                || marker.Kind == "tower" || marker.Kind == "wall" || marker.Kind == "portal"
                || marker.Kind == "ruin" || marker.Kind == "player");
        foreach (string name in new[] { "Hostiles", "Bodies", "Loot", "Wildlife", "Rallies" })
        {
            world[propertyName: name].ShouldNotBeNull().AsArray().Count.ShouldBeGreaterThan(expected: 0,
                    customMessage: name);
        }

        foreach (string name in new[] { "Hostiles", "Corpses", "Bodies", "Loot", "Wildlife", "Plants", "Rallies",
            "Guards", "People", "Arrows", "Spits", "Impacts" })
        {
            world[propertyName: name] = new JsonArray();
        }

        Content().ShouldBe(expected: full);

        JsonObject Row(string name)
        {
            return world[propertyName: name].ShouldNotBeNull().AsArray()[index: 0].ShouldNotBeNull().AsObject();
        }

        MapContent Content()
        {
            return Read(world: CampaignWorld.Read(readback: new FoundationRunReadback(roster: roster,
                    world: JsonElement.Parse(json: world.ToJsonString()), views: [], feedback: null),
                    binding: "local"));
        }
    }

    /// <summary>A spectator has the content of a player; only the mark of the own token is missing.</summary>
    [Fact]
    public void Content_Spectator_EqualsAPlayer()
    {
        FoundationSession session = CampCoherenceTests.Populated(read: CampCoherenceTests.Packaged);
        HostileRowsTests.Explore(session: session);
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        var readback = new FoundationRunReadback(roster: roster, world: world, views: [], feedback: null);
        MapContent player = MapModel.Read(frame: new CampaignViewFrame
        {
            World = CampaignWorld.Read(readback: readback, binding: "local"),
            Survivor = "survivor-01",
            Generation = 1,
        });
        MapContent spectator = MapModel.Read(frame: new CampaignViewFrame
        {
            World = CampaignWorld.Read(readback: readback, binding: "somebody else"),
            Spectator = true,
            MapOpen = true,
        });
        player.Markers.Count(predicate: marker => marker.Own).ShouldBe(expected: 1);
        spectator.ShouldBe(expected: player with
        {
            Markers = [.. player.Markers.Select(selector: marker => marker with { Own = false })],
        });
    }

    /// <summary>A place outside the map, a number that is not finite and an unknown ID give no marker.</summary>
    [Fact]
    public void Markers_UnknownIdOrPlace_AreLeftOut()
    {
        double[] places = [320_001, -320_001, double.NaN, double.PositiveInfinity, double.NegativeInfinity];
        string[] ids = ["", "portal", "left.portal", "left.portal.", "left.portal.x", "left.portal.0",
            "left.portal.-1", "left.gate.1", "middle.portal.1", "left.portal.1.2", "left.portal.99999999999"];
        MapContent content = Read(world: World(spans: [(-1e9, 1e9)]) with
        {
            Portals = [.. places.Select(selector: x => Portal(id: "left.portal.1", x: x)),
                .. ids.Select(selector: id => Portal(id: id, x: 0)), Portal(id: "right.portal.3", x: 320_000)],
            Sites = [.. places.Select(selector: x => Site(id: "left.wall.1", kind: "Wall", x: x)),
                Site(id: "", kind: "Tower", x: 0), Site(id: "left.tower.1", kind: "Hut", x: 0)],
            Players = [.. places.Select(selector: x => Person(slot: 1, x: x)), Person(slot: 0, x: 0),
                Person(slot: 5, x: 0), Person(slot: 2, x: -320_000), Person(slot: 2, x: 5)],
        });
        content.State.ShouldBe(expected: MapState.Ready);
        content.Markers.Where(predicate: marker => marker.Kind is not ("border" or "camp")).Select(selector: marker =>
                (marker.Id, marker.X)).ShouldBe(expected: [("right.portal.3", 320_000), ("player-2", -320_000)]);
        Read(world: World() with { Borders = (-330_000, 25_000) }).Markers.Select(selector: marker => marker.Id)
                .ShouldBe(expected: ["border-right", "camp"]);
    }

    private static MapContent Read(CampaignWorld world)
    {
        return MapModel.Read(frame: new CampaignViewFrame { World = world });
    }

    private static string[] Kinds(MapContent content)
    {
        return [.. content.Markers.Select(selector: marker => marker.Kind)];
    }

    /// <summary>Builds a world with a camp; without other spans the whole ground is explored.</summary>
    private static CampaignWorld World(params ImmutableArray<(double from, double to)> spans)
    {
        return new CampaignWorld
        {
            Exists = true,
            Borders = (-25_000, 25_000),
            Explored = spans.IsEmpty ? [(-320_000, 320_000)] : spans,
        };
    }

    private static PortalRow Portal(string id, double x)
    {
        return new PortalRow { Id = id, X = x, Health = 2_500, Maximum = 2_500 };
    }

    private static CampaignSite Site(string id, string kind, double x, string state = "Completed")
    {
        return new CampaignSite { Id = id, Kind = kind, Side = x < 0 ? "Left" : "Right", X = x, State = state };
    }

    private static CampaignPlayer Person(int slot, double x, bool own = false)
    {
        return new CampaignPlayer
        {
            Slot = slot,
            Name = FormattableString.Invariant(formattable: $"Name {slot}"),
            SurvivorId = FormattableString.Invariant(formattable: $"survivor-{slot:D2}"),
            X = x,
            Own = own,
        };
    }

    /// <summary>Places players of a slot and a place in units on the strip.</summary>
    private static ImmutableArray<MapToken> Tokens((int slot, double units)[] places, int own = 0)
    {
        MapContent content = Read(world: World() with
        {
            Players = [.. places.Select(selector: place => Person(slot: place.slot, x: place.units * 1000,
                    own: place.slot == own))],
        });
        return MapModel.Tokens(players: [.. content.Markers.Where(predicate: marker => marker.Kind is "player")],
                left: 24, right: 1256);
    }

    /// <summary>Builds the packaged map with every portal known and every wall and tower finished.</summary>
    private static CampaignWorld Known()
    {
        using var map = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/world/map.json")));
        return World() with
        {
            Portals = [.. Places(name: "portals").Select(selector: place => Portal(id: place.id, x: place.x))],
            Sites = [.. Places(name: "walls").Select(selector: place => Site(id: place.id, kind: "Wall", x: place.x)),
                .. Places(name: "towers").Select(selector: place => Site(id: place.id, kind: "Tower", x: place.x))],
        };

        IEnumerable<(string id, double x)> Places(string name)
        {
            return map.RootElement.GetProperty(propertyName: name).EnumerateArray().Select(selector: row =>
                    (row.GetProperty(propertyName: "id").GetString() ?? "",
                        row.GetProperty(propertyName: "x").GetDouble() * 1000));
        }
    }

    private static CampaignWorld Seen(string json)
    {
        FoundationSnapshot roster = SurvivorsMeleeTests.Start().ReadRunPublic().ShouldNotBeNull().roster;
        return CampaignWorld.Read(readback: new FoundationRunReadback(roster: roster, world: JsonElement.Parse(
                json: json), views: [], feedback: null), binding: "local");
    }

    private static FoundationCampCopy Copy(string file, string id)
    {
        return FoundationCampCopy.Parse(catalog: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/" + file)), catalogId: id);
    }

    /// <summary>Gets every text below the header that the large map shows for a content.</summary>
    private static string[] Texts(FoundationCampCopy copy, MapContent content)
    {
        return
        [
            .. content.Markers.Where(predicate: marker => marker.Kind is "portal" or "ruin").Select(selector: marker =>
                    MapModel.PortalName(copy: copy, portal: marker.Id)),
            .. MapModel.Lanes(content: content).Select(selector: lane => MapModel.LaneName(copy: copy, player: lane)),
            .. MapModel.Legend.Select(selector: entry => copy.Text(id: entry.text)),
            copy.Text(id: MapModel.Note(content: content)),
        ];
    }

    /// <summary>The panels of a run in which no panel is open.</summary>
    private sealed class NoPanels : KingdomZombies.Foundation.IInputWorkspace
    {
        public bool CapturesWorld => false;

        public bool Handle(KingdomZombies.Foundation.InputWorkspaceCommand command)
        {
            return false;
        }
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Campaign;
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
}

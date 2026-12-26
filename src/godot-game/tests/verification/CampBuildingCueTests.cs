using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the rules of what the buildings show in the world (specification 17.9): the saw makes whole strokes, a label
/// says how many people are inside, and the buildings stand between the plants and the characters.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBuildingCueTests
{
    /// <summary>
    /// The saw makes whole strokes: work that begins in the middle of a cycle waits for the next one, and work that
    /// ends in the middle lets the stroke end.
    /// </summary>
    [Fact]
    public void Saw_MakesWholeStrokes()
    {
        var strokes = new CampSawStrokes();
        foreach ((long elapsed, bool working, bool runs) in new[]
        {
            (0L, false, false), (300, true, false), (799, true, false), (800, true, true), (1500, false, true),
            (1599, false, true), (1600, false, false), (1900, true, false), (2400, true, true), (3200, true, true),
        })
        {
            strokes.Runs(id: Sawmill, working: working, elapsed: elapsed, cycleMilliseconds: 800)
                    .ShouldBe(expected: runs, customMessage: "at " + elapsed);
        }
    }

    /// <summary>
    /// A sawmill that a player sees for the first time in the middle of a stroke waits for the next one, and at the
    /// first moment of a cycle it starts. Each sawmill has strokes of its own.
    /// </summary>
    [Fact]
    public void Saw_SeenForTheFirstTime_StartsWithAWholeStroke()
    {
        var strokes = new CampSawStrokes();
        strokes.Runs(id: "a", working: true, elapsed: 800, cycleMilliseconds: 800).ShouldBeTrue();
        strokes.Runs(id: "b", working: true, elapsed: 801, cycleMilliseconds: 800).ShouldBeFalse();
        strokes.Runs(id: "a", working: true, elapsed: 801, cycleMilliseconds: 800).ShouldBeTrue();
        strokes.Runs(id: "b", working: true, elapsed: 1600, cycleMilliseconds: 800).ShouldBeTrue();
        CampSawStrokes.Cycle(elapsed: -5, cycleMilliseconds: 800).ShouldBe(expected: 0);
        CampSawStrokes.Cycle(elapsed: 1599, cycleMilliseconds: 800).ShouldBe(expected: 1);
    }

    /// <summary>
    /// The drawn frame follows the flag of the Works row and the strokes. A workshop that works has no such picture.
    /// </summary>
    [Fact]
    public void Saw_Picture_FollowsTheWorksRow()
    {
        CampBuildingArt art = CampWorldCueTests.Packaged().Buildings.ShouldNotBeNull();
        var strokes = new CampSawStrokes();
        CampCueSite site = Site(id: Sawmill, kind: "Sawmill");
        foreach ((long elapsed, bool working, string? key) in new[]
        {
            (1000L, true, (string?)null), (1600, true, "sawmill-1-working-0"), (1950, true, "sawmill-1-working-3"),
            (2300, false, "sawmill-1-working-7"), (2400, false, null),
        })
        {
            CampArtPart? part = strokes.Picture(site: site, buildings: art, scene: Scene(elapsed: elapsed, id: Sawmill,
                    working: working));
            (part?.Key).ShouldBe(expected: key, customMessage: "at " + elapsed);
        }

        strokes.Picture(site: site, buildings: null, scene: Scene(elapsed: 3200, id: Sawmill, working: true))
                .ShouldBeNull();
        strokes.Picture(site: Site(id: Workshop, kind: "Workshop"), buildings: art, scene: Scene(elapsed: 3200,
                id: Workshop, working: true)).ShouldBeNull();
    }

    /// <summary>
    /// The label says the number of people inside. It stands in the middle over the building, 8 px above the picture
    /// and never lower than the name of a player in front of it.
    /// </summary>
    [Theory]
    [InlineData("main", "Main", 1, 352)]
    [InlineData("main", "Main", 2, 349)]
    [InlineData("main", "Main", 3, 349)]
    [InlineData(Barracks, "Barracks", 1, 352)]
    [InlineData(Barracks, "Barracks", 2, 352)]
    [InlineData(Barracks, "Barracks", 3, 352)]
    [InlineData(Sawmill, "Sawmill", 1, 352)]
    [InlineData(Sawmill, "Sawmill", 2, 352)]
    [InlineData(Sawmill, "Sawmill", 3, 352)]
    public void Label_StandsOverItsBuilding(string id, string kind, int tier, int top)
    {
        CampInsideLabel label = Labels(world: World(sites: [(id, kind, -6700, tier, 12)])).ShouldHaveSingleItem();
        (label.Key, label.Subject, label.Count, label.Text).ShouldBe(expected: ("Inside:" + id, id, 12,
                "People inside 12"));
        label.Frame.ShouldBe(expected: new Rect(x: 292, y: top, width: 160, height: 28));
    }

    /// <summary>
    /// An empty building has no label, and neither has a workshop, because nobody goes inside it. A label that does
    /// not fit on the screen goes away together with its building.
    /// </summary>
    [Fact]
    public void Label_NobodyInsideOrOffTheScreen_IsNotThere()
    {
        Labels(world: World(sites: [("main", "Main", 0, 1, 0), (Workshop, "Workshop", 6600, 1, null)]))
                .ShouldBeEmpty();
        foreach ((long x, int labels) in new[] { (-13_400L, 1), (-13_425, 0), (13_400, 1), (13_425, 0) })
        {
            Labels(world: World(sites: [("main", "Main", x, 1, 3)])).Length.ShouldBe(expected: labels,
                    customMessage: "at " + x);
        }
    }

    /// <summary>
    /// A label moves up over a cue, over the name of a player and over another label, with 4 px between them. It never
    /// leaves the box of the cues.
    /// </summary>
    [Fact]
    public void Label_PlaceIsTaken_MovesUp()
    {
        JsonElement world = World(sites: [(Barracks, "Barracks", -6700, 1, 2)]);
        Labels(world: world, taken: [new Rect(x: 300, y: 360, width: 100, height: 20)]).ShouldHaveSingleItem()
                .Frame.Y.ShouldBe(expected: 328);
        Labels(world: world, taken: [new Rect(x: 460, y: 360, width: 100, height: 20)]).ShouldHaveSingleItem()
                .Frame.Y.ShouldBe(expected: 352);
        Labels(world: world, taken: [new Rect(x: 300, y: 140, width: 100, height: 240)]).ShouldHaveSingleItem()
                .Frame.Y.ShouldBe(expected: 136);
        ImmutableArray<CampInsideLabel> two = Labels(world: World(sites:
                [(Barracks, "Barracks", -3000, 1, 2), ("main", "Main", 0, 1, 4)]));
        two.Select(selector: label => label.Frame.Y).ShouldBe(expected: [352, 320]);
        two[0].Frame.Intersects(other: two[1].Frame).ShouldBeFalse();
    }

    /// <summary>
    /// The three buildings stand in front of the plants and behind the characters. The main building, the walls and
    /// the towers stay behind the plants.
    /// </summary>
    [Fact]
    public void Layers_BuildingsStandBetweenPlantsAndCharacters()
    {
        const int Plants = 3;
        const int Zombies = 5;
        foreach (string kind in (string[])["Barracks", "Sawmill", "Workshop"])
        {
            CampWorldLayer.Of(kind: kind).ShouldBeGreaterThan(expected: Plants, customMessage: kind);
            CampWorldLayer.Of(kind: kind).ShouldBeLessThan(expected: Zombies, customMessage: kind);
        }

        foreach (string kind in (string[])["Main", "Wall", "Tower"])
        {
            CampWorldLayer.Of(kind: kind).ShouldBe(expected: 0, customMessage: kind);
        }

        CampWorldLayer.Ground.ShouldBe(expected: 4);
        CampWorldLayer.StuckArrows.ShouldBe(expected: Zombies);
    }

    private const string Barracks = "left.barracks.1";
    private const string Sawmill = "right.sawmill.1";
    private const string Workshop = "right.workshop.1";

    private static CampCueSite Site(string id, string kind)
    {
        return new CampCueSite(id: id, kind: kind, side: "Right", x: 13_100, tier: 1, state: "Completed", health: 250,
                maximum: 250, order: null, orderTier: null, workDone: null, workTotal: null, workers: 0,
                waiting: null);
    }

    private static CampWorldScene Scene(long elapsed, string id, bool working)
    {
        return new CampWorldScene(origin: 0, ground: 0, elapsed: elapsed)
        {
            Works = [new CampWorksRow { Id = id, Kind = "Sawmill", Working = working }],
        };
    }

    /// <summary>Makes a world with these buildings, each with its Works row; the origin is in its middle.</summary>
    private static JsonElement World(params (string id, string kind, long x, int tier, int? inside)[] sites)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            OriginX = 0L,
            Sites = sites.Select(selector: site => With(row: Fixture.Site(id: site.id, kind: site.kind, x: site.x),
                    name: "Tier", value: site.tier)),
            Works = sites.Select(selector: site => With(row: Fixture.Works(id: site.id, kind: site.kind),
                    name: "Inside", value: site.inside)),
        });
    }

    private static JsonNode With(JsonElement row, string name, int? value)
    {
        JsonNode node = JsonNode.Parse(json: row.GetRawText()).ShouldNotBeNull();
        node[name] = value;
        return node;
    }

    /// <summary>Builds the labels of a screen 1280 px wide whose middle is the origin of the world.</summary>
    private static ImmutableArray<CampInsideLabel> Labels(JsonElement world, IEnumerable<Rect>? taken = null)
    {
        return CampInsideLabel.Build(copy: Fixture.English, world: world, worldOffsetX: 640, viewportWidth: 1280,
                art: CampWorldCueTests.Packaged(), taken: taken ?? []);
    }
}

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the DT-09 travel limit and the live camp border on the authored wall positions.</summary>
[Trait("Tier", "1")]
public sealed class Phase07WorldTests
{
    /// <summary>The Core limit, the DT-09 edges, the Godot copies, both pixel scales and the ground agree.</summary>
    [Fact]
    public void TravelLimit_DesignEdges_MatchEveryLayer()
    {
        RunCampDefinitions.SiteMap sites = RunDefinitions.Default.Camp.Sites;
        Limit.ShouldBe(expected: 320_000);
        (-sites.LeftEdgeSubunits).ShouldBe(expected: Limit);
        sites.RightEdgeSubunits.ShouldBe(expected: Limit);
        FoundationSpectator.TravelLimitSubunits.ShouldBe(expected: Limit);
        FoundationSpectator.CameraLimitPixels.ShouldBe(expected: 4480d);
        byte[] map = Phase06LoadTests.Resource(path: MapSitesPath,
                limit: FoundationSession.RequiredRunResources.maximumBytes);
        byte[] art = File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/world/map.json"));
        foreach (byte[] document in new[] { map, art })
        {
            int authored = JsonNode.Parse(utf8Json: document).ShouldNotBeNull()["pixelsPerUnit"].ShouldNotBeNull()
                    .GetValue<int>();
            (authored * FoundationSpectator.AuthoredArtScale).ShouldBe(expected: FoundationSpectator.PixelsPerUnit);
        }

        string edge = (Limit * FoundationSpectator.PixelsPerUnit / RunWorld.SubunitsPerUnit)
                .ToString(provider: CultureInfo.InvariantCulture);
        string[] scene = File.ReadAllLines(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/foundation/FoundationWorld.tscn"));
        NodeLine(scene: scene, node: "[node name=\"Ground\" type=\"Polygon2D\" parent=\".\"]").ShouldBe(
                expected: "polygon = PackedVector2Array(-" + edge + ", 540, " + edge + ", 540, " + edge + ", 720, -"
                        + edge + ", 720)");
        NodeLine(scene: scene, node: "[node name=\"GroundLine\" type=\"Line2D\" parent=\".\"]").ShouldBe(
                expected: "points = PackedVector2Array(-" + edge + ", 540, " + edge + ", 540)");
    }

    /// <summary>Hostile placement and the run snapshot accept the exact limit and reject one subunit beyond.</summary>
    [Fact]
    public void TravelLimit_SnapshotAndPlacement_AcceptEdgesOnly()
    {
        FoundationSession session = Session(world: World());
        foreach ((string id, long position) in new[] { ("left-edge", -Limit), ("right-edge", Limit) })
        {
            FoundationSession.RunPublication before = Root(session: session);
            session.TryAddHostile(id: id + "-beyond", position: position + Math.Sign(value: position), facing: -1,
                    health: 100).ShouldBeFalse();
            Root(session: session).ShouldBeSameAs(expected: before);
            session.TryAddHostile(id: id, position: position, facing: -1, health: 100).ShouldBeTrue();
        }

        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = Session(world: World());
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.Population.Survivors.Where(predicate: survivor => survivor.Hostile)
                .Select(selector: survivor => survivor.PositionSubunitsExact).Order()
                .ShouldBe(expected: [-Limit, Limit]);
        foreach ((string id, long beyond) in new[] { ("right-edge", Limit + 1), ("left-edge", -Limit - 1) })
        {
            Edit(session: restored, mutate: root => Survivor(root: root, id: id)["Position"] = beyond)
                    .ShouldBeFalse();
        }

        Edit(session: restored, mutate: root => Survivor(root: root, id: "right-edge")["Position"] = Limit)
                .ShouldBeTrue();
    }

    /// <summary>Packaged DT-09 edges that disagree with the compiled limit stop the session before it starts.</summary>
    [Fact]
    public void TravelLimit_MismatchedDesignEdges_RejectSessionStart()
    {
        Should.Throw<InvalidDataException>(actual: () => FoundationSession.CreateFromResources(sessionId: "world",
                playerId: "player", actorId: "actor", read: (path, limit) =>
                {
                    byte[] bytes = Phase06LoadTests.Resource(path: path, limit: limit);
                    if (!StringComparer.Ordinal.Equals(x: path, y: MapSitesPath))
                    {
                        return bytes;
                    }

                    JsonNode map = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull();
                    map["edges"] = new JsonArray(items: [-319, 320]);
                    return Encoding.UTF8.GetBytes(s: map.ToJsonString());
                })).Message.ShouldBe(expected: "RUN_WORLD_EDGES");
    }

    /// <summary>Both borders and the 12 u danger distance include their exact boundary subunit.</summary>
    [Fact]
    public void Phase07_E005_BorderAndDangerAreInclusive()
    {
        RunWorld.Defense[] walls = [Wall(id: "left.wall.1"), Wall(id: "right.wall.1")];
        FoundationSession session = Session(world: World());
        session.TryReplaceRunWorld(candidate: World(defenses: walls)).ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: (-25_000L, 25_000L));
        Probe(session: session, read: world => new[]
        {
            world.Safety(actor: Point(x: -25_000)).insideCamp, world.Safety(actor: Point(x: -25_001)).insideCamp,
            world.Safety(actor: Point(x: 25_000)).insideCamp, world.Safety(actor: Point(x: 25_001)).insideCamp,
            world.SafeGroundRest(x: -25_000m), world.SafeGroundRest(x: -25_000.001m),
            world.SafeGroundRest(x: 25_000m), world.SafeGroundRest(x: 25_000.001m),
        }).ShouldBe(expected: [true, false, true, false, true, false, true, false]);

        foreach ((long hostile, bool safe) in new[] { (-13_000L, false), (-12_999L, true) })
        {
            session.TryReplaceRunWorld(candidate: World(defenses: walls,
                    hostiles: [new RunWorld.Hostile(id: "hostile", contact: Point(x: hostile))])).ShouldBeTrue();
            Probe(session: session, read: world => (world.Safety(actor: Point(x: -25_000)).safeDistance,
                    world.SafeGroundRest(x: -25_000m))).ShouldBe(expected: (safe, safe));
            Borders(session: session).ShouldBe(expected: (-25_000L, 25_000L));
        }
    }

    /// <summary>Towers, frames and destroyed walls never set a border; co-located walls stay distinct.</summary>
    [Fact]
    public void Phase07_E006_TowersFramesAndCoLocatedWallsStayDistinct()
    {
        RunWorld.Defense[] beside = [Tower(id: "left.tower.1"), Tower(id: "left.tower.2"),
            Tower(id: "right.tower.1"), Tower(id: "right.tower.2"),
            Wall(id: "left.wall.2", completed: false),
            Wall(id: "left.wall.2.ruin", living: false, site: "left.wall.2")];
        RunWorld.Defense first = Wall(id: "left.wall.1");
        RunWorld.Defense twin = Wall(id: "left.wall.1.twin", site: "left.wall.1");
        FoundationSession session = Session(world: World(defenses: [.. beside, first, twin]));
        Borders(session: session).ShouldBe(expected: (-25_000L, 12_000L));
        session.TryReplaceRunWorld(candidate: World(defenses: [.. beside, Destroyed(wall: first), twin]))
                .ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: (-25_000L, 12_000L));
        RunWorld bare = World(defenses: [.. beside, Destroyed(wall: first), Destroyed(wall: twin)]);
        session.TryReplaceRunWorld(candidate: bare).ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
    }

    /// <summary>A side without a completed living wall uses the refuge independently of the other side.</summary>
    [Fact]
    public void Phase07_E007_NoLivingWallFallsBackToTheRefuge()
    {
        FoundationSession session = Session(world: World());
        Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
        session.TryReplaceRunWorld(candidate: World(defenses: [Tower(id: "left.tower.1"),
            Tower(id: "right.tower.2"), Wall(id: "right.wall.1", completed: false),
            Wall(id: "left.wall.1", living: false)])).ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
        session.TryReplaceRunWorld(candidate: World(defenses: [Wall(id: "right.wall.1")])).ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: (-12_000L, 25_000L));
        session.TryReplaceRunWorld(candidate: World(defenses: [Wall(id: "left.wall.2")])).ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: (-75_000L, 12_000L));
    }

    /// <summary>Fallback runs outer wall, surviving inner wall, then refuge, for any defense order.</summary>
    [Fact]
    public void Phase07_E008_FallbackRunsOuterToInnerToRefuge()
    {
        RunWorld.Defense outer = Wall(id: "left.wall.2");
        RunWorld.Defense inner = Wall(id: "left.wall.1");
        RunWorld.Defense right = Wall(id: "right.wall.1");
        FoundationSession session = Session(world: World());
        foreach (RunWorld.Defense[] order in new[] { new[] { outer, inner, right }, [inner, right, outer],
            [right, outer, inner] })
        {
            session.TryReplaceRunWorld(candidate: World(defenses: order)).ShouldBeTrue();
            Borders(session: session).ShouldBe(expected: (-75_000L, 25_000L));
        }

        (RunWorld.Defense[] defenses, long left)[] steps =
        [
            ([Destroyed(wall: outer), inner, right], -25_000L),
            ([Destroyed(wall: outer), Destroyed(wall: inner), right], -12_000L),
            ([outer, Destroyed(wall: inner), right], -75_000L),
        ];
        foreach ((RunWorld.Defense[] defenses, long left) in steps)
        {
            session.TryReplaceRunWorld(candidate: World(defenses: defenses)).ShouldBeTrue();
            Borders(session: session).ShouldBe(expected: (left, 25_000L));
        }
    }

    /// <summary>Positive health decides a living wall, and membership compares exact subunits.</summary>
    [Fact]
    public void Phase07_E009_PositiveHealthAndExactSubunitsDecideTheBorder()
    {
        FoundationSession session = Session(world: World(defenses: [Wall(id: "left.wall.2", health: 0.001m)]));
        Borders(session: session).ShouldBe(expected: (-75_000L, 12_000L));
        Probe(session: session, read: world => (world.SafeGroundRest(x: -75_000m),
                world.SafeGroundRest(x: -75_000.001m))).ShouldBe(expected: (true, false));
        session.TryReplaceRunWorld(candidate: World(defenses: [Wall(id: "left.wall.2", living: false)]))
                .ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));

        FoundationSnapshot snapshot = session.Snapshot;
        FoundationSession.RunPublication before = Root(session: session);
        var zero = new RunWorld.Defense(id: "left.wall.2", contact: Point(x: SiteX(id: "left.wall.2")),
                completed: true, living: true, isWall: true, health: 0);
        session.TryReplaceRunWorld(candidate: World(defenses: [zero])).ShouldBeFalse();
        session.Snapshot.ShouldBeSameAs(expected: snapshot);
        Root(session: session).ShouldBeSameAs(expected: before);
        Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
    }

    /// <summary>Idle steps, a day boundary, republication, repeated loss and a restore keep the same border.</summary>
    [Fact]
    public void Phase07_E010_RepeatedPublicationKeepsTheSameBorder()
    {
        RunWorld.Defense[] defenses = [Wall(id: "left.wall.1"), Wall(id: "left.wall.2"), Wall(id: "right.wall.1"),
            Destroyed(wall: Wall(id: "right.wall.2"))];
        FoundationSession session = Session(world: World(defenses: defenses));
        (long, long) expected = (-75_000L, 25_000L);
        Borders(session: session).ShouldBe(expected: expected);
        session.Step(elapsedMilliseconds: 0);
        Borders(session: session).ShouldBe(expected: expected);
        foreach (long step in new[] { 299_999L, 300_000L, 2L })
        {
            session.Step(elapsedMilliseconds: step);
            Borders(session: session).ShouldBe(expected: expected);
        }

        session.LocalWorld.elapsedMilliseconds.ShouldBe(expected: 600_001);
        session.TryReplaceRunWorld(candidate: World(defenses: [.. defenses.Reverse()])).ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: expected);
        session.TryReplaceRunWorld(candidate: World(defenses: [.. defenses.Take(count: 3),
            Destroyed(wall: defenses[3])])).ShouldBeTrue();
        Borders(session: session).ShouldBe(expected: expected);
        FoundationSession restored = Session(world: World());
        restored.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        Borders(session: restored).ShouldBe(expected: expected);
    }

    /// <summary>Outer wall losses converge in either order, and a same-step double hit breaks one wall once.</summary>
    [Fact]
    public void Phase07_E011_ConcurrentWallLossesConvergeInOneOrder()
    {
        RunWorld.Defense[] walls = [Wall(id: "left.wall.1"), Wall(id: "left.wall.2"), Wall(id: "right.wall.1"),
            Wall(id: "right.wall.2")];
        foreach (string[] order in new[] { new[] { "left.wall.2", "right.wall.2" }, ["right.wall.2", "left.wall.2"] })
        {
            FoundationSession session = Session(world: World(defenses: walls));
            foreach (string id in order)
            {
                RunWorld current = Live(session: session);
                RunWorld.Defense wall = current.Defenses.Single(predicate: item =>
                        StringComparer.Ordinal.Equals(x: item.Id, y: id));
                session.TryReplaceRunWorld(candidate: current.WithDefenses(defenses: current.Defenses.Replace(
                        oldValue: wall, newValue: Destroyed(wall: wall)))).ShouldBeTrue();
                Header(session: session).ShouldBe(expected: Live(session: session).CampBorders);
            }

            Borders(session: session).ShouldBe(expected: (-25_000L, 25_000L));
        }

        CheckSameStepDoubleHit();
    }

    private const long Limit = RunWorld.TravelLimitSubunits;
    private const string MapSitesPath = "content/config/map-sites.json";

    private static void CheckSameStepDoubleHit()
    {
        FoundationSession session = Phase06MeleeTests.Start(world: World(defenses: [Wall(id: "right.wall.1"),
            Wall(id: "right.wall.2", health: 22)]));
        long left = Borders(session: session).left;
        Borders(session: session).right.ShouldBe(expected: 75_000);
        foreach (string archer in new[] { "archer-a", "archer-b" })
        {
            Phase06MeleeTests.Enemy(session: session, id: archer, x: 90_000);
            _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: archer);
            _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: archer,
                    quantity: 3);
        }

        foreach (string archer in new[] { "archer-a", "archer-b" })
        {
            session.AttackUncontrolled(survivorId: archer, sequence: 1, aim: new RunCombat.Aim(x: 0, y: 0)).Status
                    .ShouldBe(expected: RunCombat.Status.Accepted);
        }

        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = session.UnderInventoryAuthority(action: root => root?.Combat.Impacts)
                .ShouldNotBeNull().ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId, impact.Damage).ShouldBe(expected: (RunProjectiles.Kind.Defense,
                "right.wall.2", 22m));
        Live(session: session).Defenses.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                y: "right.wall.2")).Living.ShouldBeFalse();
        Borders(session: session).ShouldBe(expected: (left, 25_000L));
    }

    private static FoundationSession Session(RunWorld world)
    {
        return new FoundationSession(sessionId: "world", playerId: "player", actorId: "actor", world: world);
    }

    private static RunWorld World(RunWorld.Defense[]? defenses = null, RunWorld.Hostile[]? hostiles = null)
    {
        return new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: defenses ?? [], blockers: [], hostiles: hostiles ?? [],
                anchors: RunWorld.Foundation.Anchors);
    }

    private static long SiteX(string id)
    {
        RunCampDefinitions.SiteMap sites = RunDefinitions.Default.Camp.Sites;
        return sites.Walls.Concat(second: sites.Towers).Single(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: id)).XSubunits;
    }

    private static RunWorld.Defense Wall(string id, decimal health = 100, bool living = true, bool completed = true,
            string? site = null)
    {
        return new RunWorld.Defense(id: id, contact: Point(x: SiteX(id: site ?? id)), completed: completed,
                living: living, isWall: true, health: health);
    }

    private static RunWorld.Defense Tower(string id)
    {
        return new RunWorld.Defense(id: id, contact: Point(x: SiteX(id: id)), completed: true, living: true,
                isWall: false);
    }

    private static RunWorld.Defense Destroyed(RunWorld.Defense wall)
    {
        return wall with { Living = false, Health = 0 };
    }

    private static RunWorld.Point Point(long x)
    {
        return new RunWorld.Point(x: x, y: 0);
    }

    private static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root).ShouldNotBeNull();
    }

    private static RunWorld Live(FoundationSession session)
    {
        return Root(session: session).World;
    }

    private static T Probe<T>(FoundationSession session, Func<RunWorld, T> read)
    {
        return session.UnderInventoryAuthority(action: root => read(arg: root.ShouldNotBeNull().World));
    }

    private static (long left, long right) Header(FoundationSession session)
    {
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        return (world.GetProperty(propertyName: "CampLeft").GetInt64(),
                world.GetProperty(propertyName: "CampRight").GetInt64());
    }

    private static (long left, long right) Borders(FoundationSession session)
    {
        (long left, long right) borders = Live(session: session).CampBorders;
        Header(session: session).ShouldBe(expected: borders);
        return borders;
    }

    private static bool Edit(FoundationSession session, Action<JsonObject> mutate)
    {
        FoundationSession.RunPublication before = Root(session: session);
        JsonObject document = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        mutate(obj: document);
        bool restored = session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: document.ToJsonString()),
                error: out string? error);
        if (!restored)
        {
            error.ShouldNotBeNullOrEmpty();
            Root(session: session).ShouldBeSameAs(expected: before);
        }

        return restored;
    }

    private static string NodeLine(string[] scene, string node)
    {
        int index = Array.FindIndex(array: scene, match: line => StringComparer.Ordinal.Equals(x: line, y: node));
        index.ShouldBeGreaterThanOrEqualTo(expected: 0, customMessage: node);
        return scene[index + 1];
    }

    private static JsonNode Survivor(JsonObject root, string id)
    {
        return root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().AsArray().Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row?["Id"]?.GetValue<string>(), y: id)).ShouldNotBeNull();
    }
}

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the DT-09 travel limit, the live camp border on the authored walls and the authored camp.</summary>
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

    /// <summary>A production start seeds DT-09 portals, clearings and unbuilt sites with derived barriers.</summary>
    [Fact]
    public void AuthoredCamp_ProductionStart_SeedsSitesPortalsAndClearings()
    {
        FoundationSession.RunPublication root = Root(session: Authored());
        root.Camp.Territory.Portals.Select(selector: portal => (portal.Id, portal.Side, portal.X, portal.Active))
                .ShouldBe(expected: Placed(kind: "portal", ordinals: [100, 190, 280])
                        .Select(selector: row => (row.id, row.side, row.x, true)));
        root.Camp.Territory.Clearings.Select(selector: clearing => (clearing.Id, clearing.Side, clearing.X))
                .ShouldBe(expected: Placed(kind: "clearing", ordinals: [50, 125, 215]));
        root.Camp.Territory.Clearings.All(predicate: clearing => !clearing.Cleared && clearing.Order is null)
                .ShouldBeTrue();
        (string id, RunCampSites.SiteKind kind, RunCampSites.Side side, long x)[] sites =
        [
            .. Placed(kind: "wall", ordinals: [25, 75, 155, 245]).Select(selector: row =>
                    (row.id, RunCampSites.SiteKind.Wall, row.side, row.x)),
            .. Placed(kind: "tower", ordinals: [21, 71, 151, 241]).Select(selector: row =>
                    (row.id, RunCampSites.SiteKind.Tower, row.side, row.x)),
        ];
        RunCampSites.Structure[] authored = [.. root.Camp.Sites.Structures.Where(predicate: item =>
                item.Kind != RunCampSites.SiteKind.Main)];
        authored.Select(selector: item => (item.Id, item.Kind, item.Side, item.X)).ShouldBe(
                expected: sites.OrderBy(keySelector: row => row.id, comparer: StringComparer.Ordinal));
        authored.All(predicate: item => item.CompletedTier == 0 && item.LastCompletedTier == 0
                && item.Order is null).ShouldBeTrue();
        root.World.Defenses.Select(selector: defense => defense.Id).ShouldBe(expected: [RunCampSites.MainId]);
        root.World.Blockers.Any(predicate: blocker => blocker.Id.Contains(value: "portal",
                comparisonType: StringComparison.Ordinal)).ShouldBeFalse();
        root.World.SurvivorBarriers.Length.ShouldBe(expected: 6);
        Barrier(world: root.World, id: "right.portal.1").ShouldBe(expected: (99_000L, -6_000L, 101_000L, 64_000L));
        Barrier(world: root.World, id: "left.portal.1").ShouldBe(expected: (-101_000L, -6_000L, -99_000L, 64_000L));
        RunCampSites.Rows(root: root).Where(predicate: row => row.Kind != RunCampSites.SiteKind.Main)
                .Select(selector: row => row.State).Distinct().ShouldBe(expected: [RunCampSites.SiteState.Unbuilt]);
        RunCampTerritory.PortalRows(root: root).Count(predicate: row => row.Active).ShouldBe(expected: 6);
        root.World.CampBorders.ShouldBe(expected: (-12_000L, 12_000L));
    }

    /// <summary>A destroyed authored portal is inactive and has no barrier; bad lists stop the start.</summary>
    [Fact]
    public void AuthoredCamp_DestroyedPortal_LeavesNoBarrier()
    {
        FoundationSession.RunPublication root = Root(session: Start(authoredCamp: true,
                destroyedPortals: ["left.portal.1"]));
        root.Camp.Territory.Portals.Where(predicate: portal => !portal.Active).Select(selector: portal => portal.Id)
                .ShouldBe(expected: ["left.portal.1"]);
        root.World.SurvivorBarriers.Length.ShouldBe(expected: 5);
        root.World.SurvivorBarriers.Any(predicate: barrier => StringComparer.Ordinal.Equals(x: barrier.Id,
                y: "left.portal.1")).ShouldBeFalse();
        foreach (string[] invalid in new[] { new[] { "left.portal.9" }, ["right.portal.2", "right.portal.2"] })
        {
            Should.Throw<InvalidDataException>(actual: () => Start(authoredCamp: true, destroyedPortals: invalid))
                    .Message.ShouldBe(expected: "RUN_CAMP_PORTAL");
        }

        Should.Throw<ArgumentException>(actual: () => Start(authoredCamp: false,
                destroyedPortals: ["left.portal.1"]));
    }

    /// <summary>Barriers are never captured; a restore derives them again from the restored territory.</summary>
    [Fact]
    public void AuthoredCamp_SnapshotRoundTrip_RederivesBarriers()
    {
        FoundationSession source = Authored();
        byte[] captured = source.CaptureRunSnapshot();
        Encoding.UTF8.GetString(bytes: captured).Contains(value: "Barrier", comparisonType: StringComparison.Ordinal)
                .ShouldBeFalse();
        FoundationSession restored = Session(world: World());
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        Live(session: restored).SurvivorBarriers.ShouldBe(expected: Live(session: source).SurvivorBarriers);
        Edit(session: restored, mutate: root => Portal(root: root, id: "right.portal.1")["Active"] = false)
                .ShouldBeTrue();
        Live(session: restored).SurvivorBarriers.Any(predicate: barrier => StringComparer.Ordinal.Equals(
                x: barrier.Id, y: "right.portal.1")).ShouldBeFalse();
        Live(session: restored).SurvivorBarriers.Length.ShouldBe(expected: 5);
        Edit(session: restored, mutate: root => Portal(root: root, id: "left.portal.2")["X"] = -180_000)
                .ShouldBeTrue();
        Barrier(world: Live(session: restored), id: "left.portal.2")
                .ShouldBe(expected: (-181_000L, -6_000L, -179_000L, 64_000L));
        Edit(session: restored, mutate: root => Portal(root: root, id: "left.portal.3")["X"] = 999_999_999)
                .ShouldBeFalse();
    }

    /// <summary>Sessions built with the plain constructor keep an empty territory, site and barrier list.</summary>
    [Fact]
    public void AuthoredCamp_PlainSession_StaysEmpty()
    {
        var plain = new FoundationSession(sessionId: "s", playerId: "p", actorId: "a");
        foreach (FoundationSession session in new[] { plain, Phase06MeleeTests.Start() })
        {
            FoundationSession.RunPublication root = Root(session: session);
            root.Camp.Territory.Portals.ShouldBeEmpty();
            root.Camp.Territory.Clearings.ShouldBeEmpty();
            root.Camp.Sites.Structures.ShouldBeEmpty();
            root.World.SurvivorBarriers.ShouldBeEmpty();
        }
    }

    /// <summary>A replaced world gets the territory's barriers back, and an idle step keeps the same world.</summary>
    [Fact]
    public void SurvivorBarriers_WorldReplacement_StayDerived()
    {
        FoundationSession session = Authored();
        RunWorld.SurvivorBarrier[] derived = [.. Live(session: session).SurvivorBarriers];
        derived.Length.ShouldBe(expected: 6);
        session.TryReplaceRunWorld(candidate: World()).ShouldBeTrue();
        RunWorld replaced = Live(session: session);
        replaced.SurvivorBarriers.ShouldBe(expected: derived);
        session.Step(elapsedMilliseconds: 100);
        Live(session: session).ShouldBeSameAs(expected: replaced);
        session.Step(elapsedMilliseconds: 0);
        Live(session: session).SurvivorBarriers.ShouldBe(expected: derived);
    }

    /// <summary>World validation rejects inverted, out-of-range and identity-clashing barriers.</summary>
    [Fact]
    public void SurvivorBarriers_InvalidGeometry_Rejects()
    {
        RunWorld.Point low = Point(x: 0);
        var high = new RunWorld.Point(x: 1000, y: 1000);
        RunWorld.SurvivorBarrier[][] invalid =
        [
            [new RunWorld.SurvivorBarrier(id: "inverted", minimum: high, maximum: low)],
            [new RunWorld.SurvivorBarrier(id: "far", minimum: low, maximum: new RunWorld.Point(x: 1_000_000_001,
                    y: 1000))],
            [new RunWorld.SurvivorBarrier(id: "wall", minimum: low, maximum: high)],
            [new RunWorld.SurvivorBarrier(id: "rock", minimum: low, maximum: high)],
        ];
        foreach (RunWorld.SurvivorBarrier[] barriers in invalid)
        {
            var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                    ranges: RunWorld.DefaultRanges, defenses: [Defense(id: "wall")],
                    blockers: [new RunWorld.Blocker(id: "rock", minimum: low, maximum: high)], hostiles: [],
                    anchors: [], survivorBarriers: barriers);
            Should.Throw<InvalidDataException>(actual: world.Validate);
        }

        new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default, ranges: RunWorld.DefaultRanges,
                defenses: [], blockers: [], hostiles: [], anchors: [],
                survivorBarriers: [new RunWorld.SurvivorBarrier(id: "ok", minimum: low, maximum: high)]).Validate();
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

    private static FoundationSession Authored()
    {
        return FoundationSession.CreateFromResources(sessionId: "world", playerId: "player", actorId: "actor",
                read: Phase06LoadTests.Resource);
    }

    private static FoundationSession Start(bool authoredCamp, string[] destroyedPortals)
    {
        return new FoundationSession(sessionId: "world", playerId: "player", actorId: "actor", world: World(),
                authoredCamp: authoredCamp, destroyedPortals: destroyedPortals);
    }

    private static (string id, RunCampSites.Side side, long x)[] Placed(string kind, int[] ordinals)
    {
        return [.. new[] { ("left", RunCampSites.Side.Left, -1L), ("right", RunCampSites.Side.Right, 1L) }
                .SelectMany(selector: side => ordinals.Select(selector: (units, index) =>
                        (side.Item1 + "." + kind + "." + (index + 1).ToString(provider: CultureInfo.InvariantCulture),
                                side.Item2, side.Item3 * units * RunWorld.SubunitsPerUnit)))];
    }

    private static (long minimumX, long minimumY, long maximumX, long maximumY) Barrier(RunWorld world, string id)
    {
        RunWorld.SurvivorBarrier barrier = world.SurvivorBarriers.Single(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: id));
        return (barrier.Minimum.X, barrier.Minimum.Y, barrier.Maximum.X, barrier.Maximum.Y);
    }

    private static RunWorld.Defense Defense(string id)
    {
        return new RunWorld.Defense(id: id, contact: Point(x: 0), completed: true, living: true, isWall: true);
    }

    private static JsonNode Portal(JsonObject root, string id)
    {
        return root["Camp"].ShouldNotBeNull()["Territory"].ShouldNotBeNull()["Portals"].ShouldNotBeNull().AsArray()
                .Single(predicate: row => StringComparer.Ordinal.Equals(x: row?["Id"]?.GetValue<string>(), y: id))
                .ShouldNotBeNull();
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

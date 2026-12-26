using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the live camp border on the authored walls and the refuge fallback (R02).</summary>
[Trait("Tier", "1")]
public sealed class CampWorldTests
{
    /// <summary>Both borders and the 12 u danger distance include their exact boundary subunit.</summary>
    [Fact]
    public void Phase07_E005_BorderAndDangerAreInclusive()
    {
        WorldDefense[] walls = [Wall(id: "left.wall.1"), Wall(id: "right.wall.1")];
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
                    hostiles: [new WorldHostile(id: "hostile", contact: Point(x: hostile))])).ShouldBeTrue();
            Probe(session: session, read: world => (world.Safety(actor: Point(x: -25_000)).safeDistance,
                    world.SafeGroundRest(x: -25_000m))).ShouldBe(expected: (safe, safe));
            Borders(session: session).ShouldBe(expected: (-25_000L, 25_000L));
        }
    }

    /// <summary>Towers, frames and destroyed walls never set a border; co-located walls stay distinct.</summary>
    [Fact]
    public void Phase07_E006_TowersFramesAndCoLocatedWallsStayDistinct()
    {
        WorldDefense[] beside = [Tower(id: "left.tower.1"), Tower(id: "left.tower.2"),
            Tower(id: "right.tower.1"), Tower(id: "right.tower.2"),
            Wall(id: "left.wall.2", completed: false),
            Wall(id: "left.wall.2.ruin", living: false, site: "left.wall.2")];
        WorldDefense first = Wall(id: "left.wall.1");
        WorldDefense twin = Wall(id: "left.wall.1.twin", site: "left.wall.1");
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
        WorldDefense outer = Wall(id: "left.wall.2");
        WorldDefense inner = Wall(id: "left.wall.1");
        WorldDefense right = Wall(id: "right.wall.1");
        FoundationSession session = Session(world: World());
        foreach (WorldDefense[] order in new[] { new[] { outer, inner, right }, [inner, right, outer],
            [right, outer, inner] })
        {
            session.TryReplaceRunWorld(candidate: World(defenses: order)).ShouldBeTrue();
            Borders(session: session).ShouldBe(expected: (-75_000L, 25_000L));
        }

        (WorldDefense[] defenses, long left)[] steps =
        [
            ([Destroyed(wall: outer), inner, right], -25_000L),
            ([Destroyed(wall: outer), Destroyed(wall: inner), right], -12_000L),
            ([outer, Destroyed(wall: inner), right], -75_000L),
        ];
        foreach ((WorldDefense[] defenses, long left) in steps)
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
        RunPublication before = Root(session: session);
        var zero = new WorldDefense(id: "left.wall.2", contact: Point(x: SiteX(id: "left.wall.2")),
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
        WorldDefense[] defenses = [Wall(id: "left.wall.1"), Wall(id: "left.wall.2"), Wall(id: "right.wall.1"),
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
        WorldDefense[] walls = [Wall(id: "left.wall.1"), Wall(id: "left.wall.2"), Wall(id: "right.wall.1"),
            Wall(id: "right.wall.2")];
        foreach (string[] order in new[] { new[] { "left.wall.2", "right.wall.2" }, ["right.wall.2", "left.wall.2"] })
        {
            FoundationSession session = Session(world: World(defenses: walls));
            foreach (string id in order)
            {
                RunWorld current = Live(session: session);
                WorldDefense wall = current.Defenses.Single(predicate: item =>
                        StringComparer.Ordinal.Equals(x: item.Id, y: id));
                session.TryReplaceRunWorld(candidate: current.WithDefenses(defenses: current.Defenses.Replace(
                        oldValue: wall, newValue: Destroyed(wall: wall)))).ShouldBeTrue();
                Header(session: session).ShouldBe(expected: Live(session: session).CampBorders);
            }

            Borders(session: session).ShouldBe(expected: (-25_000L, 25_000L));
        }

        CheckSameStepDoubleHit();
    }

    internal static FoundationSession Session(RunWorld world)
    {
        return new FoundationSession(sessionId: "world", playerId: "player", actorId: "actor", secret: "world",
                world: world);
    }

    internal static RunWorld World(WorldDefense[]? defenses = null, WorldHostile[]? hostiles = null)
    {
        return new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: defenses ?? [], blockers: [], hostiles: hostiles ?? [],
                anchors: RunWorld.Foundation.Anchors);
    }

    internal static WorldPoint Point(long x)
    {
        return new WorldPoint(x: x, y: 0);
    }

    internal static RunPublication Root(FoundationSession session)
    {
        return session.UnderInventoryAuthority(action: root => root).ShouldNotBeNull();
    }

    internal static RunWorld Live(FoundationSession session)
    {
        return Root(session: session).World;
    }

    private static void CheckSameStepDoubleHit()
    {
        FoundationSession session = SurvivorsMeleeTests.Start(world: World(defenses: [Wall(id: "right.wall.1"),
            Wall(id: "right.wall.2", health: 22)]));
        long left = Borders(session: session).left;
        Borders(session: session).right.ShouldBe(expected: 75_000);
        foreach (string archer in new[] { "archer-a", "archer-b" })
        {
            SurvivorsMeleeTests.Enemy(session: session, id: archer, x: 90_000);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: archer);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: archer,
                    quantity: 3);
        }

        foreach (string archer in new[] { "archer-a", "archer-b" })
        {
            session.AttackUncontrolled(survivorId: archer, sequence: 1, aim: new CombatAim(x: 75_000, y: 0)).Status
                    .ShouldBe(expected: CombatStatus.Accepted);
        }

        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Combat.Impacts.Select(selector: impact => (impact.Kind, impact.TargetId,
                impact.Damage)).ShouldBe(expected: [(ProjectileKind.Defense, "right.wall.2", 22m),
                    (ProjectileKind.Terrain, RunProjectiles.GroundId, 0m)]);
        Live(session: session).Defenses.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                y: "right.wall.2")).Living.ShouldBeFalse();
        Borders(session: session).ShouldBe(expected: (left, 25_000L));
    }

    private static long SiteX(string id)
    {
        SiteMap sites = RunDefinitions.Default.Camp.Sites;
        return sites.Walls.Concat(second: sites.Towers).Single(predicate: site =>
                StringComparer.Ordinal.Equals(x: site.Id, y: id)).XSubunits;
    }

    private static WorldDefense Wall(string id, decimal health = 100, bool living = true, bool completed = true,
            string? site = null)
    {
        return new WorldDefense(id: id, contact: Point(x: SiteX(id: site ?? id)), completed: completed,
                living: living, isWall: true, health: health);
    }

    private static WorldDefense Tower(string id)
    {
        return new WorldDefense(id: id, contact: Point(x: SiteX(id: id)), completed: true, living: true,
                isWall: false);
    }

    private static WorldDefense Destroyed(WorldDefense wall)
    {
        return wall with { Living = false, Health = 0 };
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
}

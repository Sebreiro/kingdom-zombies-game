using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the DT-09 travel limit, the authored camp territory and the derived survivor barriers.</summary>
[Trait("Tier", "1")]
public sealed class CampTerritoryTests
{
    /// <summary>Hostile placement and the run snapshot accept the exact limit and reject one subunit beyond.</summary>
    [Fact]
    public void TravelLimit_SnapshotAndPlacement_AcceptEdgesOnly()
    {
        FoundationSession session = CampWorldTests.Session(world: CampWorldTests.World());
        foreach ((string id, long position) in new[] { ("left-edge", -Limit), ("right-edge", Limit) })
        {
            RunPublication before = CampWorldTests.Root(session: session);
            session.TryAddHostile(id: id + "-beyond", position: position + Math.Sign(value: position), facing: -1,
                    health: 100).ShouldBeFalse();
            CampWorldTests.Root(session: session).ShouldBeSameAs(expected: before);
            session.TryAddHostile(id: id, position: position, facing: -1, health: 100).ShouldBeTrue();
        }

        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = CampWorldTests.Session(world: CampWorldTests.World());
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
                playerId: "player", actorId: "actor", secret: "world", read: (path, limit) =>
                {
                    byte[] bytes = SurvivorsLoadTests.Resource(path: path, limit: limit);
                    if (!StringComparer.Ordinal.Equals(x: path, y: MapSitesPath))
                    {
                        return bytes;
                    }

                    JsonNode map = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull();
                    map["edges"] = new JsonArray(items: [-319, 320]);
                    return Encoding.UTF8.GetBytes(s: map.ToJsonString());
                })).Message.ShouldBe(expected: "RUN_WORLD_EDGES");
    }

    /// <summary>
    /// A production start seeds DT-09 portals, clearings, the unbuilt walls, towers and three buildings of the camp,
    /// and the derived barriers.
    /// </summary>
    [Fact]
    public void AuthoredCamp_ProductionStart_SeedsSitesPortalsAndClearings()
    {
        RunPublication root = CampWorldTests.Root(session: Authored());
        root.Camp.Territory.Portals.Select(selector: portal => (portal.Id, portal.Side, portal.X, portal.Active))
                .ShouldBe(expected: Placed(kind: "portal", ordinals: [100, 190, 280])
                        .Select(selector: row => (row.id, row.side, row.x, true)));
        root.Camp.Territory.Clearings.Select(selector: clearing => (clearing.Id, clearing.Side, clearing.X))
                .ShouldBe(expected: Placed(kind: "clearing", ordinals: [50, 125, 215]));
        root.Camp.Territory.Clearings.All(predicate: clearing => !clearing.Cleared && clearing.Order is null)
                .ShouldBeTrue();
        (string id, SiteKind kind, SiteSide side, long x)[] sites =
        [
            .. Placed(kind: "wall", ordinals: [25, 75, 155, 245]).Select(selector: row =>
                    (row.id, SiteKind.Wall, row.side, row.x)),
            .. Placed(kind: "tower", ordinals: [21, 71, 151, 241]).Select(selector: row =>
                    (row.id, SiteKind.Tower, row.side, row.x)),
            ("left.barracks.1", SiteKind.Barracks, SiteSide.Left, -6_700L),
            ("right.sawmill.1", SiteKind.Sawmill, SiteSide.Right, 13_100L),
            ("right.workshop.1", SiteKind.Workshop, SiteSide.Right, 6_600L),
        ];
        CampStructure[] authored = [.. root.Camp.Sites.Structures.Where(predicate: item =>
                item.Kind != SiteKind.Main)];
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
        CampSiteRecords.Rows(root: root).Where(predicate: row => row.Kind != SiteKind.Main)
                .Select(selector: row => row.State).Distinct().ShouldBe(expected: [SiteState.Unbuilt]);
        root.Camp.Territory.Portals.Count(predicate: portal => portal.Active).ShouldBe(expected: 6);
        root.World.CampBorders.ShouldBe(expected: (-12_000L, 12_000L));
    }

    /// <summary>A destroyed authored portal is inactive and has no barrier; bad lists stop the start.</summary>
    [Fact]
    public void AuthoredCamp_DestroyedPortal_LeavesNoBarrier()
    {
        RunPublication root = CampWorldTests.Root(session: Start(authoredCamp: true,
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
        FoundationSession restored = CampWorldTests.Session(world: CampWorldTests.World());
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        CampWorldTests.Live(session: restored).SurvivorBarriers
                .ShouldBe(expected: CampWorldTests.Live(session: source).SurvivorBarriers);
        Edit(session: restored, mutate: root => Portal(root: root, id: "right.portal.1")["Active"] = false)
                .ShouldBeTrue();
        CampWorldTests.Live(session: restored).SurvivorBarriers.Any(predicate: barrier =>
                StringComparer.Ordinal.Equals(x: barrier.Id, y: "right.portal.1")).ShouldBeFalse();
        CampWorldTests.Live(session: restored).SurvivorBarriers.Length.ShouldBe(expected: 5);
        Edit(session: restored, mutate: root => Portal(root: root, id: "left.portal.2")["X"] = -180_000)
                .ShouldBeTrue();
        Barrier(world: CampWorldTests.Live(session: restored), id: "left.portal.2")
                .ShouldBe(expected: (-181_000L, -6_000L, -179_000L, 64_000L));
        Edit(session: restored, mutate: root => Portal(root: root, id: "left.portal.3")["X"] = 999_999_999)
                .ShouldBeFalse();
    }

    /// <summary>Sessions built with the plain constructor keep an empty territory, site and barrier list.</summary>
    [Fact]
    public void AuthoredCamp_PlainSession_StaysEmpty()
    {
        var plain = new FoundationSession(sessionId: "s", playerId: "p", actorId: "a", secret: "s");
        foreach (FoundationSession session in new[] { plain, SurvivorsMeleeTests.Start() })
        {
            RunPublication root = CampWorldTests.Root(session: session);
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
        WorldSurvivorBarrier[] derived = [.. CampWorldTests.Live(session: session).SurvivorBarriers];
        derived.Length.ShouldBe(expected: 6);
        session.TryReplaceRunWorld(candidate: CampWorldTests.World()).ShouldBeTrue();
        RunWorld replaced = CampWorldTests.Live(session: session);
        replaced.SurvivorBarriers.ShouldBe(expected: derived);
        session.Step(elapsedMilliseconds: 100);
        CampWorldTests.Live(session: session).ShouldBeSameAs(expected: replaced);
        session.Step(elapsedMilliseconds: 0);
        CampWorldTests.Live(session: session).SurvivorBarriers.ShouldBe(expected: derived);
    }

    /// <summary>World validation rejects inverted, out-of-range and identity-clashing barriers.</summary>
    [Fact]
    public void SurvivorBarriers_InvalidGeometry_Rejects()
    {
        WorldPoint low = CampWorldTests.Point(x: 0);
        var high = new WorldPoint(x: 1000, y: 1000);
        WorldSurvivorBarrier[][] invalid =
        [
            [new WorldSurvivorBarrier(id: "inverted", minimum: high, maximum: low)],
            [new WorldSurvivorBarrier(id: "far", minimum: low, maximum: new WorldPoint(x: 1_000_000_001,
                    y: 1000))],
            [new WorldSurvivorBarrier(id: "wall", minimum: low, maximum: high)],
            [new WorldSurvivorBarrier(id: "rock", minimum: low, maximum: high)],
        ];
        foreach (WorldSurvivorBarrier[] barriers in invalid)
        {
            var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                    ranges: RunWorld.DefaultRanges, defenses: [Defense(id: "wall")],
                    blockers: [new WorldBlocker(id: "rock", minimum: low, maximum: high)], hostiles: [],
                    anchors: [], survivorBarriers: barriers);
            Should.Throw<InvalidDataException>(actual: world.Validate);
        }

        new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default, ranges: RunWorld.DefaultRanges,
                defenses: [], blockers: [], hostiles: [], anchors: [],
                survivorBarriers: [new WorldSurvivorBarrier(id: "ok", minimum: low, maximum: high)]).Validate();
    }

    private const long Limit = RunWorld.TravelLimitSubunits;
    private const string MapSitesPath = "content/config/map-sites.json";

    private static FoundationSession Authored()
    {
        return FoundationSession.CreateFromResources(sessionId: "world", playerId: "player", actorId: "actor",
                secret: "world", read: SurvivorsLoadTests.Resource);
    }

    private static FoundationSession Start(bool authoredCamp, string[] destroyedPortals)
    {
        return new FoundationSession(sessionId: "world", playerId: "player", actorId: "actor", secret: "world",
                world: CampWorldTests.World(), authoredCamp: authoredCamp, destroyedPortals: destroyedPortals);
    }

    private static (string id, SiteSide side, long x)[] Placed(string kind, int[] ordinals)
    {
        return [.. new[] { ("left", SiteSide.Left, -1L), ("right", SiteSide.Right, 1L) }
                .SelectMany(selector: side => ordinals.Select(selector: (units, index) =>
                        (side.Item1 + "." + kind + "." + (index + 1).ToString(provider: CultureInfo.InvariantCulture),
                                side.Item2, side.Item3 * units * RunWorld.SubunitsPerUnit)))];
    }

    private static (long minimumX, long minimumY, long maximumX, long maximumY) Barrier(RunWorld world, string id)
    {
        WorldSurvivorBarrier barrier = world.SurvivorBarriers.Single(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: id));
        return (barrier.Minimum.X, barrier.Minimum.Y, barrier.Maximum.X, barrier.Maximum.Y);
    }

    private static WorldDefense Defense(string id)
    {
        return new WorldDefense(id: id, contact: CampWorldTests.Point(x: 0), completed: true, living: true,
                isWall: true);
    }

    private static JsonNode Portal(JsonObject root, string id)
    {
        return root["Camp"].ShouldNotBeNull()["Territory"].ShouldNotBeNull()["Portals"].ShouldNotBeNull().AsArray()
                .Single(predicate: row => StringComparer.Ordinal.Equals(x: row?["Id"]?.GetValue<string>(), y: id))
                .ShouldNotBeNull();
    }

    private static bool Edit(FoundationSession session, Action<JsonObject> mutate)
    {
        RunPublication before = CampWorldTests.Root(session: session);
        JsonObject document = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        mutate(obj: document);
        bool restored = session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: document.ToJsonString()),
                error: out string? error);
        if (!restored)
        {
            error.ShouldNotBeNullOrEmpty();
            CampWorldTests.Root(session: session).ShouldBeSameAs(expected: before);
        }

        return restored;
    }

    private static JsonNode Survivor(JsonObject root, string id)
    {
        return root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().AsArray().Single(predicate: row =>
                StringComparer.Ordinal.Equals(x: row?["Id"]?.GetValue<string>(), y: id)).ShouldNotBeNull();
    }
}

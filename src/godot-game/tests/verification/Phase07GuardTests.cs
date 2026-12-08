using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the structural tower guards: slots by completed tier, authored socket conversion, structure-sourced
/// friendly arrows, their snapshot validation, targeting with attacker memory, and that guards are never survivors.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07GuardTests
{
    /// <summary>A completed tier-1 tower shoots the nearest stand-in once with a structure-sourced arrow.</summary>
    [Fact]
    public void GuardTracer_CompletedTower_ShootsNearestHostile()
    {
        FoundationSession session = Tracer();
        RunInventory inventory = Root(session: session).Inventory;
        string items = Items(session: session);
        session.Step(elapsedMilliseconds: 1000);
        RunCampGuards.Slot slot = Slots(session: session).ShouldHaveSingleItem();
        (slot.Id, slot.StructureId, slot.TargetId, slot.ReadyAt).ShouldBe(
                expected: (Slot0, TowerId, "hostile-a", 2400m));
        RunProjectiles.Arrow arrow = Arrows(session: session).ShouldHaveSingleItem();
        (arrow.SourceKind, arrow.SourceId, arrow.Hostile, arrow.Damage, arrow.LaunchedAt, arrow.Position).ShouldBe(
                expected: (RunDamage.SourceKind.Structure, Slot0, false, 14m, 1000m, (-22_500m, 6625m)));
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        world.GetProperty(propertyName: "Guards").EnumerateArray().Single().GetRawText().ShouldBe(
                expected: "{\"Id\":\"left.tower.1.guard-0\",\"StructureId\":\"left.tower.1\","
                        + "\"TargetId\":\"hostile-a\"}");
        world.GetProperty(propertyName: "Arrows").EnumerateArray().Single().GetProperty(propertyName: "Id")
                .GetInt64().ShouldBe(expected: arrow.Id);
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = Impacts(session: session).ShouldHaveSingleItem();
        RunDamage.Hit hit = impact.Hit.ShouldNotBeNull();
        (impact.Kind, impact.TargetId, hit.SourceKind, hit.SourceId, hit.Damage).ShouldBe(expected:
                (RunProjectiles.Kind.Survivor, "hostile-a", RunDamage.SourceKind.Structure, Slot0, 14m));
        Health(session: session, id: "hostile-a").ShouldBe(expected: 86);
        Arrows(session: session).ShouldBeEmpty();
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrow.Id);
        Root(session: session).Inventory.ShouldBeSameAs(expected: inventory);
        Items(session: session).ShouldBe(expected: items);
    }

    /// <summary>The authored-pixel scale equals the packaged map scale and the runtime art scale.</summary>
    [Fact]
    public void GuardGeometry_AuthoredScale_MatchesMapAndRuntime()
    {
        RunCampGuards.SubunitsPerAuthoredPixel.ShouldBe(expected: 125);
        byte[] map = Phase06LoadTests.Resource(path: "content/config/map-sites.json",
                limit: FoundationSession.RequiredRunResources.maximumBytes);
        long authored = JsonNode.Parse(utf8Json: map).ShouldNotBeNull()["pixelsPerUnit"].ShouldNotBeNull()
                .GetValue<long>();
        RunCampGuards.AuthoredPixelsPerUnit.ShouldBe(expected: authored);
        RunCampGuards.AuthoredPixelsPerUnit.ShouldBe(
                expected: FoundationSpectator.PixelsPerUnit / FoundationSpectator.AuthoredArtScale);
        (RunCampGuards.SubunitsPerAuthoredPixel * RunCampGuards.AuthoredPixelsPerUnit)
                .ShouldBe(expected: RunWorld.SubunitsPerUnit);
    }

    /// <summary>Each tower tier's sockets convert to exact release points toward a target on either side.</summary>
    [Fact]
    public void GuardGeometry_TowerSockets_ConvertExactly()
    {
        (int tier, decimal height, decimal[] bodies)[] cases =
        [
            (1, 6625, [0]), (2, 6750, [-1750, 1750]), (3, 8250, [-3750, 0, 3750]),
        ];
        foreach ((int tier, decimal height, decimal[] bodies) in cases)
        {
            FoundationSession session = Phase07OrderTests.Plain();
            Tower(session: session, id: TowerId, x: TowerX, tier: tier);
            FoundationSession.RunPublication root = Root(session: session);
            ImmutableArray<RunCampGuards.Mount> mounts = Mounts(session: session);
            mounts.Select(selector: mount => mount.SlotId).ShouldBe(expected: [.. Enumerable.Range(start: 0,
                    count: tier).Select(selector: index => TowerId + ".guard-" + index.ToString(
                            provider: System.Globalization.CultureInfo.InvariantCulture))]);
            for (int index = 0; index < tier; index++)
            {
                RunCampGuards.Mount mount = mounts[index];
                (mount.PostX, mount.BodyX, mount.StructureId).ShouldBe(expected: (TowerX, bodies[index], TowerId));
                mount.Profile.ShouldBe(expected: root.Definitions.Camp.Guards.Profile(tier: tier));
                RunCampGuards.Release(mount: mount, world: root.World, targetX: TowerX - 1).ShouldBe(
                        expected: (TowerX + bodies[index] - 1500, height));
                RunCampGuards.Release(mount: mount, world: root.World, targetX: TowerX + 1).ShouldBe(
                        expected: (TowerX + bodies[index] + 1500, height));
            }
        }
    }

    /// <summary>Tower and wall tiers expose their DT-10 frame rects, and malformed rects reject at load.</summary>
    [Fact]
    public void StructureCollision_PackagedTiers_ExposeFrameRects()
    {
        RunCampDefinitions.StructureSettings structures = RunDefinitions.Default.Camp.Structures;
        RunCampDefinitions.StructureKind[] kinds =
        [
            RunCampDefinitions.StructureKind.Tower, RunCampDefinitions.StructureKind.Wall,
            RunCampDefinitions.StructureKind.Main,
        ];
        kinds.Select(selector: kind => string.Join(separator: ';', values: Enumerable.Range(start: 1, count: 3)
                .Select(selector: tier => structures.Tier(kind: kind, tier: tier).CollisionPixels?.ToString()
                        ?? "none"))).ShouldBe(expected:
                [
                    Rect(x: 18, height: 40) + ";" + Rect(x: 32, height: 56) + ";" + Rect(x: 44, height: 72),
                    Rect(x: 12, height: 27) + ";" + Rect(x: 12, height: 35) + ";" + Rect(x: 20, height: 40),
                    "none;none;none",
                ]);
        RejectCollision(tier: "tower-2", edit: collision => collision.Remove(propertyName: "rect"));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(32, 8, 8));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(32, 8, 8, 56, 1));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(32, 8, 0, 56));
        RejectCollision(tier: "tower-2", edit: collision => collision["rect"] = new JsonArray(-1, 8, 8, 56));
        RejectCollision(tier: "main-1", edit: collision => collision["rect"] = new JsonArray(0, 0, 8, 8));
    }

    /// <summary>Delivered player, hostile and melee sources stay Survivor; only survivor arrows hit wildlife.</summary>
    [Fact]
    public void ArrowSources_DeliveredShots_KeepSurvivorKind()
    {
        FoundationSession player = Phase07OrderTests.Plain();
        _ = Phase06MeleeTests.Equip(session: player, id: "IT-07", slot: "left-hand");
        _ = Phase06MeleeTests.Equip(session: player, id: "IT-02", slot: "right-hand", quantity: 3);
        player.Attack(controller: Phase06MeleeTests.Control(), sequence: 1, aim: new RunCombat.Aim(x: 10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        RunProjectiles.Arrow friendly = Arrows(session: player).ShouldHaveSingleItem();
        (friendly.SourceKind, friendly.SourceId).ShouldBe(expected: (RunDamage.SourceKind.Survivor,
                Phase06MeleeTests.Owner));
        RunProjectiles.HitsWildlife(arrow: friendly).ShouldBeTrue();
        FoundationSession enemy = Phase07OrderTests.Plain();
        Hostile(session: enemy, id: "archer", contactX: -20_000, bow: true);
        enemy.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: -10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        RunProjectiles.Arrow hostile = Arrows(session: enemy).ShouldHaveSingleItem();
        (hostile.SourceKind, hostile.SourceId).ShouldBe(expected: (RunDamage.SourceKind.Survivor, "archer"));
        RunProjectiles.HitsWildlife(arrow: hostile).ShouldBeFalse();
        FoundationSession melee = Phase06MeleeTests.Start();
        Phase06MeleeTests.Enemy(session: melee, id: "first", x: -7500);
        RunDamage.Hit strike = melee.Attack(controller: Phase06MeleeTests.Control(), sequence: 1).Hits
                .ShouldHaveSingleItem();
        (strike.SourceKind, strike.SourceId).ShouldBe(expected: (RunDamage.SourceKind.Survivor,
                Phase06MeleeTests.Owner));
        FoundationSession tower = Tracer();
        tower.Step(elapsedMilliseconds: 1000);
        RunProjectiles.HitsWildlife(arrow: Arrows(session: tower).ShouldHaveSingleItem()).ShouldBeFalse();
    }

    /// <summary>Structure arrows, hits and kills round-trip byte-identically, also after their tower falls.</summary>
    [Fact]
    public void GuardSnapshot_StructureShots_RoundTripByteIdentical()
    {
        FoundationSession session = Tracer();
        session.Step(elapsedMilliseconds: 1000);
        Kind(node: Combat(session: session, name: "Arrows").Single()).ShouldBe(expected: 1);
        Phase07OrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 1000);
        JsonObject impact = Combat(session: session, name: "Impacts").Single().ShouldNotBeNull().AsObject();
        (impact["SourceId"].ShouldNotBeNull().GetValue<string>(), Kind(node: impact),
                Kind(node: impact["Hit"])).ShouldBe(expected: (Slot0, 1, 1));
        Phase07OrderTests.RoundTrip(session: session);
        FoundationSession lethal = Tracer(health: 10);
        lethal.Step(elapsedMilliseconds: 1000);
        lethal.Step(elapsedMilliseconds: 1000);
        RunDamage.Hit fatal = Root(session: lethal).Combat.FatalHits.ShouldHaveSingleItem();
        (fatal.SourceKind, fatal.SourceId, fatal.TargetId, fatal.HealthAfter).ShouldBe(
                expected: (RunDamage.SourceKind.Structure, Slot0, "hostile-a", 0m));
        Root(session: lethal).Loot.Deaths.Count.ShouldBe(expected: 1);
        Kind(node: Combat(session: lethal, name: "FatalHits").Single()).ShouldBe(expected: 1);
        Phase07OrderTests.RoundTrip(session: lethal);
        FoundationSession fallen = Tracer();
        fallen.Step(elapsedMilliseconds: 1000);
        Phase07SafetyTests.Seed(session: fallen, edit: root => Fall(root: root, id: TowerId));
        Phase07OrderTests.RoundTrip(session: fallen);
        fallen.Step(elapsedMilliseconds: 100);
        Slots(session: fallen).ShouldBeEmpty();
        Arrows(session: fallen).ShouldHaveSingleItem().SourceId.ShouldBe(expected: Slot0);
        Phase07OrderTests.RoundTrip(session: fallen);
    }

    /// <summary>Forged arrow, hit and impact sources each reject atomically, while valid kinds restore.</summary>
    [Fact]
    public void GuardSnapshot_ForgedSources_RejectAtomically()
    {
        FoundationSession session = Tracer();
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: "left.wall.1", kind: RunCampSites.SiteKind.Wall, x: -15_000);
            Phase07OrderTests.Place(root: root, id: RunCampSites.MainId, kind: RunCampSites.SiteKind.Main, x: 0,
                    tier: 1, last: 1);
        });
        session.Step(elapsedMilliseconds: 1000);
        byte[] flying = session.CaptureRunSnapshot();
        Accept(session: session, baseline: flying, edit: root => Arrow(root: root)["SourceId"] = "main.guard-left");
        Accept(session: session, baseline: flying, edit: root => Arrow(root: root)["SourceId"] = TowerId + ".guard-2");
        foreach (string forged in new[]
                {
                    "left.tower.9.guard-0", "left.wall.1.guard-0", "left.tower.1.guard-9", "left.tower.1.guard-left",
                    "main.guard-0", "guard0", ".guard-0", "left.tower.1.", Phase06MeleeTests.Owner,
                })
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: flying, edit: root =>
                    Arrow(root: root)["SourceId"] = forged);
        }

        Action<JsonObject>[] arrows =
        [
            root => Arrow(root: root)["Hostile"] = true,
            root => Arrow(root: root)["SourceKind"] = 0,
            root => Arrow(root: root)["SourceKind"] = 2,
            root => Arrow(root: root).Remove(propertyName: "SourceKind"),
            root => Arrow(root: root)["SourceKind"] = null,
        ];
        foreach (Action<JsonObject> edit in arrows)
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: flying, edit: edit);
        }

        session.Step(elapsedMilliseconds: 1000);
        RejectForgedImpacts(session: session);
    }

    /// <summary>A hostile's Defense impact and a Phase 6 bow shot name their survivor source and round-trip.</summary>
    [Fact]
    public void GuardSnapshot_SurvivorImpacts_NameTheirSource()
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: session, id: "archer", contactX: -30_000, bow: true);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: TowerX, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        long spent = Arrows(session: session).ShouldHaveSingleItem().Id;
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact impact = Impacts(session: session).ShouldHaveSingleItem();
        (impact.ArrowId, impact.Kind, impact.TargetId, impact.SourceKind, impact.SourceId).ShouldBe(expected:
                (spent, RunProjectiles.Kind.Defense, TowerId, RunDamage.SourceKind.Survivor, "archer"));
        Arrows(session: session).Any(predicate: arrow => arrow.Id == spent).ShouldBeFalse();
        Phase07OrderTests.RoundTrip(session: session);
        FoundationSession bow = Phase07OrderTests.Plain();
        Hostile(session: bow, id: "first", contactX: -5000);
        _ = Phase06MeleeTests.Equip(session: bow, id: "IT-07", slot: "left-hand");
        _ = Phase06MeleeTests.Equip(session: bow, id: "IT-02", slot: "right-hand", quantity: 3);
        bow.Attack(controller: Phase06MeleeTests.Control(), sequence: 1, aim: new RunCombat.Aim(x: 10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        Kind(node: Combat(session: bow, name: "Arrows").Single()).ShouldBe(expected: 0);
        Phase07OrderTests.RoundTrip(session: bow);
        bow.Step(elapsedMilliseconds: 200);
        RunProjectiles.Impact shot = Impacts(session: bow).ShouldHaveSingleItem();
        RunDamage.Hit hit = shot.Hit.ShouldNotBeNull();
        (shot.Kind, shot.SourceKind, shot.SourceId, hit.SourceKind, hit.SourceId).ShouldBe(expected:
                (RunProjectiles.Kind.Survivor, RunDamage.SourceKind.Survivor, Phase06MeleeTests.Owner,
                        RunDamage.SourceKind.Survivor, Phase06MeleeTests.Owner));
        JsonNode? row = Combat(session: bow, name: "Impacts").Single();
        (Kind(node: row), Kind(node: row?["Hit"])).ShouldBe(expected: (0, 0));
        Phase07OrderTests.RoundTrip(session: bow);
    }

    /// <summary>E139: completed tiers field 1, 2 or 3 slots with exact ranges, intervals and completion.</summary>
    [Fact]
    public void Phase07_E139_TowerTiersFieldExactArchers()
    {
        foreach ((int tier, long range, decimal damage) in new[] { (1, 20_000L, 14m), (2, 24_000L, 20m), (3, 28_000L,
                26m) })
        {
            FoundationSession session = Phase07OrderTests.Plain();
            Tower(session: session, id: TowerId, x: TowerX, tier: tier);
            session.Step(elapsedMilliseconds: 1000);
            Slots(session: session).Select(selector: slot => slot.Id).ShouldBe(expected: [.. Enumerable.Range(
                    start: 0, count: tier).Select(selector: index => TowerId + ".guard-" + Digit(value: index))]);
            Mounts(session: session).Select(selector: mount => (mount.Profile.RangeSubunits, mount.Profile.Damage,
                    mount.Profile.IntervalMilliseconds)).Distinct().ShouldHaveSingleItem().ShouldBe(
                            expected: (range, damage, 1400m));
        }

        CheckIdleSites();
        Shot(contactX: TowerX - 20_000).ShouldBeTrue();
        Shot(contactX: TowerX - 20_001).ShouldBeFalse();
        FoundationSession cadence = Tracer();
        foreach ((long step, long arrows) in new[] { (1000L, 1L), (1000L, 1L), (399L, 1L), (1L, 2L) })
        {
            cadence.Step(elapsedMilliseconds: step);
            Root(session: cadence).Combat.LastArrowId.ShouldBe(expected: arrows);
        }

        Arrows(session: cadence).Last().LaunchedAt.ShouldBe(expected: 2400);
        FoundationSession completed = Completion(done: 27);
        completed.Step(elapsedMilliseconds: 1000);
        Slots(session: completed).ShouldHaveSingleItem().Id.ShouldBe(expected: Slot0);
        Arrows(session: completed).ShouldHaveSingleItem().LaunchedAt.ShouldBe(expected: 1000);
        FoundationSession pending = Completion(done: 26.999m);
        pending.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: pending, id: TowerId).Order.ShouldNotBeNull().WorkDone
                .ShouldBe(expected: 29.999m);
        (Slots(session: pending).Length, Arrows(session: pending).Length).ShouldBe(expected: (0, 0));
    }

    /// <summary>E140: an upgrading tower keeps its tier-1 slot; neighbouring towers stay independent.</summary>
    [Fact]
    public void Phase07_E140_NeighbourTiersAndTowersStayIndependent()
    {
        FoundationSession session = Upgrading(done: 39);
        session.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Arrow first = Arrows(session: session).ShouldHaveSingleItem();
        (first.SourceId, first.Damage).ShouldBe(expected: (Slot0, 14m));
        Mounts(session: session).ShouldHaveSingleItem().Profile.RangeSubunits.ShouldBe(expected: 20_000);
        session.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: session, id: TowerId).CompletedTier.ShouldBe(expected: 2);
        Impacts(session: session).ShouldHaveSingleItem().Damage.ShouldBe(expected: 14);
        Slots(session: session).Select(selector: slot => (slot.Id, slot.ReadyAt)).ShouldBe(expected:
                [(Slot0, 2400m), (TowerId + ".guard-1", 3400m)]);
        RunProjectiles.Arrow added = Arrows(session: session).ShouldHaveSingleItem();
        (added.SourceId, added.Damage, added.LaunchedAt).ShouldBe(expected: (TowerId + ".guard-1", 20m, 2000m));
        Mounts(session: session).Select(selector: mount => (mount.Profile.RangeSubunits, mount.Profile.Damage))
                .ShouldBe(expected: [(24_000L, 20m), (24_000L, 20m)]);
        session.Step(elapsedMilliseconds: 400);
        Arrows(session: session).Single(predicate: arrow => StringComparer.Ordinal.Equals(x: arrow.SourceId, y: Slot0))
                .Damage.ShouldBe(expected: 20);
        FoundationSession both = Pair();
        FoundationSession fallen = Pair();
        Slots(session: both).Select(selector: slot => slot.TargetId).ShouldBe(expected: ["near-1", "near-2"]);
        Phase07SafetyTests.Seed(session: fallen, edit: root => Fall(root: root, id: "left.tower.2"));
        for (int step = 0; step < 3; step++)
        {
            both.Step(elapsedMilliseconds: 1000);
            fallen.Step(elapsedMilliseconds: 1000);
            Shots(session: fallen, slotId: Slot0).ShouldBe(expected: Shots(session: both, slotId: Slot0));
            Slots(session: fallen).ShouldHaveSingleItem().ShouldBe(expected: Slots(session: both)[0]);
            Health(session: fallen, id: "near-1").ShouldBe(expected: Health(session: both, id: "near-1"));
        }

        FoundationSession edge = Phase07OrderTests.Plain();
        Tower(session: edge, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: edge, id: "a-out", contactX: TowerX + 20_001);
        Hostile(session: edge, id: "b-in", contactX: TowerX - 19_999);
        edge.Step(elapsedMilliseconds: 1000);
        Slots(session: edge).ShouldHaveSingleItem().TargetId.ShouldBe(expected: "b-in");
    }

    /// <summary>E141: empty towers keep idle slots, ignore animals and spend or create nothing.</summary>
    [Fact]
    public void Phase07_E141_EmptyTowersSpendNothing()
    {
        FoundationSession idle = Phase07OrderTests.Plain();
        Tower(session: idle, id: TowerId, x: TowerX, tier: 1);
        Phase07SafetyTests.Seed(session: idle, edit: root => Animal(root: root, x: TowerX - 5000));
        for (int step = 0; step < 3; step++)
        {
            idle.Step(elapsedMilliseconds: 1000);
            RunCampGuards.Slot slot = Slots(session: idle).ShouldHaveSingleItem();
            (slot.TargetId, slot.ReadyAt).ShouldBe(expected: ((string?)null, 1000m));
            Arrows(session: idle).ShouldBeEmpty();
            Root(session: idle).Combat.LastArrowId.ShouldBe(expected: 0);
        }

        Root(session: idle).Camp.Resources.Animals.ShouldHaveSingleItem().Health.ShouldBe(expected: 40);
        FoundationSession plain = Phase07OrderTests.Plain();
        plain.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Root(session: plain);
        var bundle = new RunCamp.Bundle(camp: root.Camp, population: root.Population, inventory: root.Inventory,
                world: root.World, combat: root.Combat);
        RunCampGuards.Advance(candidate: bundle, interval: new RunCamp.Interval(previous: 1000, now: 2000,
                definitions: root.Definitions)).ShouldBeSameAs(expected: bundle);
        RunCampGuards.Rows(root: root).ShouldBeEmpty();
        root.Camp.Guards.Attackers.ShouldBeEmpty();
        FoundationSession bare = Phase07OrderTests.Plain();
        bare.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Where(
                predicate: item => item.DefinitionId is not ("IT-07" or "IT-02"))], nextItemId: inventory.NextItemId))
                .ShouldBeTrue();
        Tower(session: bare, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: bare, id: "hostile-a", contactX: -36_000);
        RunInventory inventory = Root(session: bare).Inventory;
        string items = Items(session: bare);
        bare.Step(elapsedMilliseconds: 1000);
        bare.Step(elapsedMilliseconds: 1000);
        Health(session: bare, id: "hostile-a").ShouldBe(expected: 86);
        Root(session: bare).Inventory.ShouldBeSameAs(expected: inventory);
        Items(session: bare).ShouldBe(expected: items);
        inventory.Items.Any(predicate: item => item.DefinitionId is "IT-07" or "IT-02").ShouldBeFalse();
        CheckLifecycleCounts();
    }

    /// <summary>E142: distance, then attackers of the tower, then ordinal ID; slot order and lifecycle.</summary>
    [Fact]
    public void Phase07_E142_TargetsFollowDistanceAttackerAndIdentity()
    {
        Ranked(attack: true, rival: "h-a", rivalX: TowerX - 15_000).ShouldBe(expected: "h-b");
        Ranked(attack: false, rival: "h-a", rivalX: TowerX - 15_000).ShouldBe(expected: "h-a");
        Ranked(attack: true, rival: "h-c", rivalX: TowerX - 14_999).ShouldBe(expected: "h-c");
        FoundationSession ordered = Phase07OrderTests.Plain();
        Tower(session: ordered, id: TowerId, x: TowerX, tier: 3);
        Tower(session: ordered, id: "left.tower.2", x: -41_000, tier: 2);
        Hostile(session: ordered, id: "hostile-a", contactX: -31_000);
        ordered.Step(elapsedMilliseconds: 1000);
        Arrows(session: ordered).OrderBy(keySelector: arrow => arrow.Id).Select(selector: arrow =>
                (arrow.Id, arrow.SourceId)).ShouldBe(expected:
                [
                    (1L, Slot0), (2L, TowerId + ".guard-1"), (3L, TowerId + ".guard-2"),
                    (4L, "left.tower.2.guard-0"), (5L, "left.tower.2.guard-1"),
                ]);
        foreach ((decimal health, bool fires) in new[] { (1m, false), (300m, true) })
        {
            FoundationSession session = Phase07OrderTests.Plain(contactX: 100_000);
            Tower(session: session, id: TowerId, x: TowerX, tier: 1, health: health);
            Phase07SafetyTests.Seed(session: session, edit: root => SeedSlot(root: root, readyAt: 0));
            Hostile(session: session, id: "h-b", contactX: TowerX + 15_000, bow: true);
            session.AttackUncontrolled(survivorId: "h-b", sequence: 1, aim: new RunCombat.Aim(x: TowerX, y: 0))
                    .Status.ShouldBe(expected: RunCombat.Status.Accepted);
            session.Step(elapsedMilliseconds: 1000);
            Phase07OrderTests.Defense(session: session, id: TowerId).ShouldNotBeNull().Living.ShouldBe(
                    expected: fires);
            Slots(session: session).Length.ShouldBe(expected: fires ? 1 : 0);
            Shots(session: session, slotId: Slot0).Length.ShouldBe(expected: fires ? 1 : 0);
            Root(session: session).Combat.LastArrowId.ShouldBe(expected: fires ? 2 : 1);
            session.Step(elapsedMilliseconds: 1000);
            Slots(session: session).Length.ShouldBe(expected: fires ? 1 : 0);
        }

        FoundationSession completed = Completion(done: 27);
        completed.Step(elapsedMilliseconds: 1000);
        Arrows(session: completed).ShouldHaveSingleItem().SourceId.ShouldBe(expected: Slot0);
    }

    /// <summary>E143: socket origins, the inclusive fractional range, damage and ReadyAt stay exact.</summary>
    [Fact]
    public void Phase07_E143_SocketsRangesAndDamageStayExact()
    {
        (int tier, decimal height, decimal[] bodies)[] cases =
        [
            (1, 6625, [0]), (2, 6750, [-1750, 1750]), (3, 8250, [-3750, 0, 3750]),
        ];
        foreach ((int tier, decimal height, decimal[] bodies) in cases)
        {
            foreach (int side in new[] { -1, 1 })
            {
                FoundationSession session = Phase07OrderTests.Plain(contactX: 100_000);
                Tower(session: session, id: TowerId, x: TowerX, tier: tier);
                Hostile(session: session, id: "hostile-a", contactX: TowerX + side * 10_000);
                session.Step(elapsedMilliseconds: 777);
                Arrows(session: session).OrderBy(keySelector: arrow => arrow.Id).Select(selector: arrow =>
                        arrow.Position).ShouldBe(expected: [.. bodies.Select(selector: body =>
                                (TowerX + body + side * 1500, height))]);
                Slots(session: session).All(predicate: slot => slot.ReadyAt == 2177).ShouldBeTrue();
                Arrows(session: session).All(predicate: arrow => arrow.LaunchedAt == 777).ShouldBeTrue();
            }
        }

        Shot(contactX: TowerX - 20_000m).ShouldBeTrue();
        Shot(contactX: TowerX - 20_000.001m).ShouldBeFalse();
        Shot(contactX: TowerX + 19_999.999m).ShouldBeTrue();
        FoundationSession tracer = Tracer();
        tracer.Step(elapsedMilliseconds: 1000);
        tracer.Step(elapsedMilliseconds: 1000);
        RunDamage.Hit hit = Impacts(session: tracer).ShouldHaveSingleItem().Hit.ShouldNotBeNull();
        (hit.HealthBefore, hit.Raw, hit.Damage, hit.HealthAfter).ShouldBe(expected: (100m, 14m, 14m, 86m));
    }

    /// <summary>E144: empty steps and publishes launch nothing; restores match an unrestored twin exactly.</summary>
    [Fact]
    public void Phase07_E144_TowerShotsCommitOnce()
    {
        FoundationSession session = Tracer();
        string items = Items(session: session);
        session.Step(elapsedMilliseconds: 0);
        (Slots(session: session).Length, Root(session: session).Combat.LastArrowId).ShouldBe(expected: (0, 0L));
        foreach ((long step, long arrows) in new[] { (1000L, 1L), (0L, 1L), (-1L, 1L), (1000L, 1L), (400L, 2L),
                (0L, 2L), (1400L, 3L) })
        {
            if (step < 0)
            {
                session.TryUpdateVitals(survivorId: Phase06MeleeTests.Owner, health: 100, stamina: 50)
                        .ShouldBeTrue();
            }
            else
            {
                session.Step(elapsedMilliseconds: step);
            }

            Root(session: session).Combat.LastArrowId.ShouldBe(expected: arrows);
            Slots(session: session).ShouldHaveSingleItem().Id.ShouldBe(expected: Slot0);
        }

        FoundationSession twin = Tracer(health: 20);
        twin.Step(elapsedMilliseconds: 1000);
        twin.Step(elapsedMilliseconds: 500);
        byte[] captured = twin.CaptureRunSnapshot();
        Arrows(session: twin).ShouldHaveSingleItem();
        FoundationSession restored = Phase07OrderTests.Plain();
        restored.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        Phase07OrderTests.RoundTrip(session: twin);
        for (int step = 0; step < 5; step++)
        {
            twin.Step(elapsedMilliseconds: 1000);
            restored.Step(elapsedMilliseconds: 1000);
            foreach (string name in new[] { "Combat", "Loot", "Camp", "Population" })
            {
                Section(session: restored, name: name).ShouldBe(expected: Section(session: twin, name: name));
            }
        }

        RunDamage.Hit fatal = Root(session: twin).Combat.FatalHits.ShouldHaveSingleItem();
        (fatal.SourceKind, fatal.SourceId).ShouldBe(expected: (RunDamage.SourceKind.Structure, Slot0));
        Items(session: twin).ShouldBe(expected: items);
        Items(session: session).ShouldBe(expected: items);
    }

    /// <summary>
    /// E145: a raced player shot and tower step commit in one host order and resolve once. Six threaded rounds race
    /// them; two deterministic rounds then run each host order (shot then step, step then shot), so both orders are
    /// proven whichever order the threads take (07-29 1D1-IN-02).
    /// </summary>
    [Fact]
    public async Task Phase07_E145_ConcurrentShotsResolveOnce()
    {
        var orders = new System.Collections.Generic.HashSet<bool>();
        for (int round = 0; round < 6; round++)
        {
            _ = orders.Add(item: await ShotRound(shotFirst: null));
        }

        orders.ShouldNotBeEmpty();
        (await ShotRound(shotFirst: true), await ShotRound(shotFirst: false)).ShouldBe(expected: (true, false));
        FoundationSession pair = Phase07OrderTests.Plain();
        Tower(session: pair, id: TowerId, x: TowerX, tier: 1);
        Tower(session: pair, id: "left.tower.2", x: -41_000, tier: 1);
        Hostile(session: pair, id: "hostile-a", contactX: -31_000, health: 14);
        pair.Step(elapsedMilliseconds: 1000);
        Arrows(session: pair).Select(selector: arrow => arrow.SourceId)
                .ShouldBe(expected: [Slot0, "left.tower.2.guard-0"]);
        pair.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact kill = Impacts(session: pair).ShouldHaveSingleItem();
        (kill.ArrowId, kill.Hit.ShouldNotBeNull().Lethal).ShouldBe(expected: (1L, true));
        Root(session: pair).Combat.FatalHits.ShouldHaveSingleItem().SourceId.ShouldBe(expected: Slot0);
    }

    /// <summary>Hostile Defense impacts on a tower record its attacker; stale and forged pairs drop.</summary>
    [Fact]
    public void GuardAttackers_DefenseImpacts_RecordAndPrune()
    {
        FoundationSession dying = Besieged(archerHealth: 14);
        RunCampGuards.Attacker pair = Root(session: dying).Camp.Guards.Attackers.ShouldHaveSingleItem();
        RunProjectiles.Impact impact = Impacts(session: dying).ShouldHaveSingleItem();
        (pair.StructureId, pair.SurvivorId, pair.At).ShouldBe(expected: (TowerId, "archer", impact.At));
        dying.Step(elapsedMilliseconds: 1000);
        Health(session: dying, id: "archer").ShouldBe(expected: 0);
        Root(session: dying).Camp.Guards.Attackers.ShouldBeEmpty();
        FoundationSession session = Besieged(archerHealth: 100);
        Phase07OrderTests.RoundTrip(session: session);
        byte[] baseline = session.CaptureRunSnapshot();
        long elapsed = Root(session: session).ElapsedMilliseconds;
        Action<JsonObject>[] edits =
        [
            root => Attacker(root: root)["StructureId"] = "left.tower.9",
            root => Attacker(root: root)["StructureId"] = "left.wall.1",
            root => Attacker(root: root)["SurvivorId"] = "survivor-02",
            root => Attacker(root: root)["SurvivorId"] = "ghost",
            root => Attacker(root: root)["At"] = elapsed + 1,
            root => Attacker(root: root)["At"] = -1,
            root => Phase07CampSeamTests.Rows(root: root, section: "Guards", name: "Attackers").Add(
                    item: Attacker(root: root).DeepClone()),
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: edit);
        }

        RunWorld world = Root(session: session).World;
        RunWorld.Defense tower = Phase07OrderTests.Defense(session: session, id: TowerId).ShouldNotBeNull();
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Replace(oldValue: tower,
                newValue: tower with { Living = false, Health = 0 }))).ShouldBeTrue();
        Root(session: session).Camp.Guards.Attackers.ShouldBeEmpty();
        FoundationSession walled = Phase07OrderTests.Plain(contactX: 100_000);
        Phase07SafetyTests.Seed(session: walled, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: "left.wall.1", kind: RunCampSites.SiteKind.Wall, x: TowerX,
                    tier: 1, last: 1);
            Phase07OrderTests.Body(root: root, id: "left.wall.1", x: TowerX, completed: true, wall: true,
                    health: 250, maximum: 250);
        });
        Hostile(session: walled, id: "archer", contactX: TowerX + 15_000, bow: true);
        walled.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: TowerX, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        walled.Step(elapsedMilliseconds: 1000);
        Impacts(session: walled).ShouldHaveSingleItem().Kind.ShouldBe(expected: RunProjectiles.Kind.Defense);
        Root(session: walled).Camp.Guards.Attackers.ShouldBeEmpty();
    }

    /// <summary>Tower arrows stop at terrain and pass friends, walls and animals that a player's arrow hits.</summary>
    [Fact]
    public void GuardFlight_TerrainFriendsAndWildlife_FollowCommonRules()
    {
        FoundationSession blocked = Tracer();
        RunWorld world = Root(session: blocked).World;
        blocked.TryReplaceRunWorld(candidate: new RunWorld(origin: world.Origin,
                groundContactSubunits: world.GroundContactSubunits, mainBuilding: world.MainBuilding,
                ranges: world.Settings, defenses: world.Defenses, blockers: [new RunWorld.Blocker(id: "rock",
                        minimum: new RunWorld.Point(x: -30_000, y: 0), maximum: new RunWorld.Point(x: -29_500,
                                y: 10_000))], hostiles: world.Hostiles, anchors: world.Anchors,
                survivorBarriers: world.SurvivorBarriers)).ShouldBeTrue();
        blocked.Step(elapsedMilliseconds: 1000);
        blocked.Step(elapsedMilliseconds: 1000);
        RunProjectiles.Impact stop = Impacts(session: blocked).ShouldHaveSingleItem();
        (stop.Kind, stop.TargetId, stop.Damage, stop.SourceKind).ShouldBe(expected:
                (RunProjectiles.Kind.Terrain, "rock", 0m, RunDamage.SourceKind.Structure));
        Health(session: blocked, id: "hostile-a").ShouldBe(expected: 100);
        Phase07OrderTests.RoundTrip(session: blocked);
        FoundationSession crowded = Phase07OrderTests.Plain(contactX: -29_000);
        Tower(session: crowded, id: TowerId, x: TowerX, tier: 1);
        Phase07SafetyTests.Seed(session: crowded, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: "left.wall.1", kind: RunCampSites.SiteKind.Wall, x: -30_000,
                    tier: 1, last: 1);
            Phase07OrderTests.Body(root: root, id: "left.wall.1", x: -30_000, completed: true, wall: true,
                    health: 250, maximum: 250);
        });
        Hostile(session: crowded, id: "hostile-a", contactX: -36_000);
        crowded.Step(elapsedMilliseconds: 1000);
        crowded.Step(elapsedMilliseconds: 1000);
        Health(session: crowded, id: "hostile-a").ShouldBe(expected: 86);
        Root(session: crowded).Population.Survivors.Where(predicate: survivor => !survivor.Hostile)
                .All(predicate: survivor => survivor.Health == 100).ShouldBeTrue();
        Phase07OrderTests.Defense(session: crowded, id: "left.wall.1").ShouldNotBeNull().Health
                .ShouldBe(expected: 250);
        FoundationSession wild = Tracer();
        Phase07SafetyTests.Seed(session: wild, edit: root => Animal(root: root, x: -35_600));
        wild.Step(elapsedMilliseconds: 1000);
        wild.Step(elapsedMilliseconds: 1000);
        Health(session: wild, id: "hostile-a").ShouldBe(expected: 86);
        Root(session: wild).Camp.Resources.Animals.ShouldHaveSingleItem().Health.ShouldBe(expected: 40);
        FoundationSession hunter = Phase07OrderTests.Plain();
        _ = Phase06MeleeTests.Equip(session: hunter, id: "IT-07", slot: "left-hand");
        _ = Phase06MeleeTests.Equip(session: hunter, id: "IT-02", slot: "right-hand", quantity: 3);
        Phase07SafetyTests.Seed(session: hunter, edit: root => Animal(root: root, x: -35_600));
        Hostile(session: hunter, id: "hostile-a", contactX: -36_000);
        hunter.Attack(controller: Phase06MeleeTests.Control(), sequence: 1, aim: new RunCombat.Aim(x: -36_000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        hunter.Step(elapsedMilliseconds: 1000);
        hunter.Step(elapsedMilliseconds: 1000);
        Health(session: hunter, id: "hostile-a").ShouldBe(expected: 100);
        Root(session: hunter).Camp.Resources.Animals.ShouldHaveSingleItem().Health.ShouldBeLessThan(expected: 40);
    }

    /// <summary>Guard slots never appear as survivors, people, activities, targets of actions or respawns.</summary>
    [Fact]
    public void GuardIntrinsic_TowerArchers_AreNeverSurvivors()
    {
        FoundationSession session = Phase07RecruitTests.Start();
        _ = Phase07RecruitTests.Fund(session: session, amount: 50);
        Tower(session: session, id: TowerId, x: TowerX, tier: 3);
        session.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Root(session: session);
        string[] slots = [.. root.Camp.Guards.Slots.Select(selector: slot => slot.Id)];
        slots.Length.ShouldBe(expected: 3);
        string[] named =
        [
            .. root.Population.Survivors.Select(selector: survivor => survivor.Id),
            .. RunCampPeople.Rows(root: root).Select(selector: row => row.SurvivorId),
            .. root.Camp.People.Activities.SelectMany(selector: activity => new[] { activity.SurvivorId,
                    activity.TargetId ?? string.Empty }),
            .. RunCampActions.Eligibilities(root: root, actor: Phase06MeleeTests.Survivor(session: session))
                    .Select(selector: row => row.TargetId ?? string.Empty),
        ];
        named.Intersect(second: slots, comparer: StringComparer.Ordinal).ShouldBeEmpty();
        Phase07RoleChangeTests.Role(session: session, sequence: 1, survivor: Slot0, role: "gatherer", price: 8)
                .ShouldBe(expected: (RunCamp.Status.SurvivorGone, false));
        Root(session: session).ShouldBeSameAs(expected: root);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 50);
        CheckLifecycleCounts();
        FoundationSession heir = Phase07OrderTests.Plain();
        Tower(session: heir, id: TowerId, x: TowerX, tier: 3);
        heir.Step(elapsedMilliseconds: 1000);
        Phase06MeleeTests.Enemy(session: heir, id: "enemy", x: -7500);
        heir.TryUpdateVitals(survivorId: Phase06MeleeTests.Owner, health: 1, stamina: 100).ShouldBeTrue();
        heir.AttackUncontrolled(survivorId: "enemy", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        heir.Step(elapsedMilliseconds: 1000);
        heir.Population.Candidates().Select(selector: survivor => survivor.Id).Intersect(
                second: Slots(session: heir).Select(selector: slot => slot.Id), comparer: StringComparer.Ordinal)
                .ShouldBeEmpty();
        var request = new RunSuccession.Request(sessionId: "combat", bindingId: "local", deathGeneration:
                heir.ReadSuccession(bindingId: "local").ShouldNotBeNull().DeathGeneration.GetValueOrDefault(),
                sequence: 1);
        RunSuccession.Outcome outcome = heir.RequestRespawns(requests: [request]).Single();
        outcome.Status.ShouldBe(expected: RunSuccession.Status.Assigned);
        string chosen = outcome.View.ShouldNotBeNull().SurvivorId.ShouldNotBeNull();
        chosen.ShouldStartWith(expected: "survivor-");
        Root(session: heir).Population.Survivors.Any(predicate: survivor => !survivor.Hostile
                && StringComparer.Ordinal.Equals(x: survivor.Id, y: chosen)).ShouldBeTrue();
    }

    internal const string TowerId = "left.tower.1";

    internal const string Slot0 = "left.tower.1.guard-0";

    internal const long TowerX = -21_000;

    /// <summary>Seeds a completed tower with no order and its completed, living Defense at the given health.</summary>
    internal static void Tower(FoundationSession session, string id, long x, int tier, decimal? health = null)
    {
        decimal maximum = RunCampSites.TierOf(definitions: session.Definitions, kind: RunCampSites.SiteKind.Tower,
                tier: tier).MaximumHealth;
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: id, kind: RunCampSites.SiteKind.Tower, x: x, tier: tier,
                    last: tier);
            Phase07OrderTests.Body(root: root, id: id, x: x, completed: true, wall: false,
                    health: health ?? maximum, maximum: maximum);
        });
    }

    /// <summary>Adds a hostile stand-in whose contact is the world x, optionally armed with bow and arrows.</summary>
    internal static void Hostile(FoundationSession session, string id, decimal contactX, decimal health = 100,
            bool bow = false)
    {
        Phase06MeleeTests.Enemy(session: session, id: id,
                x: contactX - Root(session: session).World.Origin.X, health: health);
        if (bow)
        {
            _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
            _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id, quantity: 30);
        }
    }

    /// <summary>Starts the tracer: a plain session, a completed tier-1 left.tower.1 and hostile-a 15 u away.</summary>
    internal static FoundationSession Tracer(decimal health = 100)
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: session, id: "hostile-a", contactX: -36_000, health: health);
        return session;
    }

    /// <summary>Reads the committed publication.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Reads the committed guard slots.</summary>
    internal static ImmutableArray<RunCampGuards.Slot> Slots(FoundationSession session)
    {
        return Root(session: session).Camp.Guards.Slots;
    }

    /// <summary>Reads the committed arrows in flight.</summary>
    internal static ImmutableArray<RunProjectiles.Arrow> Arrows(FoundationSession session)
    {
        return Root(session: session).Combat.Arrows;
    }

    /// <summary>Reads the impacts resolved by the last step.</summary>
    internal static ImmutableArray<RunProjectiles.Impact> Impacts(FoundationSession session)
    {
        return Root(session: session).Combat.Impacts;
    }

    /// <summary>Derives the guard mounts of the committed camp.</summary>
    internal static ImmutableArray<RunCampGuards.Mount> Mounts(FoundationSession session)
    {
        FoundationSession.RunPublication root = Root(session: session);
        return RunCampGuards.Mounts(sites: root.Camp.Sites, world: root.World, definitions: root.Definitions);
    }

    /// <summary>Reads one survivor's committed health.</summary>
    internal static decimal Health(FoundationSession session, string id)
    {
        return Root(session: session).Population.Survivors.Single(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: id)).Health;
    }

    /// <summary>Describes the inventory counter and every item for unchanged-inventory comparisons.</summary>
    internal static string Items(FoundationSession session)
    {
        RunInventory inventory = Root(session: session).Inventory;
        return inventory.NextItemId.ToString(provider: System.Globalization.CultureInfo.InvariantCulture) + "|"
                + string.Join(separator: '|', values: inventory.Items.Select(selector: item => item.ToString()));
    }

    /// <summary>Reads one combat array of the captured snapshot.</summary>
    internal static JsonArray Combat(FoundationSession session, string name)
    {
        return JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull()["Combat"].ShouldNotBeNull()
                [name].ShouldNotBeNull().AsArray();
    }

    /// <summary>Reads the numeric SourceKind member of a captured arrow, hit or impact row.</summary>
    internal static int Kind(JsonNode? node)
    {
        return node.ShouldNotBeNull()["SourceKind"].ShouldNotBeNull().GetValue<int>();
    }

    /// <summary>Gets the first captured arrow row.</summary>
    internal static JsonObject Arrow(JsonObject root)
    {
        return root["Combat"].ShouldNotBeNull()["Arrows"].ShouldNotBeNull()[0].ShouldNotBeNull().AsObject();
    }

    /// <summary>Gets the first captured impact row.</summary>
    internal static JsonObject Impact(JsonObject root)
    {
        return root["Combat"].ShouldNotBeNull()["Impacts"].ShouldNotBeNull()[0].ShouldNotBeNull().AsObject();
    }

    /// <summary>Destroys a completed structure in a captured snapshot: CompletedTier 0, a dead Defense row.</summary>
    internal static void Fall(JsonObject root, string id)
    {
        JsonObject defense = root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(predicate: row =>
                        StringComparer.Ordinal.Equals(x: row["Id"].ShouldNotBeNull().GetValue<string>(), y: id));
        defense["Living"] = false;
        defense["Health"] = 0;
        Phase07CampSeamTests.Rows(root: root, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(predicate: row =>
                        StringComparer.Ordinal.Equals(x: row["Id"].ShouldNotBeNull().GetValue<string>(), y: id))
                ["CompletedTier"] = 0;
    }

    /// <summary>Restores an edited snapshot successfully, then restores the baseline again.</summary>
    internal static void Accept(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject changed = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changed);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: changed.ToJsonString()),
                error: out string? error).ShouldBeTrue(customMessage: error);
        session.TryRestoreRunSnapshot(data: baseline, error: out error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    /// <summary>Adds one guard slot row to a captured snapshot.</summary>
    internal static void SeedSlot(JsonObject root, decimal readyAt, string id = Slot0, string structureId = TowerId)
    {
        Phase07CampSeamTests.Rows(root: root, section: "Guards", name: "Slots").Add(item: new JsonObject
        {
            ["Id"] = id,
            ["StructureId"] = structureId,
            ["ReadyAt"] = readyAt,
            ["TargetId"] = null,
        });
    }

    /// <summary>Adds one living deer at the x relative to the world origin to a captured snapshot.</summary>
    internal static void Animal(JsonObject root, decimal x)
    {
        Phase07CampSeamTests.Section(root: root, name: "Resources")["Animals"] = new JsonArray(new JsonObject
        {
            ["Id"] = "animal.1",
            ["Species"] = "deer",
            ["Zone"] = "left.forest",
            ["Day"] = 1,
            ["X"] = x,
            ["Facing"] = -1,
            ["Health"] = 40,
        });
    }

    /// <summary>Lists the launch time, origin and velocity of every arrow in flight from one slot.</summary>
    internal static string[] Shots(FoundationSession session, string slotId)
    {
        return [.. Arrows(session: session).Where(predicate: arrow => StringComparer.Ordinal.Equals(
                x: arrow.SourceId, y: slotId)).Select(selector: arrow => FormattableString.Invariant(
                        formattable: $"{arrow.LaunchedAt}:{arrow.Position}:{arrow.Velocity}:{arrow.Damage}"))];
    }

    /// <summary>Reads one top-level member of the captured snapshot as JSON text.</summary>
    internal static string Section(FoundationSession session, string name)
    {
        return JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull()[name].ShouldNotBeNull()
                .ToJsonString();
    }

    /// <summary>
    /// Starts a plain session at the tower whose tier-1 Construction frame has the given worker-seconds of its 30,
    /// three Building workers at the tower and hostile-a 15 u away from them.
    /// </summary>
    internal static FoundationSession Completion(decimal done)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: TowerX);
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Frame(root: root, id: TowerId, x: TowerX, health: 75, maximum: 300, done: done,
                    total: 30, kind: RunCampSites.SiteKind.Tower);
            Crew(session: session, root: root);
        });
        Hostile(session: session, id: "hostile-a", contactX: TowerX - 15_000);
        return session;
    }

    /// <summary>Formats one digit with the invariant culture.</summary>
    internal static string Digit(int value)
    {
        return value.ToString(provider: System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Runs one E145 round: the player's shot and a 1 000 ms host step, raced on threads (null) or in a fixed host
    /// order; the shot is accepted, both arrows are numbered once, the tower slot reloads once and every impact
    /// resolves once. Returns whether the player's arrow committed first.
    /// </summary>
    private static async Task<bool> ShotRound(bool? shotFirst)
    {
        FoundationSession session = Phase07OrderTests.Plain();
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", quantity: 3);
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Phase07SafetyTests.Seed(session: session, edit: root => SeedSlot(root: root, readyAt: 0));
        Hostile(session: session, id: "hostile-a", contactX: -30_000);
        RunCombat.Outcome outcome;
        if (shotFirst is null)
        {
            Task<RunCombat.Outcome> shot = Task.Run(function: () => Shoot(session: session));
            var step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                    cancellationToken: TestContext.Current.CancellationToken);
            await Task.WhenAll(shot, step);
            outcome = await shot;
        }
        else if (shotFirst.Value)
        {
            outcome = Shoot(session: session);
            session.Step(elapsedMilliseconds: 1000);
        }
        else
        {
            session.Step(elapsedMilliseconds: 1000);
            outcome = Shoot(session: session);
        }

        outcome.Status.ShouldBe(expected: RunCombat.Status.Accepted);
        long player = outcome.ArrowId.ShouldNotBeNull();
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: 2);
        Slots(session: session).ShouldHaveSingleItem().ReadyAt.ShouldBe(expected: 2400);
        var impacts = Impacts(session: session).ToList();
        for (int resolve = 0; resolve < 4; resolve++)
        {
            session.Step(elapsedMilliseconds: 1000);
            impacts.AddRange(collection: Impacts(session: session));
        }

        impacts.Select(selector: impact => impact.ArrowId).ShouldBeUnique();
        impacts.Any(predicate: impact => impact.ArrowId == player).ShouldBeTrue();
        decimal applied = impacts.Where(predicate: impact => impact.Kind == RunProjectiles.Kind.Survivor)
                .Sum(selector: impact => impact.Hit.ShouldNotBeNull().Damage);
        Health(session: session, id: "hostile-a").ShouldBe(expected: Math.Max(val1: 0, val2: 100 - applied));
        Root(session: session).Combat.FatalHits.Length.ShouldBeLessThanOrEqualTo(expected: 1);
        Root(session: session).Loot.Deaths.Count.ShouldBeLessThanOrEqualTo(expected: 1);
        return player == 1;
    }

    private static RunCombat.Outcome Shoot(FoundationSession session)
    {
        return session.Attack(controller: Phase06MeleeTests.Control(), sequence: 1,
                aim: new RunCombat.Aim(x: -30_000, y: 0));
    }

    private static void Crew(FoundationSession session, JsonObject root)
    {
        foreach (string worker in Phase07OrderTests.Crew)
        {
            Phase07OrderTests.Work(root: root, survivor: worker, position: Phase07OrderTests.Relative(
                    session: session, x: TowerX), target: TowerId);
        }
    }

    private static FoundationSession Upgrading(decimal done)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: TowerX);
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: TowerId, kind: RunCampSites.SiteKind.Tower, x: TowerX, tier: 1,
                    last: 1, order: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Upgrade, tier: 2,
                            paid: 60, total: 45, done: done));
            Phase07OrderTests.Body(root: root, id: TowerId, x: TowerX, completed: true, wall: false, health: 300,
                    maximum: 300);
            Crew(session: session, root: root);
        });
        Hostile(session: session, id: "hostile-a", contactX: TowerX - 15_000);
        return session;
    }

    private static FoundationSession Pair()
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Tower(session: session, id: "left.tower.2", x: -71_000, tier: 1);
        Hostile(session: session, id: "near-1", contactX: -36_000);
        Hostile(session: session, id: "near-2", contactX: -86_000);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    private static bool Shot(decimal contactX)
    {
        FoundationSession session = Phase07OrderTests.Plain();
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: session, id: "hostile-a", contactX: contactX);
        session.Step(elapsedMilliseconds: 1000);
        bool fired = Arrows(session: session).Length == 1;
        Slots(session: session).ShouldHaveSingleItem().TargetId.ShouldBe(expected: fired ? "hostile-a" : null);
        return fired;
    }

    private static string Ranked(bool attack, string rival, decimal rivalX)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 100_000);
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Hostile(session: session, id: "h-b", contactX: TowerX + 15_000, bow: true);
        Hostile(session: session, id: rival, contactX: rivalX);
        if (attack)
        {
            session.AttackUncontrolled(survivorId: "h-b", sequence: 1, aim: new RunCombat.Aim(x: TowerX, y: 0))
                    .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        }

        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Camp.Guards.Attackers.Length.ShouldBe(expected: attack ? 1 : 0);
        return Slots(session: session).ShouldHaveSingleItem().TargetId.ShouldNotBeNull();
    }

    private static void CheckIdleSites()
    {
        foreach (Action<JsonObject> idle in new Action<JsonObject>[]
                {
                    root => Phase07OrderTests.Place(root: root, id: TowerId, kind: RunCampSites.SiteKind.Tower,
                            x: TowerX),
                    root => Phase07OrderTests.Frame(root: root, id: TowerId, x: TowerX, health: 75, maximum: 300,
                            done: 0, total: 30, kind: RunCampSites.SiteKind.Tower),
                    root =>
                    {
                        Phase07OrderTests.Place(root: root, id: TowerId, kind: RunCampSites.SiteKind.Tower, x: TowerX,
                                tier: 1, last: 1);
                        Phase07OrderTests.Body(root: root, id: TowerId, x: TowerX, completed: true, wall: false,
                                health: 300, maximum: 300);
                        Fall(root: root, id: TowerId);
                    },
                })
        {
            FoundationSession session = Phase07OrderTests.Plain();
            Phase07SafetyTests.Seed(session: session, edit: idle);
            Hostile(session: session, id: "hostile-a", contactX: TowerX - 15_000);
            session.Step(elapsedMilliseconds: 1000);
            (Slots(session: session).Length, Arrows(session: session).Length).ShouldBe(expected: (0, 0));
            Mounts(session: session).ShouldBeEmpty();
        }
    }

    private static void CheckLifecycleCounts()
    {
        FoundationSession session = Completion(done: 27);
        string before = Census(session: session);
        session.Step(elapsedMilliseconds: 1000);
        Slots(session: session).ShouldHaveSingleItem();
        Census(session: session).ShouldBe(expected: before);
        RunWorld world = Root(session: session).World;
        RunWorld.Defense tower = Phase07OrderTests.Defense(session: session, id: TowerId).ShouldNotBeNull();
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Replace(oldValue: tower,
                newValue: tower with { Living = false, Health = 0 }))).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: session, id: TowerId).CompletedTier.ShouldBe(expected: 0);
        Slots(session: session).ShouldBeEmpty();
        Census(session: session).ShouldBe(expected: before);
    }

    private static string Census(FoundationSession session)
    {
        FoundationSession.RunPublication root = Root(session: session);
        return string.Join(separator: '|', values: new long[]
        {
            root.Population.Survivors.Length, RunCampPeople.Rows(root: root).Length, root.Inventory.NextItemId,
            root.Inventory.Items.Length, root.Loot.Targets.Count, root.Loot.Deaths.Count,
        });
    }

    private static FoundationSession Besieged(decimal archerHealth)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 100_000);
        Tower(session: session, id: TowerId, x: TowerX, tier: 1);
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07OrderTests.Place(root: root,
                id: "left.wall.1", kind: RunCampSites.SiteKind.Wall, x: 50_000));
        Hostile(session: session, id: "archer", contactX: TowerX + 15_000, health: archerHealth, bow: true);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: TowerX, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    private static JsonObject Attacker(JsonObject root)
    {
        return Phase07CampSeamTests.Rows(root: root, section: "Guards", name: "Attackers")[0].ShouldNotBeNull()
                .AsObject();
    }

    private static void RejectForgedImpacts(FoundationSession session)
    {
        byte[] struck = session.CaptureRunSnapshot();
        Accept(session: session, baseline: struck, edit: root => Retarget(impact: Impact(root: root),
                kind: RunProjectiles.Kind.Defense, sourceKind: 0, sourceId: "hostile-a"));
        Accept(session: session, baseline: struck, edit: root => Retarget(impact: Impact(root: root),
                kind: RunProjectiles.Kind.Wildlife, sourceKind: 0, sourceId: Phase06MeleeTests.Owner));
        Action<JsonObject>[] edits =
        [
            root =>
            {
                Impact(root: root)["TargetId"] = "survivor-02";
                Impact(root: root)["Hit"].ShouldNotBeNull()["TargetId"] = "survivor-02";
            },
            root => Impact(root: root)["SourceId"] = TowerId + ".guard-1",
            root => Impact(root: root)["SourceKind"] = 0,
            root => Retarget(impact: Impact(root: root), kind: RunProjectiles.Kind.Defense, sourceKind: 1,
                    sourceId: Slot0),
            root => Retarget(impact: Impact(root: root), kind: RunProjectiles.Kind.Defense, sourceKind: 0,
                    sourceId: Phase06MeleeTests.Owner),
            root => Retarget(impact: Impact(root: root), kind: RunProjectiles.Kind.Wildlife, sourceKind: 1,
                    sourceId: Slot0),
            root => Impact(root: root)["Hit"].ShouldNotBeNull().AsObject().Remove(propertyName: "SourceKind"),
            root => Impact(root: root)["Hit"].ShouldNotBeNull()["SourceKind"] = null,
            root => Impact(root: root).Remove(propertyName: "SourceKind"),
            root => Impact(root: root)["SourceKind"] = null,
            root => Impact(root: root).Remove(propertyName: "SourceId"),
            root => Impact(root: root)["SourceId"] = null,
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            Phase07CampSeamTests.RejectEdit(session: session, baseline: struck, edit: edit);
        }
    }

    private static void Retarget(JsonObject impact, RunProjectiles.Kind kind, int sourceKind, string sourceId)
    {
        impact["Kind"] = (int)kind;
        impact["Hit"] = null;
        impact["TargetId"] = kind == RunProjectiles.Kind.Defense ? TowerId : "animal.1";
        impact["SourceKind"] = sourceKind;
        impact["SourceId"] = sourceId;
    }

    private static string Rect(int x, int height)
    {
        return new RunCampDefinitions.PixelRect(x: x, y: 8, width: 8, height: height).ToString();
    }

    private static void RejectCollision(string tier, Action<JsonObject> edit)
    {
        const string Path = "content/config/structures.json";
        int limit = FoundationSession.RequiredRunResources.maximumBytes;
        JsonObject document = JsonNode.Parse(utf8Json: Phase06LoadTests.Resource(path: Path, limit: limit))
                .ShouldNotBeNull().AsObject();
        JsonObject row = document["tiers"].ShouldNotBeNull().AsArray().Select(selector: node =>
                node.ShouldNotBeNull().AsObject()).Single(predicate: node => StringComparer.Ordinal.Equals(
                        x: node["structureId"].ShouldNotBeNull().GetValue<string>(), y: tier));
        edit(obj: row["collision"].ShouldNotBeNull().AsObject());
        byte[] changed = Encoding.UTF8.GetBytes(s: document.ToJsonString());
        InvalidDataException error = Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(
                read: (candidate, size) => StringComparer.Ordinal.Equals(x: candidate, y: Path) ? changed
                        : Phase06LoadTests.Resource(path: candidate, limit: size)));
        error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + Path + ": " + tier + ".collision");
    }
}

using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves structure health and tiers: the Defense row as the single health authority with its maximum, the main
/// building as a real structure, three-tier progression from the completed main tier and the fireside limits.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07StructureTests
{
    /// <summary>New frames carry the destination tier maximum beside a quarter of it as health.</summary>
    [Fact]
    public void DefenseMaximum_NewFrames_CarryTierMaximum()
    {
        foreach ((long contact, string site, int price, decimal health, decimal maximum) in new[]
        {
            (-21_000L, "left.tower.1", 40, 75m, 300m), (-25_000L, Phase07OrderTests.Wall, 20, 62.5m, 250m),
        })
        {
            FoundationSession session = Phase07OrderTests.Authored(contactX: contact);
            _ = Phase07RecruitTests.Fund(session: session, amount: price);
            Phase07OrderTests.Build(session: session, sequence: 1, site: site, price: price)
                    .ShouldBe(expected: (RunCamp.Status.Accepted, false));
            RunWorld.Defense frame = Phase07OrderTests.Defense(session: session, id: site).ShouldNotBeNull();
            (frame.Health, frame.Maximum).ShouldBe(expected: (health, (decimal?)maximum));
            JsonElement row = Phase07OrderTests.Row(session: session, id: site);
            (Phase07OrderTests.Text(row: row, name: "State"), row.GetProperty(propertyName: "Health").GetDecimal(),
                    row.GetProperty(propertyName: "Maximum").GetDecimal()).ShouldBe(expected: ("Frame", health,
                            maximum));
        }
    }

    /// <summary>Snapshots keep a frame's health and maximum, and a non-camp defense keeps a null maximum.</summary>
    [Fact]
    public void DefenseMaximum_SnapshotRoundTrip_KeepsHealthAndMaximum()
    {
        FoundationSession session = TowerFrame();
        Phase07OrderTests.AddDefense(session: session, defense: new RunWorld.Defense(id: "test.barricade",
                contact: new RunWorld.Point(x: 40_000, y: 0), completed: true, living: true, isWall: false));
        Phase07OrderTests.RoundTrip(session: session);
        JsonArray defenses = Defenses(root: Parse(data: session.CaptureRunSnapshot()));
        JsonNode frame = Find(defenses: defenses, id: "left.tower.1");
        (frame["Health"].ShouldNotBeNull().GetValue<decimal>(), frame["Maximum"].ShouldNotBeNull()
                .GetValue<decimal>()).ShouldBe(expected: (75m, 300m));
        JsonObject barricade = Find(defenses: defenses, id: "test.barricade").AsObject();
        barricade.ContainsKey(propertyName: "Maximum").ShouldBeTrue();
        barricade["Maximum"].ShouldBeNull();
        Phase07OrderTests.Defense(session: session, id: "test.barricade").ShouldNotBeNull().Maximum.ShouldBeNull();
    }

    /// <summary>Invalid maximum values and a mismatched wall flag reject the restore atomically.</summary>
    [Fact]
    public void DefenseMaximum_InvalidValues_RejectAtomically()
    {
        FoundationSession session = TowerFrame();
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (decimal maximum in new[] { 0m, -1m, 70m })
        {
            RejectEdit(session: session, baseline: baseline, edit: root =>
                    Find(defenses: Defenses(root: root), id: "left.tower.1")["Maximum"] = maximum);
        }

        RejectEdit(session: session, baseline: baseline, edit: root =>
                Find(defenses: Defenses(root: root), id: "left.tower.1").AsObject().Remove(propertyName: "Maximum"));
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Find(defenses: Defenses(root: root), id: "left.tower.1")["IsWall"] = true);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        RunWorld world = before.World;
        var over = new RunWorld.Defense(id: "test.over", contact: new RunWorld.Point(x: 40_000, y: 0),
                completed: true, living: true, isWall: false, health: 301, maximum: 300);
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Add(item: over)))
                .ShouldBeFalse();
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    /// <summary>Six-argument defenses keep a null maximum, take hostile arrows as before and round-trip.</summary>
    [Fact]
    public void DefenseMaximum_DeliveredDefenses_KeepNullMaximum()
    {
        FoundationSession field = RunCombatFixture.Create(mode: "field", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        Phase07OrderTests.Root(session: field).World.Defenses.ShouldNotBeEmpty();
        Phase07OrderTests.Root(session: field).World.Defenses.ShouldAllBe(elementPredicate: defense =>
                defense.Maximum == null);
        Phase07OrderTests.RoundTrip(session: field);
        var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [new RunWorld.Defense(id: "wall",
                        contact: new RunWorld.Point(x: -5600, y: 0), completed: true, living: true, isWall: true,
                        health: 30)], blockers: [], hostiles: [], anchors: []);
        FoundationSession session = Phase06MeleeTests.Start(world: world);
        Archer(session: session, position: -2000, arrows: 1);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new RunCombat.Aim(x: -10000, y: 0))
                .Status.ShouldBe(expected: RunCombat.Status.Accepted);
        session.Step(elapsedMilliseconds: 1200);
        RunProjectiles.Impact impact = Phase07OrderTests.Root(session: session).Combat.Impacts.Single();
        (impact.Kind, impact.TargetId, impact.Damage, impact.At).ShouldBe(expected: (RunProjectiles.Kind.Defense,
                "wall", 22m, 134m));
        RunWorld.Defense wall = Phase07OrderTests.Defense(session: session, id: "wall").ShouldNotBeNull();
        (wall.Health, wall.Living, wall.Maximum).ShouldBe(expected: (8m, true, (decimal?)null));
        Phase07OrderTests.RoundTrip(session: session);
        JsonElement row = session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Defenses")
                .EnumerateArray().Single();
        row.EnumerateObject().Select(selector: member => member.Name).ShouldBe(expected:
                ["Id", "X", "Y", "Living", "Completed", "IsWall"]);
    }

    /// <summary>A survivor held at an active portal face is traced where movement holds it, so arrows agree.</summary>
    [Fact]
    public void ArrowTrace_BarrierHeldTarget_MatchesStandingTarget()
    {
        (string target, decimal at, decimal damage, decimal position) held = FaceShot(held: true);
        held.ShouldBe(expected: FaceShot(held: false));
        (held.target, held.damage, held.position).ShouldBe(expected: (Phase06MeleeTests.Owner, 22m, 99_000m));
    }

    /// <summary>A production start holds the main building with real health; plain and Phase 6 starts do not.</summary>
    [Fact]
    public void MainBuilding_ProductionStart_SeedsStructureAndHealth()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "combat", playerId: "host", actorId: "actor",
                read: Phase06LoadTests.Resource);
        FoundationSession.RunPublication root = Phase07OrderTests.Root(session: session);
        RunCampSites.Structure main = Phase07OrderTests.Structure(session: session, id: RunCampSites.MainId);
        (main.Kind, main.Side, main.X, main.CompletedTier, main.LastCompletedTier).ShouldBe(expected:
                (RunCampSites.SiteKind.Main, RunCampSites.Side.Center, 0L, 1, 1));
        main.Order.ShouldBeNull();
        RunWorld.Defense body = Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull();
        (body.Contact, body.Completed, body.Living, body.IsWall, body.Health, body.Maximum).ShouldBe(expected:
                (root.World.MainBuilding, true, true, false, 600m, (decimal?)600m));
        JsonElement row = Phase07OrderTests.Row(session: session, id: RunCampSites.MainId);
        (Phase07OrderTests.Text(row: row, name: "Kind"), Phase07OrderTests.Text(row: row, name: "State"),
                row.GetProperty(propertyName: "Tier").GetInt32(), row.GetProperty(propertyName: "Health").GetDecimal(),
                row.GetProperty(propertyName: "Maximum").GetDecimal()).ShouldBe(expected: ("Main", "Completed", 1,
                        600m, 600m));
        Phase07OrderTests.Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
        Phase07OrderTests.RoundTrip(session: session);
        FoundationSession plain = Phase07OrderTests.Plain();
        FoundationSession field = RunCombatFixture.Create(mode: "field", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        foreach (FoundationSession other in new[] { plain, field })
        {
            RunCampSites.Find(state: Phase07OrderTests.Root(session: other).Camp.Sites, id: RunCampSites.MainId)
                    .ShouldBeNull();
            Phase07OrderTests.Defense(session: other, id: RunCampSites.MainId).ShouldBeNull();
        }
    }

    /// <summary>The camp-breach ranged stand-in damages the main building through fixture-structure-attack.</summary>
    [Fact]
    public void MainBuilding_CampBreach_TakesStructureAttack()
    {
        FoundationSession session = RunCombatFixture.Create(mode: "camp-breach", sessionId: "combat",
                playerId: "host", actorId: "actor", definitions: RunDefinitions.Default);
        (long left, long right) borders = Phase07OrderTests.Borders(session: session);
        session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, 1), kind: "fixture-structure-attack",
                request: JsonSerializer.SerializeToElement(value: new
                {
                    Attacker = "fixture.camp.ranged",
                    Target = RunCampSites.MainId,
                })).status.ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health
                .ShouldBe(expected: 578);
        Phase07OrderTests.Root(session: session).Combat.Impacts.Where(predicate: impact =>
                impact.Kind == RunProjectiles.Kind.Defense).ShouldHaveSingleItem().TargetId
                .ShouldBe(expected: RunCampSites.MainId);
        Phase07OrderTests.Borders(session: session).ShouldBe(expected: borders);
    }

    /// <summary>Main tiers 2 and 3 completed by workers raise the fireside limit to 12 and 16 (B-15).</summary>
    [Fact]
    public void MainCompletion_RealUpgrade_RaisesFiresideLimits()
    {
        FoundationSession session = MainSession(tier: 1, target: 2, done: 0, workers: 3);
        Work(session: session, steps: 29);
        Limit(session: session).ShouldBe(expected: 8);
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 1000);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        Limit(session: session).ShouldBe(expected: 12);
        Phase07OrderTests.Structure(session: session, id: RunCampSites.MainId).CompletedTier.ShouldBe(expected: 2);
        Phase07RecruitTests.Grow(session: session, count: 4, role: session.Definitions.InitialRole);
        Counts(session: session).Fireside.ShouldBe(expected: 11);
        _ = Phase07RecruitTests.Fund(session: session, amount: 24);
        Phase07RecruitTests.Recruit(session: session, sequence: 1).ShouldBe(expected: (RunCamp.Status.Accepted,
                false));
        Phase07RecruitTests.Recruit(session: session, sequence: 2).ShouldBe(
                expected: (RunCamp.Status.FiresideFull, false));
        Phase07OrderTests.Seed(session: session, edit: root => MainRow(root: root)["Order"] = JsonNode.Parse(
                json: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Upgrade, tier: 3, paid: 500,
                        total: 150, done: 0)));
        Work(session: session, steps: 49);
        Limit(session: session).ShouldBe(expected: 12);
        session.Step(elapsedMilliseconds: 1000);
        Limit(session: session).ShouldBe(expected: 16);
        Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health
                .ShouldBe(expected: 3200);
    }

    /// <summary>E110: completions follow the configured tier values and tiers follow the completed main tier.</summary>
    [Fact]
    public void Phase07_E110_TiersFollowConfiguredValues()
    {
        Completes(kind: Main, target: 2, health: 600, expected: 1400);
        Completes(kind: Main, target: 3, health: 1400, expected: 3200);
        Completes(kind: Wall, target: 1, health: 62.5m, expected: 250);
        Completes(kind: Wall, target: 2, health: 250, expected: 900);
        Completes(kind: Wall, target: 3, health: 900, expected: 2200);
        Completes(kind: Tower, target: 1, health: 75, expected: 300);
        Completes(kind: Tower, target: 2, health: 300, expected: 800);
        Completes(kind: Tower, target: 3, health: 800, expected: 1600);
        Completes(kind: Wall, target: 2, health: 225, expected: 900, rebuild: true);
        foreach (int tier in new[] { 1, 2, 3 })
        {
            FoundationSession session = Phase07OrderTests.Plain();
            Phase07RecruitTests.MainTier(session: session, tier: tier);
            Requirements(session: session, tier: tier).ShouldBe(expected: (Accepted, Accepted, Accepted));
            Phase07RecruitTests.MainTier(session: session, tier: tier - 1);
            Requirements(session: session, tier: tier).ShouldBe(expected: (Required, Required, Accepted));
            if (tier >= 2)
            {
                Phase07RecruitTests.MainTier(session: session, tier: tier - 2);
                Requirement(session: session, kind: Main, tier: tier).ShouldBe(expected: Required);
            }

            foreach (RunCampSites.SiteKind kind in new[] { Main, Wall, Tower })
            {
                Requirement(session: session, kind: kind, tier: 4).ShouldBe(expected: RunCamp.Status.HighestTier);
                Requirement(session: session, kind: kind, tier: 0).ShouldBe(expected: RunCamp.Status.NotEligible);
            }
        }
    }

    /// <summary>E111: only the completed main unlocks tiers; one completion changes no other structure.</summary>
    [Fact]
    public void Phase07_E111_OnlyCompletedMainUnlocksTiers()
    {
        FoundationSession pending = Phase07OrderTests.Plain();
        Phase07RecruitTests.MainTier(session: pending, tier: 1, upgradeTo: 2);
        Requirements(session: pending, tier: 2).ShouldBe(expected: (Required, Required, Accepted));
        Limit(session: pending).ShouldBe(expected: 8);
        FoundationSession high = Phase07OrderTests.Plain();
        Phase07OrderTests.Seed(session: high, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: Phase07OrderTests.Wall, kind: Wall, x: -25_000, tier: 3, last: 3);
            Phase07OrderTests.Body(root: root, id: Phase07OrderTests.Wall, x: -25_000, completed: true, wall: true,
                    health: 2200, maximum: 2200);
            Phase07OrderTests.Place(root: root, id: "left.tower.1", kind: Tower, x: -21_000, tier: 3, last: 3);
            Phase07OrderTests.Body(root: root, id: "left.tower.1", x: -21_000, completed: true, wall: false,
                    health: 1600, maximum: 1600);
        });
        Limit(session: high).ShouldBe(expected: 8);
        Requirements(session: high, tier: 2).ShouldBe(expected: (Required, Required, Accepted));
        FoundationSession mixed = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07OrderTests.Seed(session: mixed, edit: root =>
        {
            Phase07OrderTests.Frame(root: root, id: Phase07OrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 19.5m);
            Phase07OrderTests.Frame(root: root, id: "left.tower.1", x: -21_000, health: 75, maximum: 300, done: 3,
                    total: 30, kind: Tower);
            Phase07OrderTests.Place(root: root, id: Phase07OrderTests.RightWall, kind: Wall, x: 25_000, tier: 1,
                    last: 1);
            Phase07OrderTests.Body(root: root, id: Phase07OrderTests.RightWall, x: 25_000, completed: true,
                    wall: true, health: 120, maximum: 250);
            Phase07OrderTests.Work(root: root, survivor: "survivor-02",
                    position: Phase07OrderTests.Relative(session: mixed, x: -25_000), target: Phase07OrderTests.Wall);
        });
        string others = Phase07OrderTests.Others(session: mixed, except: Phase07OrderTests.Wall);
        mixed.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: mixed, id: Phase07OrderTests.Wall).CompletedTier.ShouldBe(expected: 1);
        Phase07OrderTests.Others(session: mixed, except: Phase07OrderTests.Wall).ShouldBe(expected: others);
        foreach (int tier in new[] { 1, 2, 3 })
        {
            FoundationSession stash = Phase07OrderTests.Plain();
            Phase07RecruitTests.MainTier(session: stash, tier: tier);
            RunInventory inventory = stash.Inventory;
            RunDefinitions.Size grid = inventory.StashGrid;
            RunStash.DepositNew(inventory: inventory, definitions: stash.Definitions, definitionId: "IT-01",
                    quantity: ((grid.Width * grid.Height) + 1) * 100).ShouldNotBeNull().StashPageCount
                    .ShouldBeGreaterThan(expected: inventory.StashPageCount);
        }
    }

    /// <summary>E112: an empty camp uses the initial main tier and unbuilt sites grant nothing.</summary>
    [Fact]
    public void Phase07_E112_EmptyCampUsesInitialMainTier()
    {
        FoundationSession plain = Phase07OrderTests.Plain();
        Phase07OrderTests.Root(session: plain).Camp.Sites.Structures.ShouldBeEmpty();
        Requirement(session: plain, kind: Wall, tier: 1).ShouldBe(expected: Accepted);
        Requirement(session: plain, kind: Wall, tier: 2).ShouldBe(expected: Required);
        RunCampActions.Eligibilities(root: Phase07OrderTests.Root(session: plain),
                actor: Phase06MeleeTests.Survivor(session: plain)).ShouldNotContain(elementPredicate: row =>
                        Phase07OrderTests.Same(left: row.Kind, right: "camp-build"));
        FoundationSession authored = Phase07OrderTests.Authored(contactX: 0);
        JsonElement row = Phase07OrderTests.Row(session: authored, id: Phase07OrderTests.Wall);
        (row.GetProperty(propertyName: "Tier").GetInt32(), Phase07OrderTests.Text(row: row, name: "State"))
                .ShouldBe(expected: (0, "Unbuilt"));
        Phase07OrderTests.Defense(session: authored, id: Phase07OrderTests.Wall).ShouldBeNull();
        Phase07OrderTests.Borders(session: authored).ShouldBe(expected: (-12_000L, 12_000L));
        Limit(session: authored).ShouldBe(expected: 8);
        _ = Phase07RecruitTests.Fund(session: authored, amount: 20);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: authored);
        Phase07OrderTests.Build(session: authored, sequence: 1, site: RunCampSites.MainId, price: 20)
                .ShouldBe(expected: (RunCamp.Status.NotEligible, false));
        Phase07OrderTests.Root(session: authored).ShouldBeSameAs(expected: before);
    }

    /// <summary>E113: a pending upgrade keeps the old tier; same-step completions follow ordinal ID order.</summary>
    [Fact]
    public void Phase07_E113_UpgradesKeepTheOldTierUntilComplete()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07OrderTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: Phase07OrderTests.Wall, kind: Wall, x: -25_000, tier: 1, last: 1,
                    order: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Upgrade, tier: 2, paid: 60,
                            total: 35, done: 0));
            Phase07OrderTests.Body(root: root, id: Phase07OrderTests.Wall, x: -25_000, completed: true, wall: true,
                    health: 100, maximum: 250);
            Phase07OrderTests.Work(root: root, survivor: "survivor-02",
                    position: Phase07OrderTests.Relative(session: session, x: -25_000), target: Phase07OrderTests.Wall);
        });
        for (int step = 1; step < 35; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            RunWorld.Defense pending = Phase07OrderTests.Defense(session: session, id: Phase07OrderTests.Wall)
                    .ShouldNotBeNull();
            (pending.Completed, pending.Health, pending.Maximum).ShouldBe(expected: (true, 100m, (decimal?)250m));
            Phase07OrderTests.Structure(session: session, id: Phase07OrderTests.Wall).CompletedTier
                    .ShouldBe(expected: 1);
            Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        }

        session.Step(elapsedMilliseconds: 1000);
        RunWorld.Defense upgraded = Phase07OrderTests.Defense(session: session, id: Phase07OrderTests.Wall)
                .ShouldNotBeNull();
        (upgraded.Completed, upgraded.Health, upgraded.Maximum).ShouldBe(expected: (true, 900m, (decimal?)900m));
        Phase07OrderTests.Structure(session: session, id: Phase07OrderTests.Wall).CompletedTier.ShouldBe(expected: 2);
        FoundationSession pair = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07OrderTests.Seed(session: pair, edit: root =>
        {
            Phase07OrderTests.Frame(root: root, id: "left.tower.1", x: -21_000, health: 75, maximum: 300,
                    done: 29.5m, total: 30, kind: Tower);
            Phase07OrderTests.Frame(root: root, id: Phase07OrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 19.5m);
            Phase07OrderTests.Work(root: root, survivor: "survivor-02",
                    position: Phase07OrderTests.Relative(session: pair, x: -21_000), target: "left.tower.1");
            Phase07OrderTests.Work(root: root, survivor: "survivor-03",
                    position: Phase07OrderTests.Relative(session: pair, x: -25_000), target: Phase07OrderTests.Wall);
        });
        pair.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.OrderEvents(session: pair).ShouldBe(expected:
                [(RunCamp.EventKind.OrderCompleted, "left.tower.1"),
                    (RunCamp.EventKind.OrderCompleted, Phase07OrderTests.Wall)]);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: pair);
        JsonObject skipped = Parse(data: pair.CaptureRunSnapshot());
        Phase07CampSeamTests.Rows(root: skipped, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Phase07OrderTests.Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(),
                        right: Phase07OrderTests.Wall))
                ["Order"] = JsonNode.Parse(json: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Upgrade,
                        tier: 3, paid: 140, total: 50, done: 0));
        pair.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: skipped.ToJsonString()), error: out string? error)
                .ShouldBeFalse();
        error.ShouldNotBeNullOrEmpty();
        Phase07OrderTests.Root(session: pair).ShouldBeSameAs(expected: before);
    }

    /// <summary>E114: worker-seconds accrue exactly, exterior work stops at nightfall, work never overshoots.</summary>
    [Fact]
    public void Phase07_E114_WorkerSecondsAccrueExactly()
    {
        Accrued(workers: 1, steps: 7, milliseconds: 333).ShouldBe(expected: 2.331m);
        Accrued(workers: 3, steps: 1, milliseconds: 250).ShouldBe(expected: 0.75m);
        FoundationSession night = Phase07OrderTests.Plain(contactX: -25_000);
        night.Step(elapsedMilliseconds: 599_500);
        Phase07OrderTests.Seed(session: night, edit: root =>
        {
            Phase07OrderTests.Frame(root: root, id: Phase07OrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 0);
            Phase07OrderTests.Work(root: root, survivor: "survivor-02",
                    position: Phase07OrderTests.Relative(session: night, x: -25_000), target: Phase07OrderTests.Wall);
            SeedMain(root: root, tier: 1, target: 2, done: 0, health: 600);
            Phase07OrderTests.Work(root: root, survivor: "survivor-03",
                    position: Phase07OrderTests.Relative(session: night, x: 0), target: RunCampSites.MainId);
        });
        night.Step(elapsedMilliseconds: 1000);
        Done(session: night, id: Phase07OrderTests.Wall).ShouldBe(expected: 0.5m);
        Done(session: night, id: RunCampSites.MainId).ShouldBe(expected: 1m);
        FoundationSession cap = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07OrderTests.Seed(session: cap, edit: root =>
        {
            Phase07OrderTests.Frame(root: root, id: Phase07OrderTests.Wall, x: -25_000, health: 40.5m, maximum: 250,
                    done: 19.5m);
            foreach (string worker in Phase07OrderTests.Crew)
            {
                Phase07OrderTests.Work(root: root, survivor: worker,
                        position: Phase07OrderTests.Relative(session: cap, x: -25_000), target: Phase07OrderTests.Wall);
            }
        });
        cap.Step(elapsedMilliseconds: 100);
        JsonElement row = Phase07OrderTests.Row(session: cap, id: Phase07OrderTests.Wall);
        row.GetProperty(propertyName: "WorkDone").GetDecimal().ShouldBe(expected: 19.8m);
        cap.Step(elapsedMilliseconds: 1000);
        RunWorld.Defense done = Phase07OrderTests.Defense(session: cap, id: Phase07OrderTests.Wall).ShouldNotBeNull();
        done.Health.ToString(provider: CultureInfo.InvariantCulture).ShouldBe(expected: "250");
        done.Maximum.ShouldBe(expected: 250);
        Phase07OrderTests.OrderEvents(session: cap).ShouldBe(expected:
                [(RunCamp.EventKind.OrderCompleted, Phase07OrderTests.Wall)]);
    }

    /// <summary>E115: a completed order commits once, round-trips unchanged and a restore never completes it.</summary>
    [Fact]
    public void Phase07_E115_CompletionCommitsOnce()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07OrderTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Frame(root: root, id: Phase07OrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 19);
            Phase07OrderTests.Work(root: root, survivor: "survivor-02",
                    position: Phase07OrderTests.Relative(session: session, x: -25_000), target: Phase07OrderTests.Wall);
        });
        session.Step(elapsedMilliseconds: 500);
        byte[] early = session.CaptureRunSnapshot();
        session.Step(elapsedMilliseconds: 500);
        string completed = Phase07OrderTests.Others(session: session, except: string.Empty);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Phase07OrderTests.OrderEvents(session: session).ShouldBe(expected:
                [(RunCamp.EventKind.OrderCompleted, Phase07OrderTests.Wall)]);
        Phase07OrderTests.Others(session: session, except: string.Empty).ShouldBe(expected: completed);
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Others(session: session, except: string.Empty).ShouldBe(expected: completed);
        FoundationSession restored = Phase07CampSeamTests.Load(data: early);
        Done(session: restored, id: Phase07OrderTests.Wall).ShouldBe(expected: 19.5m);
        Phase07OrderTests.Defense(session: restored, id: Phase07OrderTests.Wall).ShouldNotBeNull().Completed
                .ShouldBeFalse();
        Phase07OrderTests.OrderEvents(session: restored).ShouldBeEmpty();
        restored.Step(elapsedMilliseconds: 500);
        Phase07OrderTests.OrderEvents(session: restored).ShouldBe(expected:
                [(RunCamp.EventKind.OrderCompleted, Phase07OrderTests.Wall)]);
        restored.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.OrderEvents(session: restored).Length.ShouldBe(expected: 1);
        Phase07OrderTests.Structure(session: restored, id: Phase07OrderTests.Wall).CompletedTier.ShouldBe(expected: 1);
    }

    /// <summary>E116: a recruit racing the completing Step of the main upgrade commits in one host order.</summary>
    [Fact]
    public async Task Phase07_E116_RecruitRaceFollowsMainCompletion()
    {
        FoundationSession session = MainSession(tier: 1, target: 2, done: 89.5m, workers: 1);
        Phase07RecruitTests.Grow(session: session, count: 1, role: session.Definitions.InitialRole);
        _ = Phase07RecruitTests.Fund(session: session, amount: 12);
        (Limit(session: session), Counts(session: session).Fireside).ShouldBe(expected: (8, 8));
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        Task<(RunCamp.Status, bool)> recruit = Task.Run(function: () => Phase07RecruitTests.Recruit(
                session: session, sequence: 1), cancellationToken: TestContext.Current.CancellationToken);
        var step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                cancellationToken: TestContext.Current.CancellationToken);
        await Task.WhenAll(step, recruit);
        (RunCamp.Status status, bool replayed) = await recruit;
        FoundationSession.RunPublication after = Phase07OrderTests.Root(session: session);
        (RunCamp.EventKind kind, string subject)[] events = Phase07RecruitTests.NewEvents(before: before,
                after: after);
        int completed = Array.IndexOf(array: events, value: (RunCamp.EventKind.OrderCompleted,
                RunCampSites.MainId));
        completed.ShouldBeGreaterThanOrEqualTo(expected: 0);
        int paid = Array.FindIndex(array: events, match: item => item.kind == RunCamp.EventKind.Payment);
        if (status == RunCamp.Status.Accepted)
        {
            paid.ShouldBeGreaterThan(expected: completed);
            Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
            Counts(session: session).Fireside.ShouldBe(expected: 9);
        }
        else
        {
            (status, replayed).ShouldBe(expected: (RunCamp.Status.FiresideFull, false));
            paid.ShouldBe(expected: -1);
            Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 12);
            Counts(session: session).Fireside.ShouldBe(expected: 8);
        }

        Limit(session: session).ShouldBe(expected: 12);
        Phase07OrderTests.Row(session: session, id: RunCampSites.MainId).GetProperty(propertyName: "Tier").GetInt32()
                .ShouldBe(expected: 2);
    }

    /// <summary>Arms a hostile stand-in with the IT-07 bow and IT-02 arrows at the relative position.</summary>
    internal static void Archer(FoundationSession session, decimal position, int arrows, string id = "archer")
    {
        Phase06MeleeTests.Enemy(session: session, id: id, x: position);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
        _ = Phase06MeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id, quantity: arrows);
    }

    private const RunCampSites.SiteKind Main = RunCampSites.SiteKind.Main;

    private const RunCampSites.SiteKind Wall = RunCampSites.SiteKind.Wall;

    private const RunCampSites.SiteKind Tower = RunCampSites.SiteKind.Tower;

    private const RunCamp.Status Accepted = RunCamp.Status.Accepted;

    private const RunCamp.Status Required = RunCamp.Status.TierRequired;

    private static (string target, decimal at, decimal damage, decimal position) FaceShot(bool held)
    {
        FoundationSession session = Phase07OrderTests.Authored(contactX: 99_000);
        if (held)
        {
            session.TryAcceptMotion(controller: Phase06MeleeTests.Control(), sequence: 1,
                    input: new RunLocomotion.Input(right: true)).accepted.ShouldBeTrue();
        }

        Phase07OrderTests.Shoot(session: session, from: 110_000, at: 99_000);
        session.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Phase07OrderTests.Root(session: session);
        RunProjectiles.Impact impact = root.Combat.Impacts.Single(predicate: item =>
                item.Kind == RunProjectiles.Kind.Survivor);
        decimal position = root.World.Origin.X + Phase06MeleeTests.Survivor(session: session).PositionSubunitsExact;
        return (impact.TargetId, impact.At, impact.Damage, position);
    }

    /// <summary>
    /// Seeds one order 0.002 worker-seconds short of its captured total with one worker, proves that 0.001 short
    /// completes nothing and that the exact total completes the target tier at its configured maximum health.
    /// </summary>
    private static void Completes(RunCampSites.SiteKind kind, int target, decimal health, decimal expected,
            bool rebuild = false)
    {
        (string id, long x) = kind switch
        {
            Main => (RunCampSites.MainId, 0L),
            Wall => (Phase07OrderTests.Wall, -25_000L),
            _ => ("left.tower.1", -21_000L),
        };
        RunDefinitions definitions = RunDefinitions.Default;
        RunCampDefinitions.StructureTier tier = RunCampSites.TierOf(definitions: definitions, kind: kind, tier: target);
        decimal total = (rebuild ? tier.RebuildWorkerMilliseconds.ShouldNotBeNull() : tier.WorkerMilliseconds) / 1000;
        RunCampSites.OrderKind order = rebuild ? RunCampSites.OrderKind.Rebuild
                : target == 1 ? RunCampSites.OrderKind.Construction : RunCampSites.OrderKind.Upgrade;
        bool upgrade = order == RunCampSites.OrderKind.Upgrade;
        int completed = upgrade ? target - 1 : 0;
        decimal maximum = upgrade ? RunCampSites.TierOf(definitions: definitions, kind: kind, tier: target - 1)
                .MaximumHealth : tier.MaximumHealth;
        FoundationSession session = Phase07OrderTests.Plain(contactX: x);
        Phase07OrderTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Place(root: root, id: id, kind: kind, x: x, tier: completed,
                    last: rebuild ? target : completed, order: Phase07OrderTests.OrderJson(kind: order, tier: target,
                            paid: 0, total: total, done: total - 0.002m));
            Phase07OrderTests.Body(root: root, id: id, x: x, completed: upgrade, wall: kind == Wall, health: health,
                    maximum: maximum);
            Phase07OrderTests.Work(root: root, survivor: "survivor-02",
                    position: Phase07OrderTests.Relative(session: session, x: x), target: id);
        });
        session.Step(elapsedMilliseconds: 1);
        Done(session: session, id: id).ShouldBe(expected: total - 0.001m, customMessage: id);
        Phase07OrderTests.Structure(session: session, id: id).CompletedTier.ShouldBe(expected: completed);
        session.Step(elapsedMilliseconds: 1);
        RunCampSites.Structure finished = Phase07OrderTests.Structure(session: session, id: id);
        (finished.CompletedTier, finished.LastCompletedTier).ShouldBe(expected: (target, target), customMessage: id);
        finished.Order.ShouldBeNull();
        RunWorld.Defense body = Phase07OrderTests.Defense(session: session, id: id).ShouldNotBeNull();
        (body.Completed, body.Living, body.Health, body.Maximum).ShouldBe(expected: (true, true, expected,
                (decimal?)expected), customMessage: id);
    }

    private static (RunCamp.Status wall, RunCamp.Status tower, RunCamp.Status main) Requirements(
            FoundationSession session, int tier)
    {
        return (Requirement(session: session, kind: Wall, tier: tier),
                Requirement(session: session, kind: Tower, tier: tier),
                Requirement(session: session, kind: Main, tier: tier));
    }

    private static RunCamp.Status Requirement(FoundationSession session, RunCampSites.SiteKind kind, int tier)
    {
        return RunCampSites.TierRequirement(root: Phase07OrderTests.Root(session: session), kind: kind, tier: tier);
    }

    private static RunCampPeople.Limits Counts(FoundationSession session)
    {
        return RunCampPeople.Counts(root: Phase07OrderTests.Root(session: session));
    }

    private static int Limit(FoundationSession session)
    {
        return Counts(session: session).FiresideLimit;
    }

    private static decimal Done(FoundationSession session, string id)
    {
        return Phase07OrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull().WorkDone;
    }

    private static decimal Accrued(int workers, int steps, long milliseconds)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07OrderTests.Seed(session: session, edit: root =>
        {
            Phase07OrderTests.Frame(root: root, id: Phase07OrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 0);
            foreach (string worker in Phase07OrderTests.Crew.Take(count: workers))
            {
                Phase07OrderTests.Work(root: root, survivor: worker,
                        position: Phase07OrderTests.Relative(session: session, x: -25_000),
                        target: Phase07OrderTests.Wall);
            }
        });
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: milliseconds);
        }

        return Done(session: session, id: Phase07OrderTests.Wall);
    }

    /// <summary>Starts a plain session at the main building with a seeded main upgrade and its workers.</summary>
    private static FoundationSession MainSession(int tier, int target, decimal done, int workers)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 0);
        decimal health = RunCampSites.TierOf(definitions: RunDefinitions.Default, kind: Main, tier: tier)
                .MaximumHealth;
        Phase07OrderTests.Seed(session: session, edit: root =>
        {
            SeedMain(root: root, tier: tier, target: target, done: done, health: health);
            foreach (string worker in Phase07OrderTests.Crew.Take(count: workers))
            {
                Phase07OrderTests.Work(root: root, survivor: worker,
                        position: Phase07OrderTests.Relative(session: session, x: 0), target: RunCampSites.MainId);
            }
        });
        return session;
    }

    private static void SeedMain(JsonObject root, int tier, int target, decimal done, decimal health)
    {
        RunDefinitions definitions = RunDefinitions.Default;
        decimal total = RunCampSites.TierOf(definitions: definitions, kind: Main, tier: target).WorkerMilliseconds
                / 1000;
        Phase07OrderTests.Place(root: root, id: RunCampSites.MainId, kind: Main, x: 0, tier: tier, last: tier,
                order: Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Upgrade, tier: target, paid: 0,
                        total: total, done: done));
        Phase07OrderTests.Body(root: root, id: RunCampSites.MainId, x: 0, completed: true, wall: false,
                health: health, maximum: RunCampSites.TierOf(definitions: definitions, kind: Main, tier: tier)
                        .MaximumHealth);
    }

    private static JsonObject MainRow(JsonObject root)
    {
        return Phase07CampSeamTests.Rows(root: root, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Phase07OrderTests.Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(),
                        right: RunCampSites.MainId));
    }

    private static void Work(FoundationSession session, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }
    }

    private static FoundationSession TowerFrame()
    {
        FoundationSession session = Phase07OrderTests.Authored(contactX: -21_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 40);
        Phase07OrderTests.Build(session: session, sequence: 1, site: "left.tower.1", price: 40)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        return session;
    }

    private static JsonObject Parse(byte[] data)
    {
        return JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject();
    }

    private static JsonArray Defenses(JsonObject root)
    {
        return root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray();
    }

    private static JsonNode Find(JsonArray defenses, string id)
    {
        return defenses.Single(predicate: row => Phase07OrderTests.Same(
                left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: id)).ShouldNotBeNull();
    }

    private static void RejectEdit(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject root = Parse(data: baseline);
        edit(obj: root);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeFalse();
        error.ShouldNotBeNullOrEmpty();
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }
}

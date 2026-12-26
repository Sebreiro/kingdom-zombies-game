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

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves structure health and tiers: the Defense row as the single health authority with its maximum, the main
/// building as a real structure, the levels of every kind behind the completed main level, and the places it gives.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampStructureTests
{
    /// <summary>New frames carry the destination tier maximum beside a quarter of it as health.</summary>
    [Fact]
    public void DefenseMaximum_NewFrames_CarryTierMaximum()
    {
        foreach ((long contact, string site, int price, decimal health, decimal maximum) in new[]
        {
            (-21_000L, "left.tower.1", 40, 75m, 300m), (-25_000L, CampOrderTests.Wall, 20, 62.5m, 250m),
        })
        {
            FoundationSession session = CampOrderTests.Authored(contactX: contact);
            _ = CampRecruitTests.Fund(session: session, amount: price);
            CampOrderTests.Build(session: session, sequence: 1, site: site, price: price)
                    .ShouldBe(expected: (CampActionStatus.Accepted, false));
            WorldDefense frame = CampOrderTests.Defense(session: session, id: site).ShouldNotBeNull();
            (frame.Health, frame.Maximum).ShouldBe(expected: (health, (decimal?)maximum));
            JsonElement row = CampOrderTests.Row(session: session, id: site);
            (CampOrderTests.Text(row: row, name: "State"), row.GetProperty(propertyName: "Health").GetDecimal(),
                    row.GetProperty(propertyName: "Maximum").GetDecimal()).ShouldBe(expected: ("Frame", health,
                            maximum));
        }
    }

    /// <summary>Snapshots keep a frame's health and maximum, and a non-camp defense keeps a null maximum.</summary>
    [Fact]
    public void DefenseMaximum_SnapshotRoundTrip_KeepsHealthAndMaximum()
    {
        FoundationSession session = TowerFrame();
        CampOrderTests.AddDefense(session: session, defense: new WorldDefense(id: "test.barricade",
                contact: new WorldPoint(x: 40_000, y: 0), completed: true, living: true, isWall: false));
        CampOrderTests.RoundTrip(session: session);
        JsonArray defenses = Defenses(root: Parse(data: session.CaptureRunSnapshot()));
        JsonNode frame = Find(defenses: defenses, id: "left.tower.1");
        (frame["Health"].ShouldNotBeNull().GetValue<decimal>(), frame["Maximum"].ShouldNotBeNull()
                .GetValue<decimal>()).ShouldBe(expected: (75m, 300m));
        JsonObject barricade = Find(defenses: defenses, id: "test.barricade").AsObject();
        barricade.ContainsKey(propertyName: "Maximum").ShouldBeTrue();
        barricade["Maximum"].ShouldBeNull();
        CampOrderTests.Defense(session: session, id: "test.barricade").ShouldNotBeNull().Maximum.ShouldBeNull();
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
        RunPublication before = CampOrderTests.Root(session: session);
        RunWorld world = before.World;
        var over = new WorldDefense(id: "test.over", contact: new WorldPoint(x: 40_000, y: 0),
                completed: true, living: true, isWall: false, health: 301, maximum: 300);
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Add(item: over)))
                .ShouldBeFalse();
        CampOrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }

    /// <summary>Six-argument defenses keep a null maximum, take hostile arrows as before and round-trip.</summary>
    [Fact]
    public void DefenseMaximum_DeliveredDefenses_KeepNullMaximum()
    {
        FoundationSession field = RunCombatFixture.Create(mode: "field", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        CampOrderTests.Root(session: field).World.Defenses.ShouldNotBeEmpty();
        CampOrderTests.Root(session: field).World.Defenses.ShouldAllBe(elementPredicate: defense =>
                defense.Maximum == null);
        CampOrderTests.RoundTrip(session: field);
        var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [new WorldDefense(id: "wall",
                        contact: new WorldPoint(x: -5600, y: 0), completed: true, living: true, isWall: true,
                        health: 30)], blockers: [], hostiles: [], anchors: []);
        FoundationSession session = SurvivorsMeleeTests.Start(world: world);
        Archer(session: session, position: -2000, arrows: 1);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new CombatAim(x: -10000,
                y: SurvivorsMeleeTests.LevelAim)).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 1200);
        ProjectileImpact impact = CampOrderTests.Root(session: session).Combat.Impacts.Single();
        (impact.Kind, impact.TargetId, impact.Damage, impact.At).ShouldBe(expected: (ProjectileKind.Defense,
                "wall", 22m, 134.347381m));
        WorldDefense wall = CampOrderTests.Defense(session: session, id: "wall").ShouldNotBeNull();
        (wall.Health, wall.Living, wall.Maximum).ShouldBe(expected: (8m, true, (decimal?)null));
        CampOrderTests.RoundTrip(session: session);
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
        (held.target, held.damage, held.position).ShouldBe(expected: (SurvivorsMeleeTests.Owner, 22m, 99_000m));
    }

    /// <summary>A production start holds the main building with real health; plain and Phase 6 starts do not.</summary>
    [Fact]
    public void MainBuilding_ProductionStart_SeedsStructureAndHealth()
    {
        var session = FoundationSession.CreateFromResources(sessionId: "combat", playerId: "host", actorId: "actor",
                secret: "combat", read: SurvivorsLoadTests.Resource);
        RunPublication root = CampOrderTests.Root(session: session);
        CampStructure main = CampOrderTests.Structure(session: session, id: RunCampSites.MainId);
        (main.Kind, main.Side, main.X, main.CompletedTier, main.LastCompletedTier).ShouldBe(expected:
                (SiteKind.Main, SiteSide.Center, 0L, 1, 1));
        main.Order.ShouldBeNull();
        WorldDefense body = CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull();
        (body.Contact, body.Completed, body.Living, body.IsWall, body.Health, body.Maximum).ShouldBe(expected:
                (root.World.MainBuilding, true, true, false, 600m, (decimal?)600m));
        JsonElement row = CampOrderTests.Row(session: session, id: RunCampSites.MainId);
        (CampOrderTests.Text(row: row, name: "Kind"), CampOrderTests.Text(row: row, name: "State"),
                row.GetProperty(propertyName: "Tier").GetInt32(), row.GetProperty(propertyName: "Health").GetDecimal(),
                row.GetProperty(propertyName: "Maximum").GetDecimal()).ShouldBe(expected: ("Main", "Completed", 1,
                        600m, 600m));
        CampOrderTests.Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
        CampOrderTests.RoundTrip(session: session);
        FoundationSession plain = CampOrderTests.Plain();
        FoundationSession field = RunCombatFixture.Create(mode: "field", sessionId: "combat", playerId: "host",
                actorId: "actor", definitions: RunDefinitions.Default);
        foreach (FoundationSession other in new[] { plain, field })
        {
            RunCampSites.Find(state: CampOrderTests.Root(session: other).Camp.Sites, id: RunCampSites.MainId)
                    .ShouldBeNull();
            CampOrderTests.Defense(session: other, id: RunCampSites.MainId).ShouldBeNull();
        }
    }

    /// <summary>The camp-breach ranged stand-in damages the main building through fixture-structure-attack.</summary>
    [Fact]
    public void MainBuilding_CampBreach_TakesStructureAttack()
    {
        FoundationSession session = RunCombatFixture.Create(mode: "camp-breach", sessionId: "combat",
                playerId: "host", actorId: "actor", definitions: RunDefinitions.Default);
        (long left, long right) borders = CampOrderTests.Borders(session: session);
        session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (RunCombatFixture.Owner, 1, 1), kind: "fixture-structure-attack",
                request: JsonSerializer.SerializeToElement(value: new
                {
                    Attacker = "fixture.camp.ranged",
                    Target = RunCampSites.MainId,
                })).status.ShouldBe(expected: "Accepted");
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health
                .ShouldBe(expected: 578);
        CampOrderTests.Root(session: session).Combat.Impacts.Where(predicate: impact =>
                impact.Kind == ProjectileKind.Defense).ShouldHaveSingleItem().TargetId
                .ShouldBe(expected: RunCampSites.MainId);
        CampOrderTests.Borders(session: session).ShouldBe(expected: borders);
    }

    /// <summary>
    /// Main levels 2 and 3 completed by workers raise the places to 8 and 10 (specification 17.9), and a full camp
    /// refuses the next recruit.
    /// </summary>
    [Fact]
    public void MainCompletion_RealUpgrade_RaisesPlaces()
    {
        FoundationSession session = MainSession(tier: 1, target: 2, done: 0, workers: 3);
        Work(session: session, steps: 29);
        Limit(session: session).ShouldBe(expected: 6);
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 1000);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        Limit(session: session).ShouldBe(expected: 8);
        CampOrderTests.Structure(session: session, id: RunCampSites.MainId).CompletedTier.ShouldBe(expected: 2);
        CampRecruitTests.Grow(session: session, count: 1, role: session.Definitions.InitialRole);
        Counts(session: session).Population.ShouldBe(expected: 7);
        _ = CampRecruitTests.Fund(session: session, amount: 24);
        CampRecruitTests.Recruit(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        CampRecruitTests.Recruit(session: session, sequence: 2).ShouldBe(
                expected: (CampActionStatus.PopulationLimit, false));
        CampOrderTests.Seed(session: session, edit: root => MainRow(root: root)["Order"] = JsonNode.Parse(
                json: CampOrderTests.OrderJson(kind: SiteOrderKind.Upgrade, tier: 3, paid: 500,
                        total: 150, done: 0)));
        Work(session: session, steps: 49);
        Limit(session: session).ShouldBe(expected: 8);
        session.Step(elapsedMilliseconds: 1000);
        Limit(session: session).ShouldBe(expected: 10);
        CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health
                .ShouldBe(expected: 3200);
    }

    /// <summary>
    /// E110: completions follow the configured level values of all six kinds and levels follow the completed main
    /// level; the workshop has one level, every other kind has three.
    /// </summary>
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
        Completes(kind: Barracks, target: 1, health: 75, expected: 300);
        Completes(kind: Barracks, target: 2, health: 300, expected: 450);
        Completes(kind: Barracks, target: 3, health: 450, expected: 600);
        Completes(kind: Sawmill, target: 1, health: 62.5m, expected: 250);
        Completes(kind: Sawmill, target: 2, health: 250, expected: 375);
        Completes(kind: Sawmill, target: 3, health: 375, expected: 500);
        Completes(kind: Workshop, target: 1, health: 75, expected: 300);
        Completes(kind: Barracks, target: 2, health: 112.5m, expected: 450, rebuild: true);
        foreach (int tier in new[] { 1, 2, 3 })
        {
            FoundationSession session = CampOrderTests.Plain();
            CampRecruitTests.MainTier(session: session, tier: tier);
            Requirements(session: session, tier: tier).ShouldBe(expected: (Accepted, Accepted, Accepted));
            Requirement(session: session, kind: Barracks, tier: tier).ShouldBe(expected: Accepted);
            Requirement(session: session, kind: Sawmill, tier: tier).ShouldBe(expected: Accepted);
            Requirement(session: session, kind: Workshop, tier: tier).ShouldBe(expected: tier == 1 ? Accepted
                    : CampActionStatus.HighestTier);
            CampRecruitTests.MainTier(session: session, tier: tier - 1);
            Requirements(session: session, tier: tier).ShouldBe(expected: (Required, Required, Accepted));
            Requirement(session: session, kind: Barracks, tier: tier).ShouldBe(expected: Required);
            Requirement(session: session, kind: Sawmill, tier: tier).ShouldBe(expected: Required);
            if (tier >= 2)
            {
                CampRecruitTests.MainTier(session: session, tier: tier - 2);
                Requirement(session: session, kind: Main, tier: tier).ShouldBe(expected: Required);
            }

            foreach (SiteKind kind in new[] { Main, Wall, Tower, Barracks, Sawmill, Workshop })
            {
                Requirement(session: session, kind: kind, tier: 4).ShouldBe(expected: CampActionStatus.HighestTier);
                Requirement(session: session, kind: kind, tier: 0).ShouldBe(expected: CampActionStatus.NotEligible);
            }
        }
    }

    /// <summary>E111: only the completed main unlocks tiers; one completion changes no other structure.</summary>
    [Fact]
    public void Phase07_E111_OnlyCompletedMainUnlocksTiers()
    {
        FoundationSession pending = CampOrderTests.Plain();
        CampRecruitTests.MainTier(session: pending, tier: 1, upgradeTo: 2);
        Requirements(session: pending, tier: 2).ShouldBe(expected: (Required, Required, Accepted));
        Limit(session: pending).ShouldBe(expected: 6);
        FoundationSession high = CampOrderTests.Plain();
        CampOrderTests.Seed(session: high, edit: root =>
        {
            CampOrderTests.Place(root: root, id: CampOrderTests.Wall, kind: Wall, x: -25_000, tier: 3, last: 3);
            CampOrderTests.Body(root: root, id: CampOrderTests.Wall, x: -25_000, completed: true, wall: true,
                    health: 2200, maximum: 2200);
            CampOrderTests.Place(root: root, id: "left.tower.1", kind: Tower, x: -21_000, tier: 3, last: 3);
            CampOrderTests.Body(root: root, id: "left.tower.1", x: -21_000, completed: true, wall: false,
                    health: 1600, maximum: 1600);
        });
        Limit(session: high).ShouldBe(expected: 6);
        Requirements(session: high, tier: 2).ShouldBe(expected: (Required, Required, Accepted));
        FoundationSession mixed = CampOrderTests.Plain(contactX: -25_000);
        CampOrderTests.Seed(session: mixed, edit: root =>
        {
            CampOrderTests.Frame(root: root, id: CampOrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 19.5m);
            CampOrderTests.Frame(root: root, id: "left.tower.1", x: -21_000, health: 75, maximum: 300, done: 3,
                    total: 30, kind: Tower);
            CampOrderTests.Place(root: root, id: CampOrderTests.RightWall, kind: Wall, x: 25_000, tier: 1,
                    last: 1);
            CampOrderTests.Body(root: root, id: CampOrderTests.RightWall, x: 25_000, completed: true,
                    wall: true, health: 120, maximum: 250);
            CampOrderTests.Work(root: root, survivor: "survivor-02",
                    position: CampOrderTests.Relative(session: mixed, x: -25_000), target: CampOrderTests.Wall);
        });
        string others = CampOrderTests.Others(session: mixed, except: CampOrderTests.Wall);
        mixed.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Structure(session: mixed, id: CampOrderTests.Wall).CompletedTier.ShouldBe(expected: 1);
        CampOrderTests.Others(session: mixed, except: CampOrderTests.Wall).ShouldBe(expected: others);
        foreach (int tier in new[] { 1, 2, 3 })
        {
            FoundationSession stash = CampOrderTests.Plain();
            CampRecruitTests.MainTier(session: stash, tier: tier);
            RunInventory inventory = stash.Inventory;
            GridSize grid = inventory.StashGrid;
            RunStash.DepositNew(inventory: inventory, definitions: stash.Definitions, definitionId: "IT-01",
                    quantity: ((grid.Width * grid.Height) + 1) * 500).ShouldNotBeNull().StashPageCount
                    .ShouldBeGreaterThan(expected: inventory.StashPageCount);
        }
    }

    /// <summary>E112: an empty camp uses the initial main tier and unbuilt sites grant nothing.</summary>
    [Fact]
    public void Phase07_E112_EmptyCampUsesInitialMainTier()
    {
        FoundationSession plain = CampOrderTests.Plain();
        CampOrderTests.Root(session: plain).Camp.Sites.Structures.ShouldBeEmpty();
        Requirement(session: plain, kind: Wall, tier: 1).ShouldBe(expected: Accepted);
        Requirement(session: plain, kind: Wall, tier: 2).ShouldBe(expected: Required);
        RunCampActions.Eligibilities(root: CampOrderTests.Root(session: plain),
                actor: SurvivorsMeleeTests.Survivor(session: plain)).ShouldNotContain(elementPredicate: row =>
                        CampOrderTests.Same(left: row.Kind, right: "camp-build"));
        FoundationSession authored = CampOrderTests.Authored(contactX: 0);
        JsonElement row = CampOrderTests.Row(session: authored, id: CampOrderTests.Wall);
        (row.GetProperty(propertyName: "Tier").GetInt32(), CampOrderTests.Text(row: row, name: "State"))
                .ShouldBe(expected: (0, "Unbuilt"));
        CampOrderTests.Defense(session: authored, id: CampOrderTests.Wall).ShouldBeNull();
        CampOrderTests.Borders(session: authored).ShouldBe(expected: (-12_000L, 12_000L));
        Limit(session: authored).ShouldBe(expected: 6);
        _ = CampRecruitTests.Fund(session: authored, amount: 20);
        RunPublication before = CampOrderTests.Root(session: authored);
        CampOrderTests.Build(session: authored, sequence: 1, site: RunCampSites.MainId, price: 20)
                .ShouldBe(expected: (CampActionStatus.NotEligible, false));
        CampOrderTests.Root(session: authored).ShouldBeSameAs(expected: before);
    }

    /// <summary>E113: a pending upgrade keeps the old tier; same-step completions follow ordinal ID order.</summary>
    [Fact]
    public void Phase07_E113_UpgradesKeepTheOldTierUntilComplete()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: -25_000);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampOrderTests.Place(root: root, id: CampOrderTests.Wall, kind: Wall, x: -25_000, tier: 1, last: 1,
                    order: CampOrderTests.OrderJson(kind: SiteOrderKind.Upgrade, tier: 2, paid: 60,
                            total: 35, done: 0));
            CampOrderTests.Body(root: root, id: CampOrderTests.Wall, x: -25_000, completed: true, wall: true,
                    health: 100, maximum: 250);
            CampOrderTests.Work(root: root, survivor: "survivor-02",
                    position: CampOrderTests.Relative(session: session, x: -25_000), target: CampOrderTests.Wall);
        });
        for (int step = 1; step < 35; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            WorldDefense pending = CampOrderTests.Defense(session: session, id: CampOrderTests.Wall)
                    .ShouldNotBeNull();
            (pending.Completed, pending.Health, pending.Maximum).ShouldBe(expected: (true, 100m, (decimal?)250m));
            CampOrderTests.Structure(session: session, id: CampOrderTests.Wall).CompletedTier
                    .ShouldBe(expected: 1);
            CampOrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        }

        session.Step(elapsedMilliseconds: 1000);
        WorldDefense upgraded = CampOrderTests.Defense(session: session, id: CampOrderTests.Wall)
                .ShouldNotBeNull();
        (upgraded.Completed, upgraded.Health, upgraded.Maximum).ShouldBe(expected: (true, 900m, (decimal?)900m));
        CampOrderTests.Structure(session: session, id: CampOrderTests.Wall).CompletedTier.ShouldBe(expected: 2);
        FoundationSession pair = CampOrderTests.Plain(contactX: -25_000);
        CampOrderTests.Seed(session: pair, edit: root =>
        {
            CampOrderTests.Frame(root: root, id: "left.tower.1", x: -21_000, health: 75, maximum: 300,
                    done: 29.5m, total: 30, kind: Tower);
            CampOrderTests.Frame(root: root, id: CampOrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 19.5m);
            CampOrderTests.Work(root: root, survivor: "survivor-02",
                    position: CampOrderTests.Relative(session: pair, x: -21_000), target: "left.tower.1");
            CampOrderTests.Work(root: root, survivor: "survivor-03",
                    position: CampOrderTests.Relative(session: pair, x: -25_000), target: CampOrderTests.Wall);
        });
        pair.Step(elapsedMilliseconds: 1000);
        CampOrderTests.OrderEvents(session: pair).ShouldBe(expected:
                [(CampEventKind.OrderCompleted, "left.tower.1"),
                    (CampEventKind.OrderCompleted, CampOrderTests.Wall)]);
        RunPublication before = CampOrderTests.Root(session: pair);
        JsonObject skipped = Parse(data: pair.CaptureRunSnapshot());
        CampSeamTests.Rows(root: skipped, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => CampOrderTests.Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(),
                        right: CampOrderTests.Wall))
                ["Order"] = JsonNode.Parse(json: CampOrderTests.OrderJson(kind: SiteOrderKind.Upgrade,
                        tier: 3, paid: 140, total: 50, done: 0));
        pair.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: skipped.ToJsonString()), error: out string? error)
                .ShouldBeFalse();
        error.ShouldNotBeNullOrEmpty();
        CampOrderTests.Root(session: pair).ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// E114: worker-seconds accrue exactly, all paid work stops at nightfall, inside the borders too (specification
    /// 17.9), and work never overshoots.
    /// </summary>
    [Fact]
    public void Phase07_E114_WorkerSecondsAccrueExactly()
    {
        Accrued(workers: 1, steps: 7, milliseconds: 333).ShouldBe(expected: 2.331m);
        Accrued(workers: 3, steps: 1, milliseconds: 250).ShouldBe(expected: 0.75m);
        FoundationSession night = CampOrderTests.Plain(contactX: -25_000);
        night.Step(elapsedMilliseconds: 599_500);
        CampOrderTests.Seed(session: night, edit: root =>
        {
            CampOrderTests.Frame(root: root, id: CampOrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 0);
            CampOrderTests.Work(root: root, survivor: "survivor-02",
                    position: CampOrderTests.Relative(session: night, x: -25_000), target: CampOrderTests.Wall);
            SeedMain(root: root, tier: 1, target: 2, done: 0, health: 600);
            CampOrderTests.Work(root: root, survivor: "survivor-03",
                    position: CampOrderTests.Relative(session: night, x: 0), target: RunCampSites.MainId);
        });
        night.Step(elapsedMilliseconds: 1000);
        Done(session: night, id: CampOrderTests.Wall).ShouldBe(expected: 0.5m);
        Done(session: night, id: RunCampSites.MainId).ShouldBe(expected: 0.5m);
        FoundationSession cap = CampOrderTests.Plain(contactX: -25_000);
        CampOrderTests.Seed(session: cap, edit: root =>
        {
            CampOrderTests.Frame(root: root, id: CampOrderTests.Wall, x: -25_000, health: 40.5m, maximum: 250,
                    done: 19.5m);
            foreach (string worker in CampOrderTests.Crew)
            {
                CampOrderTests.Work(root: root, survivor: worker,
                        position: CampOrderTests.Relative(session: cap, x: -25_000), target: CampOrderTests.Wall);
            }
        });
        cap.Step(elapsedMilliseconds: 100);
        JsonElement row = CampOrderTests.Row(session: cap, id: CampOrderTests.Wall);
        row.GetProperty(propertyName: "WorkDone").GetDecimal().ShouldBe(expected: 19.8m);
        cap.Step(elapsedMilliseconds: 1000);
        WorldDefense done = CampOrderTests.Defense(session: cap, id: CampOrderTests.Wall).ShouldNotBeNull();
        done.Health.ToString(provider: CultureInfo.InvariantCulture).ShouldBe(expected: "250");
        done.Maximum.ShouldBe(expected: 250);
        CampOrderTests.OrderEvents(session: cap).ShouldBe(expected:
                [(CampEventKind.OrderCompleted, CampOrderTests.Wall)]);
    }

    /// <summary>E115: a completed order commits once, round-trips unchanged and a restore never completes it.</summary>
    [Fact]
    public void Phase07_E115_CompletionCommitsOnce()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: -25_000);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampOrderTests.Frame(root: root, id: CampOrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 19);
            CampOrderTests.Work(root: root, survivor: "survivor-02",
                    position: CampOrderTests.Relative(session: session, x: -25_000), target: CampOrderTests.Wall);
        });
        session.Step(elapsedMilliseconds: 500);
        byte[] early = session.CaptureRunSnapshot();
        session.Step(elapsedMilliseconds: 500);
        string completed = CampOrderTests.Others(session: session, except: string.Empty);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        CampOrderTests.OrderEvents(session: session).ShouldBe(expected:
                [(CampEventKind.OrderCompleted, CampOrderTests.Wall)]);
        CampOrderTests.Others(session: session, except: string.Empty).ShouldBe(expected: completed);
        CampOrderTests.RoundTrip(session: session);
        CampOrderTests.Others(session: session, except: string.Empty).ShouldBe(expected: completed);
        FoundationSession restored = CampSeamTests.Load(data: early);
        Done(session: restored, id: CampOrderTests.Wall).ShouldBe(expected: 19.5m);
        CampOrderTests.Defense(session: restored, id: CampOrderTests.Wall).ShouldNotBeNull().Completed
                .ShouldBeFalse();
        CampOrderTests.OrderEvents(session: restored).ShouldBeEmpty();
        restored.Step(elapsedMilliseconds: 500);
        CampOrderTests.OrderEvents(session: restored).ShouldBe(expected:
                [(CampEventKind.OrderCompleted, CampOrderTests.Wall)]);
        restored.Step(elapsedMilliseconds: 1000);
        CampOrderTests.OrderEvents(session: restored).Length.ShouldBe(expected: 1);
        CampOrderTests.Structure(session: restored, id: CampOrderTests.Wall).CompletedTier.ShouldBe(expected: 1);
    }

    /// <summary>
    /// E116: a recruit for a full camp that races the completing Step of the main upgrade commits in one host order:
    /// it is hired when the new places came first, and refused without a charge otherwise.
    /// </summary>
    [Fact]
    public async Task Phase07_E116_RecruitRaceFollowsMainCompletion()
    {
        FoundationSession session = MainSession(tier: 1, target: 2, done: 89.5m, workers: 1);
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        (Counts(session: session).Population, Limit(session: session)).ShouldBe(expected: (6, 6));
        RunPublication before = CampOrderTests.Root(session: session);
        Task<(CampActionStatus, bool)> recruit = Task.Run(function: () => CampRecruitTests.Recruit(
                session: session, sequence: 1), cancellationToken: TestContext.Current.CancellationToken);
        var step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                cancellationToken: TestContext.Current.CancellationToken);
        await Task.WhenAll(step, recruit);
        (CampActionStatus status, bool replayed) = await recruit;
        RunPublication after = CampOrderTests.Root(session: session);
        (CampEventKind kind, string subject)[] events = CampRecruitTests.NewEvents(before: before,
                after: after);
        int completed = Array.IndexOf(array: events, value: (CampEventKind.OrderCompleted,
                RunCampSites.MainId));
        completed.ShouldBeGreaterThanOrEqualTo(expected: 0);
        int paid = Array.FindIndex(array: events, match: item => item.kind == CampEventKind.Payment);
        if (status == CampActionStatus.Accepted)
        {
            paid.ShouldBeGreaterThan(expected: completed);
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
            Counts(session: session).Population.ShouldBe(expected: 7);
        }
        else
        {
            (status, replayed).ShouldBe(expected: (CampActionStatus.PopulationLimit, false));
            paid.ShouldBe(expected: -1);
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 12);
            Counts(session: session).Population.ShouldBe(expected: 6);
        }

        Limit(session: session).ShouldBe(expected: 8);
        CampOrderTests.Row(session: session, id: RunCampSites.MainId).GetProperty(propertyName: "Tier").GetInt32()
                .ShouldBe(expected: 2);
    }

    /// <summary>Arms a hostile stand-in with the IT-07 bow and IT-02 arrows at the relative position.</summary>
    internal static void Archer(FoundationSession session, decimal position, int arrows, string id = "archer")
    {
        SurvivorsMeleeTests.Enemy(session: session, id: id, x: position);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: id);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: id, quantity: arrows);
    }

    private const SiteKind Main = SiteKind.Main;

    private const SiteKind Wall = SiteKind.Wall;

    private const SiteKind Tower = SiteKind.Tower;

    private const SiteKind Barracks = SiteKind.Barracks;

    private const SiteKind Sawmill = SiteKind.Sawmill;

    private const SiteKind Workshop = SiteKind.Workshop;

    private const CampActionStatus Accepted = CampActionStatus.Accepted;

    private const CampActionStatus Required = CampActionStatus.TierRequired;

    private static (string target, decimal at, decimal damage, decimal position) FaceShot(bool held)
    {
        FoundationSession session = CampOrderTests.Authored(contactX: 99_000);
        if (held)
        {
            session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1,
                    input: new LocomotionInput(right: true)).accepted.ShouldBeTrue();
        }

        CampOrderTests.Shoot(session: session, from: 110_000, at: 99_000);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = CampOrderTests.Root(session: session);
        ProjectileImpact impact = root.Combat.Impacts.Single(predicate: item =>
                item.Kind == ProjectileKind.Survivor);
        decimal position = root.World.Origin.X + SurvivorsMeleeTests.Survivor(session: session).PositionSubunitsExact;
        return (impact.TargetId, impact.At, impact.Damage, position);
    }

    /// <summary>
    /// Seeds one order 0.002 worker-seconds short of its captured total with one worker, proves that 0.001 short
    /// completes nothing and that the exact total completes the target tier at its configured maximum health.
    /// </summary>
    private static void Completes(SiteKind kind, int target, decimal health, decimal expected,
            bool rebuild = false)
    {
        (string id, long x) = kind switch
        {
            Main => (RunCampSites.MainId, 0L),
            Wall => (CampOrderTests.Wall, -25_000L),
            Tower => ("left.tower.1", -21_000L),
            _ => Site(kind: kind),
        };
        RunDefinitions definitions = RunDefinitions.Default;
        StructureTier tier = RunCampSites.TierOf(definitions: definitions, kind: kind, tier: target);
        decimal total = (rebuild ? tier.RebuildWorkerMilliseconds.ShouldNotBeNull() : tier.WorkerMilliseconds) / 1000;
        SiteOrderKind order = rebuild ? SiteOrderKind.Rebuild
                : target == 1 ? SiteOrderKind.Construction : SiteOrderKind.Upgrade;
        bool upgrade = order == SiteOrderKind.Upgrade;
        int completed = upgrade ? target - 1 : 0;
        decimal maximum = upgrade ? RunCampSites.TierOf(definitions: definitions, kind: kind, tier: target - 1)
                .MaximumHealth : tier.MaximumHealth;
        FoundationSession session = CampOrderTests.Plain(contactX: x);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampOrderTests.Place(root: root, id: id, kind: kind, x: x, tier: completed,
                    last: rebuild ? target : completed, order: CampOrderTests.OrderJson(kind: order, tier: target,
                            paid: 0, total: total, done: total - 0.002m));
            CampOrderTests.Body(root: root, id: id, x: x, completed: upgrade, wall: kind == Wall, health: health,
                    maximum: maximum);
            CampOrderTests.Work(root: root, survivor: "survivor-02",
                    position: CampOrderTests.Relative(session: session, x: x), target: id);
        });
        session.Step(elapsedMilliseconds: 1);
        Done(session: session, id: id).ShouldBe(expected: total - 0.001m, customMessage: id);
        CampOrderTests.Structure(session: session, id: id).CompletedTier.ShouldBe(expected: completed);
        session.Step(elapsedMilliseconds: 1);
        CampStructure finished = CampOrderTests.Structure(session: session, id: id);
        (finished.CompletedTier, finished.LastCompletedTier).ShouldBe(expected: (target, target), customMessage: id);
        finished.Order.ShouldBeNull();
        WorldDefense body = CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull();
        (body.Completed, body.Living, body.Health, body.Maximum).ShouldBe(expected: (true, true, expected,
                (decimal?)expected), customMessage: id);
    }

    /// <summary>Gets the id and the place of the site of a building kind.</summary>
    private static (string id, long x) Site(SiteKind kind)
    {
        StructureSite site = CampBuildingSites.Seeds(buildings: RunDefinitions.Default.Camp.Buildings)
                .First(predicate: row => row.kind == kind).site;
        return (site.Id, site.XSubunits);
    }

    private static (CampActionStatus wall, CampActionStatus tower, CampActionStatus main) Requirements(
            FoundationSession session, int tier)
    {
        return (Requirement(session: session, kind: Wall, tier: tier),
                Requirement(session: session, kind: Tower, tier: tier),
                Requirement(session: session, kind: Main, tier: tier));
    }

    private static CampActionStatus Requirement(FoundationSession session, SiteKind kind, int tier)
    {
        return RunCampSites.TierRequirement(root: CampOrderTests.Root(session: session), kind: kind, tier: tier);
    }

    private static CampPeopleLimits Counts(FoundationSession session)
    {
        return RunCampPeople.Counts(root: CampOrderTests.Root(session: session));
    }

    private static int Limit(FoundationSession session)
    {
        return Counts(session: session).PopulationCap;
    }

    private static decimal Done(FoundationSession session, string id)
    {
        return CampOrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull().WorkDone;
    }

    private static decimal Accrued(int workers, int steps, long milliseconds)
    {
        FoundationSession session = CampOrderTests.Plain(contactX: -25_000);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampOrderTests.Frame(root: root, id: CampOrderTests.Wall, x: -25_000, health: 62.5m, maximum: 250,
                    done: 0);
            foreach (string worker in CampOrderTests.Crew.Take(count: workers))
            {
                CampOrderTests.Work(root: root, survivor: worker,
                        position: CampOrderTests.Relative(session: session, x: -25_000),
                        target: CampOrderTests.Wall);
            }
        });
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: milliseconds);
        }

        return Done(session: session, id: CampOrderTests.Wall);
    }

    /// <summary>Starts a plain session at the main building with a seeded main upgrade and its workers.</summary>
    private static FoundationSession MainSession(int tier, int target, decimal done, int workers)
    {
        FoundationSession session = CampOrderTests.Plain(contactX: 0);
        decimal health = RunCampSites.TierOf(definitions: RunDefinitions.Default, kind: Main, tier: tier)
                .MaximumHealth;
        CampOrderTests.Seed(session: session, edit: root =>
        {
            SeedMain(root: root, tier: tier, target: target, done: done, health: health);
            foreach (string worker in CampOrderTests.Crew.Take(count: workers))
            {
                CampOrderTests.Work(root: root, survivor: worker,
                        position: CampOrderTests.Relative(session: session, x: 0), target: RunCampSites.MainId);
            }
        });
        return session;
    }

    private static void SeedMain(JsonObject root, int tier, int target, decimal done, decimal health)
    {
        RunDefinitions definitions = RunDefinitions.Default;
        decimal total = RunCampSites.TierOf(definitions: definitions, kind: Main, tier: target).WorkerMilliseconds
                / 1000;
        CampOrderTests.Place(root: root, id: RunCampSites.MainId, kind: Main, x: 0, tier: tier, last: tier,
                order: CampOrderTests.OrderJson(kind: SiteOrderKind.Upgrade, tier: target, paid: 0,
                        total: total, done: done));
        CampOrderTests.Body(root: root, id: RunCampSites.MainId, x: 0, completed: true, wall: false,
                health: health, maximum: RunCampSites.TierOf(definitions: definitions, kind: Main, tier: tier)
                        .MaximumHealth);
    }

    private static JsonObject MainRow(JsonObject root)
    {
        return CampSeamTests.Rows(root: root, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => CampOrderTests.Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(),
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
        FoundationSession session = CampOrderTests.Authored(contactX: -21_000);
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        CampOrderTests.Build(session: session, sequence: 1, site: "left.tower.1", price: 40)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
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
        return defenses.Single(predicate: row => CampOrderTests.Same(
                left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: id)).ShouldNotBeNull();
    }

    private static void RejectEdit(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject root = Parse(data: baseline);
        edit(obj: root);
        RunPublication before = CampOrderTests.Root(session: session);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeFalse();
        error.ShouldNotBeNullOrEmpty();
        CampOrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the dispatch of the worker job for paid work (R14, NPC-07): DT-07 ranks, nearest then ordinal ID, at most
/// three claims per task, overrides first, replacement on the same order, the fireside return and the site waiting
/// reason. The hammer has its own tests in <see cref="CampHammerTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorkerTests
{
    /// <summary>A paid wall frame is staffed, built, completed and left by exactly three workers.</summary>
    [Fact]
    public void WorkerTracer_PaidFrame_IsBuiltByThreeWorkers()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session);
        CampSafetyTests.AtFire(session: session, keep: [.. Crew]);
        Buy(session: session, site: Wall, x: -25_000).ShouldBe(expected: CampActionStatus.Accepted);
        RunPublication bought = CampSafetyTests.Root(session: session);
        Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 0, "Worker"));
        Advance(session: session);
        foreach (string id in Crew)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Building", Wall, -1, -8_000m));
        }

        Untouched(session: session);
        Order(session: session).WorkDone.ShouldBe(expected: 0);
        int step = 1;
        decimal done = 0;
        while (CampOrderTests.Defense(session: session, id: Wall).ShouldNotBeNull() is { Completed: false })
        {
            decimal before = Position(session: session, id: Crew[0]);
            Advance(session: session);
            step++;
            bool arrived = Crew.All(predicate: id => Math.Abs(value: Position(session: session, id: id) + 25_000)
                    <= 3_000);
            Position(session: session, id: Crew[1]).ShouldBe(expected: Position(session: session, id: Crew[0]));
            (arrived ? before : Position(session: session, id: Crew[0])).ShouldBe(expected: arrived ? before
                    : before - 3_000);
            done = Math.Min(val1: 20, val2: done + (arrived ? 3 : 0));
            if (step < 12)
            {
                Order(session: session).WorkDone.ShouldBe(expected: done);
                Site(session: session, id: Wall).ShouldBe(expected: arrived ? ("Construction", 3, null)
                        : ("Construction", 0, "Worker"));
            }

            Untouched(session: session);
        }

        step.ShouldBe(expected: 12, customMessage: "six walking Steps, then 3 worker-seconds per Step to 20");
        Completed(session: session, bought: bought);
        foreach (string id in Crew)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Returning", null, 1, -23_000m));
        }

        WalkHome(session: session);
    }

    /// <summary>
    /// A gatherer, a warrior, an unemployed survivor and the leased player never take a claim; the two workers do.
    /// </summary>
    [Fact]
    public void WorkerTracer_OnlyWorkers_TakePaidWork()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Survivor(root: root, id: "survivor-02")["Role"] = "gatherer";
            CampSafetyTests.Survivor(root: root, id: "survivor-03")["Role"] = "melee-warrior";
        });
        string[] workers = ["survivor-05", "survivor-06"];
        CampCrew.Workers(session: session, ids: workers);
        Buy(session: session, site: Wall, x: -25_000).ShouldBe(expected: CampActionStatus.Accepted);
        for (int step = 0; step < 15; step++)
        {
            Advance(session: session);
            foreach (string id in (string[])[CampSafetyTests.Owner, .. Crew])
            {
                Same(left: Record(session: session, id: id).activity, right: "Building").ShouldBeFalse();
            }

            foreach (string id in workers)
            {
                Record(session: session, id: id).target.ShouldBe(expected: step < 14 ? Wall : null,
                        customMessage: "six walking Steps, then 2 worker-seconds per Step to 20");
            }
        }
    }

    /// <summary>A plain session runs no dispatch: a seeded frame order keeps everyone where they are.</summary>
    [Fact]
    public void WorkerTracer_PlainSession_DispatchesNothing()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: -25_000);
        CampCrew.Workers(session: session);
        CampSafetyTests.Seed(session: session, edit: root => CampOrderTests.Frame(root: root, id: Wall,
                x: -25_000, health: 62.5m, maximum: 250, done: 0));
        string before = People(session: session);
        for (int step = 0; step < 5; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            People(session: session).ShouldBe(expected: before);
        }

        Order(session: session).WorkDone.ShouldBe(expected: 0);
        Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 0, "Worker"));
    }

    /// <summary>Without a paid order nobody at the fire, worker or not, moves, works or shows a reason.</summary>
    [Fact]
    public void WorkerTracer_NoOrder_LeavesEveryoneAlone()
    {
        Quiet(steps: 10);
    }

    /// <summary>Seeded orders are taken in the configured DT-07 rank order, whatever their distance.</summary>
    [Fact]
    public void Priority_SeededOrders_FollowConfiguredRanks()
    {
        FoundationSession session = RankCamp();
        Next(session: session).ShouldBe(expected: (CampActivityKind.Repairing, RunCampSites.MainId));
        CampSafetyTests.Seed(session: session, edit: root => Structure(root: root, id: RunCampSites.MainId)
                ["Order"] = null);
        Next(session: session).ShouldBe(expected: (CampActivityKind.Repairing, OuterWall));
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonObject defense = Defense(root: root, id: OuterWall);
            defense["Living"] = false;
            defense["Health"] = 0;
        });
        Next(session: session).ShouldBe(expected: (CampActivityKind.Repairing, Wall));
        CampOrderTests.OrderEvents(session: session).ShouldContain(expected: (CampEventKind.OrderEnded,
                OuterWall));
        CampOrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        CampSafetyTests.Seed(session: session, edit: root => Structure(root: root, id: Wall)["Order"] = null);
        Next(session: session).ShouldBe(expected: (CampActivityKind.Repairing, Tower));
        CampSafetyTests.Seed(session: session, edit: root => Structure(root: root, id: Tower)["Order"] = null);
        Next(session: session).ShouldBe(expected: (CampActivityKind.Building, RightWall));
        CampSafetyTests.Seed(session: session, edit: root => Structure(root: root, id: RightWall)["Order"] = null);
        Next(session: session).ShouldBe(expected: (CampActivityKind.Clearing, RightClearing));
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Clearing(root: root,
                id: RightClearing)["Order"] = null);
        (CampActivityKind kind, string? target) home = Next(session: session);
        RunPublication current = CampSafetyTests.Root(session: session);
        home.ShouldBe(expected: (RunCampSupplies.AtStash(world: current.World,
                survivor: CampSafetyTests.Find(root: current, id: Worker)) ? CampActivityKind.Idle
                : CampActivityKind.Returning, null));
    }

    /// <summary>Within one rank the nearest task wins by exact subunits, then the ordinal target ID.</summary>
    [Fact]
    public void Priority_EqualRank_NearestThenTargetId()
    {
        Towers();
        Probes();
    }

    /// <summary>Paid work outranks corpse hauling: a hauling worker keeps its cargo when taking a paid task.</summary>
    [Fact]
    public void Priority_HaulingWorker_YieldsToPaidWork()
    {
        FoundationSession session = CampSafetyTests.Camp();
        (long cargo, _) = CampSafetyTests.SeedWorker(session: session, x: -8_000,
                kind: CampActivityKind.Hauling, role: "worker");
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampReservesTests.DropWalk(root: root, survivorId: "survivor-03");
            CampSafetyTests.SeedRole(root: root, id: "survivor-03", x: -8_000, role: "melee-warrior",
                    kind: CampActivityKind.Hauling);
        });
        DecideNow(session: session, id: Worker).ShouldBeNull();
        DecideNow(session: session, id: "survivor-03").ShouldBeNull();
        session.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Activity(session: session).Kind.ShouldNotBe(expected: CampActivityKind.Building);
        Carried(session: session, item: cargo).ShouldBeTrue();
        CampSafetyTests.Seed(session: session, edit: root => SeedFrame(root: root, id: RightWall));
        CampActivity before = CampSafetyTests.Activity(session: session);
        CampPolicyOutcome decided = DecideNow(session: session, id: Worker).ShouldNotBeNull();
        (decided.Activity.Kind, decided.Activity.TargetId,
                decided.Activity.Cargo.SequenceEqual<long>(second: before.Cargo))
                .ShouldBe(expected: (CampActivityKind.Building, RightWall, true));
        DecideNow(session: session, id: "survivor-03").ShouldBeNull();
        session.Step(elapsedMilliseconds: 1000);
        CampActivity after = CampSafetyTests.Activity(session: session);
        (after.Kind, after.TargetId, after.Cargo.Contains(item: cargo))
                .ShouldBe(expected: (CampActivityKind.Building, RightWall, true));
        Carried(session: session, item: cargo).ShouldBeTrue();
    }

    /// <summary>Incumbents keep claims against a lower newcomer; an over-subscribed seed keeps the lowest.</summary>
    [Fact]
    public void Claims_IncumbentsAndOverSubscribedSeed_KeepLowestThree()
    {
        Held();
        FoundationSession crowded = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: crowded, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            foreach (string id in (string[])["survivor-02", "survivor-03", "survivor-04", "survivor-05"])
            {
                CampOrderTests.Work(root: root, survivor: id, position: 25_000, target: RightWall);
            }
        });
        crowded.Step(elapsedMilliseconds: 1000);
        foreach (string id in Crew)
        {
            Decision(session: crowded, id: id).ShouldBe(expected: (CampActivityKind.Building, RightWall));
        }

        Decision(session: crowded, id: "survivor-05").ShouldBe(expected: (CampActivityKind.Returning,
                null));
        Site(session: crowded, id: RightWall).ShouldBe(expected: ("Construction", 3, null));
    }

    /// <summary>
    /// Structure rows explain why paid work waits; clearing rows keep 07-21's value. At night every order waits for the
    /// day, inside the camp too, because the workers sleep.
    /// </summary>
    [Fact]
    public void Waiting_BlockedOrders_ReportRouteNightDanger()
    {
        Danger(threat: 37_000).ShouldBe(expected: ("Danger", "Danger"));
        Danger(threat: 37_001).ShouldBe(expected: ("Worker", "Worker"));
        FoundationSession route = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: route, edit: root =>
        {
            SeedFrame(root: root, id: "left.wall.3");
            CampSafetyTests.Clearing(root: root, id: "left.clearing.1")["Order"] = ClearingOrder(ordinal: 1);
        });
        Site(session: route, id: "left.wall.3").waiting.ShouldBe(expected: "Route");
        Site(session: route, id: Wall).waiting.ShouldBeNull();
        Site(session: route, id: "left.clearing.1").waiting.ShouldBe(expected: CampTerritoryRecords.ClearingRows(
                root: CampSafetyTests.Root(session: route)).Single(predicate: row => Same(left: row.Id,
                        right: "left.clearing.1")).Waiting?.ToString());
        FoundationSession night = CampSafetyTests.Camp();
        night.Step(elapsedMilliseconds: 599_000);
        CampSafetyTests.Seed(session: night, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            SeedRepair(root: root, id: RunCampSites.MainId, health: 300);
        });
        CampCrew.Workers(session: night);
        Site(session: night, id: RightWall).waiting.ShouldBe(expected: "Worker");
        night.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Root(session: night).Camp.Clock.Night.ShouldBeTrue();
        Site(session: night, id: RightWall).ShouldBe(expected: ("Construction", 0, "Night"));
        for (int step = 0; step < 3; step++)
        {
            night.Step(elapsedMilliseconds: 1000);
        }

        Site(session: night, id: RunCampSites.MainId).ShouldBe(expected: ("Repair", 0, "Night"));
        Site(session: night, id: RightWall).ShouldBe(expected: ("Construction", 0, "Night"));
        foreach (string id in Crew)
        {
            Decision(session: night, id: id).ShouldBe(expected: (CampActivityKind.Sheltering, RunCampSites.MainId));
        }
    }

    /// <summary>A job change frees the worker's claim for the next idle worker on the same order.</summary>
    [Fact]
    public void Reassignment_JobChange_FreesTheSlot()
    {
        Reassign();
    }

    /// <summary>E089: zero to three claims, inclusive arrival reach, the 12 u danger split, no worker.</summary>
    [Fact]
    public void Phase07_E089_ZeroToThreeClaimsAndInclusiveReach()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.AtFire(session: session, keep: [.. Crew]);
        CampCrew.Workers(session: session, ids: [.. Crew, "survivor-05"]);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Assign(root: root, role: "gatherer", ids: ["survivor-06"]);
            SeedFrame(root: root, id: Wall);
        });
        session.Step(elapsedMilliseconds: 1000);
        foreach (string id in Crew)
        {
            Decision(session: session, id: id).ShouldBe(expected: (CampActivityKind.Building, Wall));
        }

        Record(session: session, id: "survivor-05").ShouldBe(expected: ("Idle", null, 0, CampSafetyTests.FireX));
        CampSafetyTests.Seed(session: session, edit: root => Move(root: root, ids: Crew, x: -25_000));
        decimal done = Order(session: session).WorkDone;
        for (int step = 0; step < 2; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            done += 3;
            Order(session: session).WorkDone.ShouldBe(expected: done);
            Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 3, null));
            Record(session: session, id: "survivor-05").ShouldBe(expected: ("Idle", null, 0,
                    CampSafetyTests.FireX));
        }

        Arrive(order: root => SeedFrame(root: root, id: Wall), x: -22_000).ShouldBe(expected: (1, 0));
        Arrive(order: root => SeedFrame(root: root, id: Wall), x: -21_999).ShouldBe(expected: (0, -1));
        Arrive(order: Upgrade, x: -4_000).ShouldBe(expected: (1, 0));
        Arrive(order: Upgrade, x: -4_001).ShouldBe(expected: (0, 1));
        Arrive(order: root => CampSafetyTests.Clearing(root: root, id: RightClearing)["Order"] =
                ClearingOrder(ordinal: 1), x: 44_000).ShouldBe(expected: (1, 0));
        Arrive(order: root => CampSafetyTests.Clearing(root: root, id: RightClearing)["Order"] =
                ClearingOrder(ordinal: 1), x: 43_999).ShouldBe(expected: (0, 1));
        Danger(threat: 37_000).ShouldBe(expected: ("Danger", "Danger"));
        Danger(threat: 37_001).ShouldBe(expected: ("Worker", "Worker"));
        FoundationSession none = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: none, edit: root =>
        {
            Assign(root: root, role: "gatherer", ids: [.. Crew, .. Idlers]);
            SeedFrame(root: root, id: Wall);
        });
        none.Step(elapsedMilliseconds: 1000);
        none.Step(elapsedMilliseconds: 1000);
        Order(session: none).WorkDone.ShouldBe(expected: 0);
        Site(session: none, id: Wall).ShouldBe(expected: ("Construction", 0, "Worker"));
    }

    /// <summary>E090: neighbouring ranks split regardless of distance and only workers work.</summary>
    [Fact]
    public void Phase07_E090_AdjacentRanksAndRolesSplit()
    {
        FoundationSession ranks = RankCamp();
        Next(session: ranks).ShouldBe(expected: (CampActivityKind.Repairing, RunCampSites.MainId));
        CampSafetyTests.Seed(session: ranks, edit: root => Structure(root: root, id: RunCampSites.MainId)
                ["Order"] = null);
        Next(session: ranks).ShouldBe(expected: (CampActivityKind.Repairing, OuterWall));
        CampSafetyTests.Seed(session: ranks, edit: root => Defense(root: root, id: OuterWall)["Living"] = false);
        Next(session: ranks).ShouldBe(expected: (CampActivityKind.Repairing, Wall));
        CampSafetyTests.Seed(session: ranks, edit: root =>
        {
            Structure(root: root, id: Wall)["Order"] = null;
            Structure(root: root, id: Tower)["Order"] = null;
        });
        Next(session: ranks).ShouldBe(expected: (CampActivityKind.Building, RightWall));
        CampSafetyTests.Seed(session: ranks, edit: root => Structure(root: root, id: RightWall)["Order"] = null);
        Next(session: ranks).ShouldBe(expected: (CampActivityKind.Clearing, RightClearing));
        FoundationSession roles = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: roles, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            CampCrew.Hire(root: root, ids: Worker);
            Assign(root: root, role: "gatherer", ids: ["survivor-03", "survivor-06"]);
            Assign(root: root, role: "melee-warrior", ids: ["survivor-04"]);
            Move(root: root, ids: [.. Crew, "survivor-05"], x: 25_000);
        });
        for (int step = 0; step < 3; step++)
        {
            roles.Step(elapsedMilliseconds: 1000);
            Decision(session: roles, id: Worker).ShouldBe(expected: (CampActivityKind.Building, RightWall));
            foreach (string other in (string[])["survivor-03", "survivor-04", .. Idlers])
            {
                Decision(session: roles, id: other).kind.ShouldNotBe(expected: CampActivityKind.Building,
                        customMessage: other);
            }

            Order(session: roles, id: RightWall).Contributors.ShouldBe(expected: step == 0 ? [] : [Worker]);
        }

        FoundationSession leased = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: leased, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            CampCrew.Hire(root: root, ids: [.. Crew]);
            CampOrderTests.Work(root: root, survivor: CampSafetyTests.Owner, position: 25_000,
                    target: RightWall);
        });
        leased.Step(elapsedMilliseconds: 1000);
        foreach (string id in (string[])[CampSafetyTests.Owner, .. Crew])
        {
            Decision(session: leased, id: id).ShouldBe(expected: (CampActivityKind.Building, RightWall));
        }

        Record(session: leased, id: "survivor-05").ShouldBe(expected: ("Returning", null, 1, -8_000m));
        Order(session: leased, id: RightWall).Contributors.ShouldBeEmpty();
    }

    /// <summary>E091: empty camps keep orders, finished workers go home, plain sessions never dispatch.</summary>
    [Fact]
    public void Phase07_E091_EmptyCampsKeepTheirOrders()
    {
        Quiet(steps: 3);
        Stalled(session: CampSafetyTests.Camp(), gatherers: [.. Crew, .. Idlers]);
        Stalled(session: CampSafetyTests.Small(count: 1), gatherers: []);
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            SeedFrame(root: root, id: Wall, done: 19);
            foreach (string id in Crew)
            {
                CampOrderTests.Work(root: root, survivor: id, position: -25_000, target: Wall);
            }
        });
        CampRolesTests.NoUpgrades(session: session);
        CampSafetyTests.AtFire(session: session, keep: [.. Crew]);
        RunPublication before = CampSafetyTests.Root(session: session);
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Structure(session: session, id: Wall).Order.ShouldBeNull();
        foreach (string id in Crew)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Returning", null, 1, -25_000m));
        }

        int steps = 0;
        while (Crew.Any(predicate: id => Record(session: session, id: id).intent != 0))
        {
            session.Step(elapsedMilliseconds: 1000);
            steps++;
            steps.ShouldBeLessThanOrEqualTo(expected: 10);
            Crew.Select(selector: id => Decision(session: session, id: id).target).ShouldAllBe(
                    elementPredicate: target => target == null);
            Record(session: session, id: "survivor-05").ShouldBe(expected: ("Idle", null, 0,
                    CampSafetyTests.FireX));
        }

        foreach (string id in Crew)
        {
            Record(session: session, id: id).activity.ShouldBe(expected: "Idle");
            Position(session: session, id: id).ShouldBeGreaterThanOrEqualTo(expected: -4_000);
        }

        string home = People(session: session);
        session.Step(elapsedMilliseconds: 1000);
        People(session: session).ShouldBe(expected: home);
        CampRecruitTests.NewEvents(before: before, after: CampSafetyTests.Root(session: session))
                .ShouldBe(expected: [(CampEventKind.OrderCompleted, Wall)]);
        FoundationSession plain = CampOrderTests.Plain(contactX: -25_000);
        CampCrew.Workers(session: plain);
        CampSafetyTests.Seed(session: plain, edit: root => CampOrderTests.Frame(root: root, id: Wall,
                x: -25_000, health: 62.5m, maximum: 250, done: 0));
        string still = People(session: plain);
        plain.Step(elapsedMilliseconds: 1000);
        People(session: plain).ShouldBe(expected: still);
    }

    /// <summary>E092: rank, distance and ID order work, and every override decides before it.</summary>
    [Fact]
    public void Phase07_E092_RankDistanceIdAndOverridesOrderWork()
    {
        Towers();
        Held();
        FoundationSession danger = Staffed();
        SiteOrder order = Order(session: danger, id: RightWall);
        CampSafetyTests.Threat(session: danger, id: "hostile-1", x: 37_000);
        for (int step = 0; step < 2; step++)
        {
            danger.Step(elapsedMilliseconds: 1000);
            Decision(session: danger, id: Worker).kind.ShouldBe(expected: CampActivityKind.Fleeing);
            CampSafetyTests.Events(session: danger).Count(predicate: row =>
                    Same(left: CampSafetyTests.Kind(row: row), right: "InterruptedDanger")).ShouldBe(expected: 1);
            Same(left: Site(session: danger, id: RightWall).waiting, right: "Danger").ShouldBeTrue();
            Kept(order: Order(session: danger, id: RightWall), terms: order);
        }

        FoundationSession hungry = Staffed();
        order = Order(session: hungry, id: RightWall);
        hungry.TryUpdateVitals(survivorId: Worker, health: 60, stamina: 100).ShouldBeTrue();
        long berry = CampReservesTests.Carry(session: hungry, survivorId: Worker,
                definitionId: CampReservesTests.Berries, quantity: 1);
        Policy(session: hungry).Camp.People.ActivityOf(survivorId: Worker).ShouldNotBeNull().Kind
                .ShouldBe(expected: CampActivityKind.Eating);
        hungry.Step(elapsedMilliseconds: 1000);
        hungry.Inventory.Find(itemId: berry).ShouldBeNull();
        Decision(session: hungry, id: Worker).kind.ShouldNotBe(expected: CampActivityKind.Building);
        int steps = 0;
        while (Decision(session: hungry, id: Worker).kind != CampActivityKind.Building)
        {
            hungry.Step(elapsedMilliseconds: 1000);
            (++steps).ShouldBeLessThanOrEqualTo(expected: 10);
        }

        Decision(session: hungry, id: Worker).ShouldBe(expected: (CampActivityKind.Building, RightWall));
        Kept(order: Order(session: hungry, id: RightWall), terms: order);
        Nightfall();
    }

    /// <summary>E093: exact contact subunits choose tasks; credit is the exact sum of counted worker-seconds.</summary>
    [Fact]
    public void Phase07_E093_ExactDistancesAndWorkerSeconds()
    {
        Probes();
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            SeedFrame(root: root, id: Wall);
            CampCrew.Hire(root: root, ids: [.. Crew]);
            CampOrderTests.Work(root: root, survivor: Worker, position: -25_000, target: Wall);
            Assign(root: root, role: "gatherer", ids: Idlers);
        });
        decimal expected = 0;
        for (int step = 1; step <= 9; step++)
        {
            ImmutableArray<string> held = [.. Crew.Where(predicate: id => Decision(session: session, id: id)
                    == (CampActivityKind.Building, Wall))];
            session.Step(elapsedMilliseconds: 1000);
            int counted = held.Count(predicate: id => Math.Abs(value: Position(session: session, id: id) + 25_000)
                    <= 3_000);
            counted.ShouldBe(expected: step < 6 ? 1 : 3);
            expected += counted;
            Order(session: session).WorkDone.ShouldBe(expected: expected);
        }

        expected.ShouldBe(expected: 17);
        SiteOrder before = Order(session: session);
        session.Step(elapsedMilliseconds: 0);
        CampOrderTests.Terms(order: Order(session: session)).ShouldBe(expected: CampOrderTests.Terms(
                order: before));
        FoundationSession edge = CampSafetyTests.Camp();
        edge.Step(elapsedMilliseconds: 599_500);
        CampSafetyTests.Seed(session: edge, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            foreach (string id in Crew)
            {
                CampOrderTests.Work(root: root, survivor: id, position: 25_000, target: RightWall);
            }
        });
        edge.Step(elapsedMilliseconds: 1000);
        Order(session: edge, id: RightWall).WorkDone.ShouldBe(expected: 1.5m);
        Crew.Select(selector: id => Decision(session: edge, id: id).kind).ShouldAllBe(elementPredicate: kind =>
                kind == CampActivityKind.Retreating);
    }

    /// <summary>E094: dispatch and completion commit once across reads, restores and a job change.</summary>
    [Fact]
    public void Phase07_E094_DispatchAndCompletionCommitOnce()
    {
        FoundationSession session = Walking();
        string people = People(session: session);
        string terms = CampOrderTests.Terms(order: Order(session: session)).ToString();
        string row = CampOrderTests.Row(session: session, id: Wall).GetRawText();
        session.Step(elapsedMilliseconds: 0);
        _ = CampRecruitTests.Fund(session: session, amount: 5);
        for (int read = 0; read < 2; read++)
        {
            People(session: session).ShouldBe(expected: people);
            CampOrderTests.Terms(order: Order(session: session)).ToString().ShouldBe(expected: terms);
            CampOrderTests.Row(session: session, id: Wall).GetRawText().ShouldBe(expected: row);
        }

        FoundationSession twin = Walking();
        _ = CampRecruitTests.Fund(session: twin, amount: 5);
        CampOrderTests.RoundTrip(session: session);
        People(session: session).ShouldBe(expected: people);
        RunPublication before = CampSafetyTests.Root(session: session);
        int steps = 0;
        while (CampOrderTests.Structure(session: twin, id: Wall).Order is not null)
        {
            session.Step(elapsedMilliseconds: 1000);
            twin.Step(elapsedMilliseconds: 1000);
            (++steps).ShouldBeLessThanOrEqualTo(expected: 20);
            People(session: session).ShouldBe(expected: People(session: twin));
            (CampOrderTests.Structure(session: session, id: Wall).Order?.WorkDone).ShouldBe(
                    expected: CampOrderTests.Structure(session: twin, id: Wall).Order?.WorkDone);
        }

        CampOrderTests.Structure(session: session, id: Wall).Order.ShouldBeNull();
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Crew.Select(selector: id => Decision(session: session, id: id).target).ShouldAllBe(
                    elementPredicate: target => target == null);
        }

        CampRecruitTests.NewEvents(before: before, after: CampSafetyTests.Root(session: session))
                .ShouldBe(expected: [(CampEventKind.OrderCompleted, Wall)]);
        Reassign();
    }

    /// <summary>E095: claims, a worker's death and a Respawn lease converge in one host order.</summary>
    [Fact]
    public async Task Phase07_E095_ClaimsDeathAndLeasesConverge()
    {
        FoundationSession race = CampSafetyTests.Camp();
        CampCrew.Workers(session: race, ids: [.. Crew, .. Idlers]);
        CampSafetyTests.Seed(session: race, edit: root => SeedFrame(root: root, id: Wall));
        race.Step(elapsedMilliseconds: 1000);
        Order(session: race).Contributors.ShouldBeEmpty();
        CampSafetyTests.Root(session: race).Camp.People.Activities.Count(predicate: activity =>
                activity.Kind == CampActivityKind.Building).ShouldBe(expected: 3);
        Shot();
        await Lease(stepFirst: true);
        await Lease(stepFirst: false);
    }

    /// <summary>
    /// D-25: an opening unassigned survivor idle at −8 u walks to the fire, waits there without moving and accepts a
    /// paid job from a player at the main building; assigned, controlled and hostile figures are never pulled home.
    /// </summary>
    [Fact]
    public void IdleUnassigned_AwayFromFire_WalksToTheFire()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Assign(root: root, role: "gatherer", ids: ["survivor-02"]);
            Assign(root: root, role: "hunter", ids: ["survivor-03"]);
            Assign(root: root, role: "melee-warrior", ids: ["survivor-04"]);
        });
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: 40_000);
        Record(session: session, id: "survivor-05").ShouldBe(expected: ("Idle", null, 0, -8_000m));
        foreach (string id in (string[])["survivor-02", "survivor-03", "survivor-04"])
        {
            Fireside(session: session, id: id).ShouldBeNull(customMessage: id);
        }

        decimal owner = Position(session: session, id: CampSafetyTests.Owner);
        WorldHostile hostile = Hostile(session: session);
        int steps = 0;
        while (!RunCampSupplies.AtStash(world: CampSafetyTests.Root(session: session).World,
                survivor: CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: "survivor-05"))
                || Record(session: session, id: "survivor-05").activity is not "Idle")
        {
            session.Step(elapsedMilliseconds: 1000);
            steps++;
            steps.ShouldBeLessThanOrEqualTo(expected: 4, customMessage: "3 u per Step from −8 u into the 4 u reach");
            Record(session: session, id: "survivor-05").target.ShouldBeNull();
        }

        Record(session: session, id: "survivor-05").ShouldBe(expected: ("Idle", null, 0, -2_000m));
        Position(session: session, id: CampSafetyTests.Owner).ShouldBe(expected: owner);
        Hostile(session: session).ShouldBe(expected: hostile);
        foreach (string id in (string[])["survivor-02", "survivor-03", "survivor-04"])
        {
            Same(left: Record(session: session, id: id).activity, right: "Returning").ShouldBeFalse(
                    customMessage: id);
        }

        WaitsForAJob(session: session);
    }

    /// <summary>
    /// D-26: the five opening unassigned survivors walk to the fire and wait there for 30 s without any stash upkeep:
    /// every item (stash gear, stash food, carried outfit) stays exactly where it was.
    /// </summary>
    [Fact]
    public void IdleUnassigned_AtTheFire_TakesNoStashUpkeep()
    {
        FoundationSession session = CampSafetyTests.Camp();
        ImmutableArray<string> opening = [.. Crew, .. Idlers];
        RunPublication start = CampSafetyTests.Root(session: session);
        foreach (string id in opening)
        {
            CampSafetyTests.Find(root: start, id: id).Role.ShouldBe(expected: start.Definitions.InitialRole);
        }

        ImmutableArray<InventoryItem> items = Items(session: session);
        int food = CampReservesTests.StashFood(session: session);
        for (int step = 0; step < 30; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Changed(before: items, after: Items(session: session)).ShouldBeEmpty(customMessage: $"step {step}");
        }

        RunPublication root = CampSafetyTests.Root(session: session);
        foreach (string id in opening)
        {
            RunCampSupplies.AtStash(world: root.World, survivor: CampSafetyTests.Find(root: root, id: id))
                    .ShouldBeTrue(customMessage: id);
            Record(session: session, id: id).activity.ShouldBe(expected: "Idle", customMessage: id);
            CampReservesTests.Food(session: session, survivorId: id).ShouldBe(expected: 0, customMessage: id);
        }

        CampReservesTests.StashFood(session: session).ShouldBe(expected: food);
    }

    /// <summary>
    /// D-26: a hurt unassigned survivor waiting at the fire still eats below the threshold, one stash food item at a
    /// time (a meal trip, RestockingFood Stage 1), keeps no reserve and takes no gear; once fed it waits Idle again.
    /// </summary>
    [Fact]
    public void IdleUnassigned_HurtAtTheFire_StillEatsOneItemAtATime()
    {
        FoundationSession session = CampSafetyTests.Camp();
        const string Hurt = "survivor-05";
        int steps = 0;
        while (!RunCampSupplies.AtStash(world: CampSafetyTests.Root(session: session).World,
                survivor: CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: Hurt))
                || Record(session: session, id: Hurt).activity is not "Idle")
        {
            session.Step(elapsedMilliseconds: 1000);
            steps++;
            steps.ShouldBeLessThanOrEqualTo(expected: 4);
        }

        session.TryUpdateVitals(survivorId: Hurt, health: 20, stamina: 100).ShouldBeTrue();
        ImmutableArray<InventoryItem> gear = Items(session: session, food: false);
        int food = CampReservesTests.StashFood(session: session);
        decimal health = 20;
        bool ate = false;
        bool meal = false;
        string trace = "";
        for (int step = 0; step < 120 && (!ate || RunCampSupplies.Hungry(survivor: CampSafetyTests.Find(
                root: CampSafetyTests.Root(session: session), id: Hurt), definitions: session.Definitions)
                || Record(session: session, id: Hurt).activity is not "Idle"); step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            CampActivity activity = CampReservesTests.Activity(session: session, survivorId: Hurt);
            meal |= activity is { Kind: CampActivityKind.RestockingFood, Stage: 1 };
            int carried = CampReservesTests.Food(session: session, survivorId: Hurt);
            trace += $" {step}:{activity.Kind}/{activity.Stage}/{carried}";
            activity.Kind.ShouldNotBe(expected: CampActivityKind.CollectingEquipment);
            CampReservesTests.Food(session: session, survivorId: Hurt).ShouldBeLessThanOrEqualTo(expected: 1,
                    customMessage: trace);
            Changed(before: gear, after: Items(session: session, food: false)).ShouldBeEmpty(
                    customMessage: $"step {step}");
            decimal now = CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: Hurt).Health;
            ate |= now >= health + 8;
            health = now;
        }

        ate.ShouldBeTrue();
        meal.ShouldBeTrue();
        RunCampSupplies.Hungry(survivor: CampSafetyTests.Find(root: CampSafetyTests.Root(session: session),
                id: Hurt), definitions: session.Definitions).ShouldBeFalse();
        Record(session: session, id: Hurt).activity.ShouldBe(expected: "Idle");
        int left = CampReservesTests.Food(session: session, survivorId: Hurt);
        left.ShouldBeLessThanOrEqualTo(expected: 1);
        CampReservesTests.StashFood(session: session).ShouldBeLessThan(expected: food - left);
    }

    internal const string Wall = "left.wall.1";

    internal const string OuterWall = "left.wall.2";

    internal const string Tower = "left.tower.1";

    internal const string RightClearing = "right.clearing.1";

    internal const string Worker = "survivor-02";

    internal const string RightWall = "right.wall.1";

    /// <summary>The nearer distance probe: a DT-09 tower ID ordinally larger than <see cref="FarProbe"/>.</summary>
    internal const string NearProbe = "right.tower.1";

    /// <summary>The farther distance probe: a DT-09 tower ID ordinally smaller than <see cref="NearProbe"/>.</summary>
    internal const string FarProbe = "left.tower.1";

    /// <summary>Gets the three lowest NPCs. As workers they are the first claimants of any task.</summary>
    internal static ImmutableArray<string> Crew { get; } = ["survivor-02", "survivor-03", "survivor-04"];

    /// <summary>Gets the two other NPCs of the opening camp of six people.</summary>
    internal static ImmutableArray<string> Idlers { get; } = ["survivor-05", "survivor-06"];

    /// <summary>Places and funds the local player at the world x and buys the site with one camp-build.</summary>
    internal static CampActionStatus Buy(FoundationSession session, string site, long x)
    {
        CampRecruitTests.Place(session: session, id: CampSafetyTests.Owner,
                position: CampOrderTests.Relative(session: session, x: x));
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        CampActionStatus status = CampOrderTests.Build(session: session, sequence: 1, site: site, price: 20).status;
        return status;
    }

    /// <summary>Reads one survivor's public activity and target, its camp intent and its exact position.</summary>
    internal static (string? activity, string? target, int intent, decimal position) Record(FoundationSession session,
            string id)
    {
        JsonElement row = CampSafetyTests.Person(session: session, id: id);
        return (Text(row: row, name: "Activity"), Text(row: row, name: "TargetId"),
                CampSafetyTests.Intent(session: session, id: id), Position(session: session, id: id));
    }

    /// <summary>Reads the order kind, Workers and Waiting of one public Sites row.</summary>
    internal static (string? order, int workers, string? waiting) Site(FoundationSession session, string id)
    {
        JsonElement row = CampOrderTests.Row(session: session, id: id);
        return (Text(row: row, name: "Order"), row.GetProperty(propertyName: "Workers").GetInt32(),
                Text(row: row, name: "Waiting"));
    }

    /// <summary>Gets the survivor's exact contact x in world subunits.</summary>
    internal static decimal Position(FoundationSession session, string id)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return root.World.Origin.X + CampSafetyTests.Position(session: session, id: id);
    }

    /// <summary>Reads the committed order of a structure.</summary>
    internal static SiteOrder Order(FoundationSession session, string id = Wall)
    {
        return CampOrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull();
    }

    /// <summary>Lists every survivor's public People row, position and camp intent as one comparable text.</summary>
    internal static string People(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return string.Join(separator: '\n', values: root.Population.Survivors.Select(selector: survivor =>
        {
            int intent = root.Camp.IntentFor(survivorId: survivor.Id)?.Direction ?? 0;
            CampActivity? activity = root.Camp.People.ActivityOf(survivorId: survivor.Id);
            return FormattableString.Invariant(
                    formattable: $"{survivor.Id}|{survivor.PositionSubunitsExact}|{intent}|{activity}");
        }));
    }

    /// <summary>Reads every public Sites row.</summary>
    internal static ImmutableArray<JsonElement> Sites(FoundationSession session)
    {
        return [.. session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Sites")
                .EnumerateArray()];
    }

    internal static string? Text(JsonElement row, string name)
    {
        return CampOrderTests.Text(row: row, name: name);
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>Finds one structure record in a captured snapshot.</summary>
    internal static JsonObject Structure(JsonObject root, string id)
    {
        return CampSeamTests.Rows(root: root, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
    }

    /// <summary>Seeds a paid tier-1 Construction frame at a quarter of the maximum on an authored site.</summary>
    internal static void SeedFrame(JsonObject root, string id, decimal done = 0)
    {
        JsonObject row = Structure(root: root, id: id);
        bool wall = row["Kind"].ShouldNotBeNull().GetValue<int>() == (int)SiteKind.Wall;
        decimal maximum = wall ? 250 : 300;
        row["Order"] = JsonNode.Parse(json: CampOrderTests.OrderJson(kind: SiteOrderKind.Construction,
                tier: 1, paid: wall ? 20 : 40, total: wall ? 20 : 30, done: done));
        Body(root: root, id: id, x: row["X"].ShouldNotBeNull().GetValue<long>(), completed: false, wall: wall,
                health: maximum / 4, maximum: maximum);
    }

    /// <summary>
    /// Seeds a completed tier-1 structure with a Completed, Living Defense at the health below its tier-1 maximum and
    /// a paid Repair order with the DT-10 fee, TargetTier 1 and no WorkTotal.
    /// </summary>
    internal static void SeedRepair(JsonObject root, string id, decimal health)
    {
        JsonObject row = Structure(root: root, id: id);
        var kind = (SiteKind)row["Kind"].ShouldNotBeNull().GetValue<int>();
        (decimal maximum, int fee) = kind switch
        {
            SiteKind.Main => (600m, 50),
            SiteKind.Wall => (250m, 10),
            _ => (300m, 20),
        };
        row["CompletedTier"] = 1;
        row["LastCompletedTier"] = 1;
        row["Order"] = JsonNode.Parse(json: CampOrderTests.OrderJson(kind: SiteOrderKind.Repair, tier: 1,
                paid: fee, total: null, done: 0));
        Body(root: root, id: id, x: row["X"].ShouldNotBeNull().GetValue<long>(), completed: true,
                wall: kind == SiteKind.Wall, health: health, maximum: maximum);
    }

    /// <summary>Builds a DT-10 Clearing order for the clearing ordinal, as 07-21's E103 states it.</summary>
    internal static JsonNode? ClearingOrder(int ordinal)
    {
        (int paid, decimal total) = ordinal switch
        {
            1 => (15, 30m),
            2 => (25, 45m),
            _ => (35, 60m),
        };
        return JsonNode.Parse(json: CampOrderTests.OrderJson(kind: SiteOrderKind.Clearing, tier: ordinal,
                paid: paid, total: total, done: 0));
    }

    /// <summary>Seeds the paid main Upgrade to tier 2 (200 paid, 90 worker-seconds).</summary>
    internal static void Upgrade(JsonObject root)
    {
        Structure(root: root, id: RunCampSites.MainId)["Order"] = JsonNode.Parse(json: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Upgrade, tier: 2, paid: 200, total: 90, done: 0));
    }

    /// <summary>Steps 1 000 ms and checks that the Step raised the revision by exactly one.</summary>
    private static void Advance(FoundationSession session)
    {
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: 1000);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        Site(session: session, id: Wall).workers.ShouldBeLessThanOrEqualTo(expected: 3);
    }

    /// <summary>
    /// Checks that every NPC without the worker job still waits Idle at the fire, where the test seated it
    /// (<see cref="CampSafetyTests.AtFire"/>, D-25), with no camp intent.
    /// </summary>
    private static void Untouched(FoundationSession session)
    {
        foreach (string id in Idlers)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Idle", null, 0, CampSafetyTests.FireX));
        }
    }

    /// <summary>Checks the completed frame and that only one OrderCompleted followed the purchase.</summary>
    private static void Completed(FoundationSession session, RunPublication bought)
    {
        WorldDefense wall = CampOrderTests.Defense(session: session, id: Wall).ShouldNotBeNull();
        (wall.Completed, wall.Health, wall.Maximum).ShouldBe(expected: (true, 250m, (decimal?)250m));
        CampOrderTests.Structure(session: session, id: Wall).Order.ShouldBeNull();
        CampRecruitTests.NewEvents(before: bought, after: CampSafetyTests.Root(session: session))
                .ShouldBe(expected: [(CampEventKind.OrderCompleted, Wall)]);
        CampOrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
    }

    /// <summary>Walks the returning crew home 3 u per Step until a decision finds them in the stash reach.</summary>
    private static void WalkHome(FoundationSession session)
    {
        decimal x = -23_000;
        while (x < -4_000)
        {
            Advance(session: session);
            x += 3_000;
            foreach (string id in Crew)
            {
                Record(session: session, id: id).ShouldBe(expected: x < -4_000 ? ("Returning", null, 1, x)
                        : ("Idle", null, 0, x));
            }

            Untouched(session: session);
        }

        Advance(session: session);
        foreach (string id in Crew)
        {
            Record(session: session, id: id).ShouldBe(expected: ("Idle", null, 0, x));
        }
    }

    /// <summary>Steps 1 000 ms and reads survivor-02's decision.</summary>
    private static (CampActivityKind kind, string? target) Next(FoundationSession session)
    {
        session.Step(elapsedMilliseconds: 1000);
        return Decision(session: session, id: Worker);
    }

    /// <summary>Reads a survivor's committed activity kind and target; no record reads as Idle.</summary>
    private static (CampActivityKind kind, string? target) Decision(FoundationSession session, string id)
    {
        CampActivity? activity = CampSafetyTests.Root(session: session).Camp.People
                .ActivityOf(survivorId: id);
        return (activity?.Kind ?? CampActivityKind.Idle, activity?.TargetId);
    }

    /// <summary>Runs Build.Decide for one survivor over the current root with a 1 000 ms interval.</summary>
    private static CampPolicyOutcome? DecideNow(FoundationSession session, string id)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        long now = root.ElapsedMilliseconds;
        var context = new CampPolicyContext(candidate: RunCampPolicy.Of(root: root),
                interval: new CampInterval(previous: now, now: checked(now + 1000), definitions: root.Definitions),
                night: root.Camp.Clock.Night, nightfallAt: null);
        return BuildDuty.Decide(context: context, survivor: CampSafetyTests.Find(root: root, id: id),
                activity: root.Camp.People.ActivityOf(survivorId: id).ShouldNotBeNull());
    }

    /// <summary>Runs the D-25 fireside hook for one survivor over the current root with a 1 000 ms interval.</summary>
    private static CampPolicyOutcome? Fireside(FoundationSession session, string id)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        long now = root.ElapsedMilliseconds;
        var context = new CampPolicyContext(candidate: RunCampPolicy.Of(root: root),
                interval: new CampInterval(previous: now, now: checked(now + 1000), definitions: root.Definitions),
                night: root.Camp.Clock.Night, nightfallAt: null);
        return BuildDuty.Fireside(context: context, survivor: CampSafetyTests.Find(root: root, id: id),
                activity: root.Camp.People.ActivityOf(survivorId: id) ?? new CampActivity(survivorId: id,
                        kind: CampActivityKind.Idle, targetId: null, stage: 0, reason: null, cargo: [],
                        decidedAt: null));
    }

    /// <summary>Reads the single hostile stand-in.</summary>
    private static WorldHostile Hostile(FoundationSession session)
    {
        return CampSafetyTests.Root(session: session).World.Hostiles.Single();
    }

    /// <summary>
    /// Steps until every idler waits at the fire, checks that further Steps keep the idlers' records and positions
    /// (no jitter), then gives survivor-05 a paid job from the main building, charged once.
    /// </summary>
    private static void WaitsForAJob(FoundationSession session)
    {
        int steps = 0;
        while (Idlers.Any(predicate: id => Record(session: session, id: id).activity is not "Idle"
                || Record(session: session, id: id).intent != 0))
        {
            session.Step(elapsedMilliseconds: 1000);
            steps++;
            steps.ShouldBeLessThanOrEqualTo(expected: 3);
        }

        string waiting = Idling(session: session);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Record(session: session, id: "survivor-05").ShouldBe(expected: ("Idle", null, 0, -2_000m));
            Fireside(session: session, id: "survivor-05").ShouldBeNull();
            Idling(session: session).ShouldBe(expected: waiting);
        }

        CampRecruitTests.Place(session: session, id: CampSafetyTests.Owner,
                position: CampOrderTests.Relative(session: session, x: 0));
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: "survivor-05", role: "gatherer", price: 8,
                controller: CampSafetyTests.Control()).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-05").Role.ShouldBe(expected: "gatherer");
    }

    /// <summary>
    /// Gets the direct stash items and every survivor's carried items in ascending ID order, without food when
    /// <paramref name="food"/> is false; record equality compares every field (definition, quantity, condition,
    /// location). Wildlife bodies, which move with their animals, are not upkeep and stay out.
    /// </summary>
    private static ImmutableArray<InventoryItem> Items(FoundationSession session, bool food = true)
    {
        RunInventory inventory = session.Inventory;
        return [.. inventory.Items.Where(predicate: item => item.Location is StashCell)
                .Concat(second: CampSafetyTests.Root(session: session).Population.Survivors.SelectMany(
                        selector: survivor => inventory.CarriedBy(survivorId: survivor.Id)))
                .Where(predicate: item => food || !session.Definitions.Food.ContainsKey(key: item.DefinitionId))
                .OrderBy(keySelector: item => item.Id)];
    }

    /// <summary>Lists the ID, definition and quantity of every item added, removed or changed in between.</summary>
    private static string Changed(ImmutableArray<InventoryItem> before, ImmutableArray<InventoryItem> after)
    {
        return string.Join(separator: ' ', values: before.Except(second: after).Concat(second: after.Except(
                second: before)).Select(selector: item => FormattableString.Invariant(
                        formattable: $"{item.Id}:{item.DefinitionId}x{item.Quantity}")));
    }

    /// <summary>Lists the idlers' People rows, positions and camp intents as one comparable text.</summary>
    private static string Idling(FoundationSession session)
    {
        return string.Join(separator: '\n', values: People(session: session).Split(separator: '\n').Where(
                predicate: line => Idlers.Any(predicate: id => line.StartsWith(value: id + "|",
                        comparisonType: StringComparison.Ordinal))));
    }

    private static bool Carried(FoundationSession session, long item)
    {
        return session.Inventory.PathTo(itemId: item)?.IsCarriedBy(survivorId: Worker) == true;
    }

    /// <summary>
    /// Seeds the DT-07 rank fixture: every NPC but the worker survivor-02 a gatherer, it beside left.tower.1, a main
    /// repair at 300 of 600, damaged completed left.wall.2 (the border wall), left.wall.1 and left.tower.1 with repair
    /// orders, a right.wall.1 frame and a right.clearing.1 Clearing order.
    /// </summary>
    private static FoundationSession RankCamp()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Assign(root: root, role: "gatherer", ids: ["survivor-03", "survivor-04", .. Idlers]);
            CampCrew.Hire(root: root, ids: Worker);
            CampSafetyTests.Move(root: root, id: Worker, x: -21_000);
            SeedRepair(root: root, id: RunCampSites.MainId, health: 300);
            SeedRepair(root: root, id: OuterWall, health: 10);
            SeedRepair(root: root, id: Wall, health: 10);
            SeedRepair(root: root, id: Tower, health: 10);
            SeedFrame(root: root, id: RightWall);
            CampSafetyTests.Clearing(root: root, id: RightClearing)["Order"] = ClearingOrder(ordinal: 1);
        });
        CampRolesTests.NoUpgrades(session: session);
        return session;
    }

    /// <summary>
    /// Starts an authored camp with four workers and a paid main Upgrade (tier 2, 200 paid, 90 seconds) that three of
    /// them work on.
    /// </summary>
    private static FoundationSession Upgrading()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session, ids: [.. Crew, "survivor-05"]);
        CampSafetyTests.Seed(session: session, edit: root => Structure(root: root, id: RunCampSites.MainId)
                ["Order"] = JsonNode.Parse(json: CampOrderTests.OrderJson(kind: SiteOrderKind.Upgrade,
                        tier: 2, paid: 200, total: 90, done: 0)));
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Site(session: session, id: RunCampSites.MainId).ShouldBe(expected: ("Upgrade", 3, null));
        return session;
    }

    /// <summary>
    /// Seeds a right.wall.1 frame and a stand-in and reads Waiting before and after a Step; a worker kept from the
    /// frame walks to the fire (D-25).
    /// </summary>
    private static (string? before, string? after) Danger(long threat)
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session);
        CampSafetyTests.Seed(session: session, edit: root => SeedFrame(root: root, id: RightWall));
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: threat);
        string? before = Site(session: session, id: RightWall).waiting;
        session.Step(elapsedMilliseconds: 1000);
        Decision(session: session, id: Worker).ShouldBe(expected: threat <= 37_000
                ? (CampActivityKind.Returning, null) : (CampActivityKind.Building, RightWall));
        return (before, Site(session: session, id: RightWall).waiting);
    }

    /// <summary>Finds one world Defense row in a captured snapshot.</summary>
    private static JsonObject Defense(JsonObject root, string id)
    {
        return root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
    }

    /// <summary>Replaces any Defense row of the ID with one living row.</summary>
    private static void Body(JsonObject root, string id, long x, bool completed, bool wall, decimal health,
            decimal maximum)
    {
        JsonArray defenses = root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray();
        JsonNode? existing = defenses.FirstOrDefault(predicate: row => Same(
                left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: id));
        if (existing is not null)
        {
            _ = defenses.Remove(item: existing);
        }

        CampOrderTests.Body(root: root, id: id, x: x, completed: completed, wall: wall, health: health,
                maximum: maximum);
    }

    /// <summary>
    /// Steps a camp without any paid order, its three workers and its unemployed survivors already waiting at the fire
    /// (D-25), and checks that nobody moves and no structure row waits.
    /// </summary>
    private static void Quiet(int steps)
    {
        FoundationSession session = CampSafetyTests.Seated();
        CampCrew.Workers(session: session);
        string before = People(session: session);
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            People(session: session).ShouldBe(expected: before);
        }

        foreach (JsonElement row in Sites(session: session).Where(predicate: row =>
                !Same(left: Text(row: row, name: "Kind"), right: "Clearing")))
        {
            row.GetProperty(propertyName: "Waiting").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        }
    }

    /// <summary>From contact 0 the equal-distance tower frames resolve to the ordinally smaller left.tower.1.</summary>
    private static void Towers()
    {
        FoundationSession towers = CampSafetyTests.Camp();
        CampCrew.Workers(session: towers, ids: [.. Crew, "survivor-05"]);
        CampSafetyTests.Seed(session: towers, edit: root => CampSafetyTests.Move(root: root, id: Worker, x: 0));
        towers.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Seed(session: towers, edit: root =>
        {
            SeedFrame(root: root, id: Tower);
            SeedFrame(root: root, id: "right.tower.1");
        });
        towers.Step(elapsedMilliseconds: 1000);
        Decision(session: towers, id: Worker).ShouldBe(expected: (CampActivityKind.Building, Tower));
        Decision(session: towers, id: "survivor-05").ShouldBe(expected: (CampActivityKind.Building,
                "right.tower.1"));
    }

    /// <summary>
    /// On the authored tower geometry (left.tower.1 at −21 000, right.tower.1 at +21 000), survivor-02 decides first,
    /// so no claim weighs in: from +1 the frame 20 999 subunits away beats the one 21 001 away despite its larger ID,
    /// and from exactly 0 the equal distances go to the ordinally smaller ID (07-29 1D2-IN-04: 07-32 had moved the
    /// frames to unauthored positions).
    /// </summary>
    private static void Probes()
    {
        Probed(x: 1).ShouldBe(expected: (CampActivityKind.Building, NearProbe));
        Probed(x: 0).ShouldBe(expected: (CampActivityKind.Building, FarProbe));
    }

    /// <summary>
    /// Seeds both probe frames at their authored X and survivor-02 at x, then returns Build.Decide's choice from that
    /// exact contact (a Step would first move the survivor on its earlier intent).
    /// </summary>
    private static (CampActivityKind kind, string? target) Probed(long x)
    {
        FoundationSession probes = CampSafetyTests.Camp();
        CampCrew.Workers(session: probes);
        probes.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Seed(session: probes, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: Worker, x: x);
            SeedFrame(root: root, id: NearProbe);
            SeedFrame(root: root, id: FarProbe);
        });
        (CampOrderTests.Structure(session: probes, id: NearProbe).X, CampOrderTests.Structure(session: probes,
                id: FarProbe).X).ShouldBe(expected: (21_000L, -21_000L), customMessage: "the authored DT-09 tower X");
        CampActivity decided = DecideNow(session: probes, id: Worker).ShouldNotBeNull().Activity;
        return (decided.Kind, decided.TargetId);
    }

    /// <summary>
    /// Three incumbents keep a frame against the lower newcomer survivor-02, a worker too, which takes no claim and
    /// walks to the fire instead (D-25).
    /// </summary>
    private static void Held()
    {
        FoundationSession held = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: held, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            CampCrew.Hire(root: root, ids: Worker);
            foreach (string id in (string[])["survivor-04", "survivor-05", "survivor-06"])
            {
                CampOrderTests.Work(root: root, survivor: id, position: 25_000, target: RightWall);
            }
        });
        held.Step(elapsedMilliseconds: 1000);
        foreach (string id in (string[])["survivor-04", "survivor-05", "survivor-06"])
        {
            Decision(session: held, id: id).ShouldBe(expected: (CampActivityKind.Building, RightWall));
        }

        Record(session: held, id: Worker).ShouldBe(expected: ("Returning", null, 1, -8_000m));
        Site(session: held, id: RightWall).ShouldBe(expected: ("Construction", 3, null));
    }

    /// <summary>Gives each named survivor the role in a captured snapshot.</summary>
    private static void Assign(JsonObject root, string role, IEnumerable<string> ids)
    {
        foreach (string id in ids)
        {
            CampSafetyTests.Survivor(root: root, id: id)["Role"] = role;
        }
    }

    /// <summary>Moves each named survivor to the world x of an origin-0 camp in a captured snapshot.</summary>
    private static void Move(JsonObject root, IEnumerable<string> ids, long x)
    {
        foreach (string id in ids)
        {
            CampSafetyTests.Move(root: root, id: id, x: x);
        }
    }

    /// <summary>
    /// Places the worker survivor-02 at x, Steps once without an order, seeds the order with that Step's D-25 walk to
    /// the fire dropped (<see cref="CampReservesTests.DropWalk"/>) and Steps once more; returns the decided Stage and
    /// camp intent.
    /// </summary>
    private static (int stage, int intent) Arrive(Action<JsonObject> order, long x)
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session, ids: Worker);
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: Worker, x: x));
        session.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampReservesTests.DropWalk(root: root, survivorId: Worker);
            order(obj: root);
        });
        session.Step(elapsedMilliseconds: 1000);
        Position(session: session, id: Worker).ShouldBe(expected: x);
        return (CampSafetyTests.Activity(session: session).Stage, CampSafetyTests.Intent(session: session,
                id: Worker));
    }

    /// <summary>A camp whose people are all gatherers or leased has no worker and keeps its order untouched.</summary>
    private static void Stalled(FoundationSession session, IEnumerable<string> gatherers)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Assign(root: root, role: "gatherer", ids: gatherers);
            SeedFrame(root: root, id: Wall);
        });
        string terms = CampOrderTests.Terms(order: Order(session: session)).ToString();
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            CampOrderTests.Terms(order: Order(session: session)).ToString().ShouldBe(expected: terms);
            Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 0, "Worker"));
        }
    }

    /// <summary>Checks that the order kept its paid terms and that its work never decreased.</summary>
    private static void Kept(SiteOrder order, SiteOrder terms)
    {
        (order.Kind, order.Paid, order.AcceptedAt, order.WorkTotal).ShouldBe(expected: (terms.Kind, terms.Paid,
                terms.AcceptedAt, terms.WorkTotal));
        order.WorkDone.ShouldBeGreaterThanOrEqualTo(expected: terms.WorkDone);
    }

    /// <summary>Starts a right.wall.1 frame worked by survivor-02 alone, every other NPC a gatherer.</summary>
    private static FoundationSession Staffed()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            CampOrderTests.Work(root: root, survivor: Worker, position: 25_000, target: RightWall);
            Assign(root: root, role: "gatherer", ids: ["survivor-03", "survivor-04", .. Idlers]);
        });
        session.Step(elapsedMilliseconds: 1000);
        Site(session: session, id: RightWall).workers.ShouldBe(expected: 1);
        return session;
    }

    /// <summary>
    /// Exterior right.wall.1 builders retreat at nightfall and interior main builders go inside, so neither order gets
    /// work at night. After one long Step to 899 000 and 1 000 ms Steps across the 900 000 dawn everybody comes out,
    /// and one Step later both orders are staffed again with their work unchanged: the three lowest IDs take the main
    /// building beside them, the other two the wall.
    /// </summary>
    private static void Nightfall()
    {
        FoundationSession session = CampSafetyTests.Camp();
        session.Step(elapsedMilliseconds: 595_000);
        CampRolesTests.NoUpgrades(session: session);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            SeedFrame(root: root, id: RightWall);
            Upgrade(root: root);
            foreach ((string id, long x, string target) in Crew.Select(selector: id => (id, 25_000L, RightWall))
                    .Concat(second: Idlers.Select(selector: id => (id, -2_000L, RunCampSites.MainId))))
            {
                CampOrderTests.Work(root: root, survivor: id, position: x, target: target);
            }
        });
        while (CampSafetyTests.Root(session: session).ElapsedMilliseconds < 600_000)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        CampSafetyTests.ExpectInterruptions(session: session, kind: "InterruptedNightfall", at: 600_000,
                subjects: Crew);
        foreach (string id in Idlers)
        {
            Decision(session: session, id: id).ShouldBe(expected: (CampActivityKind.Sheltering,
                    RunCampSites.MainId));
        }

        decimal exterior = Order(session: session, id: RightWall).WorkDone;
        decimal interior = Order(session: session, id: RunCampSites.MainId).WorkDone;
        int steps = 0;
        while (!CampSafetyTests.Root(session: session).Camp.People.Intents.IsEmpty)
        {
            session.Step(elapsedMilliseconds: 1000);
            (++steps).ShouldBeLessThanOrEqualTo(expected: 20);
        }

        CampSafetyTests.StepTo(session: session, elapsed: 899_000);
        while (CampSafetyTests.Root(session: session).ElapsedMilliseconds < 900_000)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        foreach (string id in (string[])[.. Crew, .. Idlers])
        {
            Decision(session: session, id: id).ShouldBe(expected: (CampActivityKind.Idle, null));
        }

        session.Step(elapsedMilliseconds: 1000);
        foreach (string id in Crew)
        {
            Decision(session: session, id: id).ShouldBe(expected: (CampActivityKind.Building, RunCampSites.MainId));
        }

        foreach (string id in Idlers)
        {
            Decision(session: session, id: id).ShouldBe(expected: (CampActivityKind.Building, RightWall));
        }

        Order(session: session, id: RightWall).WorkDone.ShouldBe(expected: exterior);
        Order(session: session, id: RunCampSites.MainId).WorkDone.ShouldBe(expected: interior);
    }

    /// <summary>Starts a bought-frame camp with its crew three Steps into the walk to left.wall.1.</summary>
    private static FoundationSession Walking()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session);
        CampSafetyTests.Seed(session: session, edit: root => SeedFrame(root: root, id: Wall));
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        return session;
    }

    /// <summary>
    /// A job change at the main building frees survivor-03's claim on a staffed main Upgrade in the same commit:
    /// survivor-05 takes it in the next decision. Survivor-03 puts its hammer into the stash and then gathers, and the
    /// order keeps its terms with no new order.
    /// </summary>
    private static void Reassign()
    {
        FoundationSession session = Upgrading();
        SiteOrder order = Order(session: session, id: RunCampSites.MainId);
        CampRecruitTests.Place(session: session, id: CampSafetyTests.Owner, position: 0);
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        RunPublication changed = CampSafetyTests.Root(session: session);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: "survivor-03", role: "gatherer",
                price: 8, controller: CampSafetyTests.Control())
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Decision(session: session, id: "survivor-03").ShouldBe(expected: (CampActivityKind.Idle, null),
                customMessage: "the claim is free in the commit of the change");
        string hammer = CampCrew.Hammer(definitions: session.Definitions);
        int hammers = RunStash.StashQuantity(inventory: session.Inventory, definitionId: hammer);
        session.Step(elapsedMilliseconds: 1000);
        RunStash.StashQuantity(inventory: session.Inventory, definitionId: hammer).ShouldBe(expected: hammers + 1);
        Decision(session: session, id: "survivor-05").ShouldBe(expected: (CampActivityKind.Building,
                RunCampSites.MainId));
        Record(session: session, id: "survivor-03").ShouldBe(expected: ("Idle", null, 0,
                Position(session: session, id: "survivor-03")));
        Order(session: session, id: RunCampSites.MainId).Contributors.Contains(item: "survivor-03",
                equalityComparer: StringComparer.Ordinal).ShouldBeFalse();
        bool gathering = false;
        for (int step = 0; step < 8; step++)
        {
            Kept(order: Order(session: session, id: RunCampSites.MainId), terms: order);
            order = Order(session: session, id: RunCampSites.MainId);
            session.Step(elapsedMilliseconds: 1000);
            gathering |= Decision(session: session, id: "survivor-03").kind == CampActivityKind.Gathering;
        }

        gathering.ShouldBeTrue();
        CampRecruitTests.NewEvents(before: changed, after: CampSafetyTests.Root(session: session))
                .ShouldNotContain(expected: (CampEventKind.OrderAccepted, RunCampSites.MainId));
    }

    /// <summary>
    /// A clearing worker killed between Steps by a hostile archer 13 u away loses its record and claim; the order
    /// keeps its terms and work, and the idle fourth worker takes the slot and resumes it with no new order or payment.
    /// </summary>
    private static void Shot()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Clearing(root: root, id: RightClearing)["Order"] = ClearingOrder(ordinal: 1);
            ImmutableArray<(string id, long x)> crew = [(Worker, 50_000), ("survivor-03", 44_000),
                ("survivor-04", 44_500)];
            foreach ((string id, long x) in crew)
            {
                CampOrderTests.Work(root: root, survivor: id, position: x, target: RightClearing,
                        kind: CampActivityKind.Clearing);
            }

            CampCrew.Hire(root: root, ids: "survivor-05");
            Move(root: root, ids: ["survivor-05"], x: 30_000);
            Assign(root: root, role: "gatherer", ids: ["survivor-06"]);
        });
        session.Step(elapsedMilliseconds: 1000);
        SiteOrder order = Cleared(session: session);
        order.Contributors.ShouldBe(expected: [.. Crew]);
        RunPublication before = CampSafetyTests.Root(session: session);
        session.TryUpdateVitals(survivorId: Worker, health: 22, stamina: 100).ShouldBeTrue();
        CampOrderTests.Shoot(session: session, from: 63_000, at: 50_000);
        session.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: Worker).Health
                .ShouldBeLessThanOrEqualTo(expected: 0);
        CampSafetyTests.Root(session: session).Camp.People.ActivityOf(survivorId: Worker).ShouldBeNull();
        Kept(order: Cleared(session: session), terms: order);
        Decision(session: session, id: "survivor-05").ShouldBe(expected: (CampActivityKind.Clearing,
                RightClearing));
        int steps = 0;
        while (!Cleared(session: session).Contributors.Contains(item: "survivor-05",
                equalityComparer: StringComparer.Ordinal))
        {
            order = Cleared(session: session);
            session.Step(elapsedMilliseconds: 1000);
            Kept(order: Cleared(session: session), terms: order);
            (++steps).ShouldBeLessThanOrEqualTo(expected: 8);
        }

        CampRecruitTests.NewEvents(before: before, after: CampSafetyTests.Root(session: session))
                .ShouldBeEmpty();
    }

    /// <summary>Reads the right.clearing.1 order.</summary>
    private static SiteOrder Cleared(FoundationSession session)
    {
        return RunCampTerritory.Find(state: CampSafetyTests.Root(session: session).Camp.Territory,
                id: RightClearing).ShouldNotBeNull().Order.ShouldNotBeNull();
    }

    /// <summary>
    /// Races a Respawn request that leases a main-upgrade builder against a Step, in the given task start order: the
    /// leased survivor never counts after its lease, the next idle worker takes its slot, and the order keeps
    /// one acceptance, no new payment and a work total that never decreases. The stash has no better clothes, for
    /// which the next worker would stop first.
    /// </summary>
    private static async Task Lease(bool stepFirst)
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampRolesTests.NoUpgrades(session: session);
        CampRecruitTests.Place(session: session, id: CampSafetyTests.Owner, position: -60_000);
        CampRecruitTests.Kill(session: session);
        session.Step(elapsedMilliseconds: 1000);
        SuccessionView view = session.ReadSuccession(bindingId: "local").ShouldNotBeNull();
        string leased = Drawn(session: session);
        ImmutableArray<string> builders = [leased, .. session.Population.Candidates().Select(selector: row => row.Id)
                .Where(predicate: id => !Same(left: id, right: leased)).Take(count: 2)];
        string next = session.Population.Candidates().Select(selector: row => row.Id)
                .First(predicate: id => !builders.Contains(item: id, equalityComparer: StringComparer.Ordinal));
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Upgrade(root: root);
            CampCrew.Hire(root: root, ids: next);
            foreach (string id in builders)
            {
                CampOrderTests.Work(root: root, survivor: id, position: -2_000, target: RunCampSites.MainId);
            }
        });
        session.Step(elapsedMilliseconds: 1000);
        SiteOrder order = Order(session: session, id: RunCampSites.MainId);
        order.Contributors.Length.ShouldBe(expected: 3);
        RunPublication before = CampSafetyTests.Root(session: session);
        var request = new SuccessionRequest(sessionId: session.Snapshot.SessionId, bindingId: "local",
                deathGeneration: view.DeathGeneration.GetValueOrDefault(), sequence: 1);
        Task<ImmutableArray<SuccessionOutcome>> respawn;
        Task step;
        if (stepFirst)
        {
            step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                    cancellationToken: TestContext.Current.CancellationToken);
            respawn = Task.Run(function: () => session.RequestRespawns(requests: [request]),
                    cancellationToken: TestContext.Current.CancellationToken);
        }
        else
        {
            respawn = Task.Run(function: () => session.RequestRespawns(requests: [request]),
                    cancellationToken: TestContext.Current.CancellationToken);
            step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                    cancellationToken: TestContext.Current.CancellationToken);
        }

        await Task.WhenAll(step, respawn);
        (await respawn).Single().View.ShouldNotBeNull().SurvivorId.ShouldBe(expected: leased);
        Kept(order: Order(session: session, id: RunCampSites.MainId), terms: order);
        order = Order(session: session, id: RunCampSites.MainId);
        session.Step(elapsedMilliseconds: 1000);
        Kept(order: Order(session: session, id: RunCampSites.MainId), terms: order);
        Order(session: session, id: RunCampSites.MainId).Contributors.Contains(item: leased,
                equalityComparer: StringComparer.Ordinal).ShouldBeFalse();
        Decision(session: session, id: next).ShouldBe(expected: (CampActivityKind.Building,
                RunCampSites.MainId));
        CampRecruitTests.NewEvents(before: before, after: CampSafetyTests.Root(session: session))
                .ShouldBeEmpty();
    }

    /// <summary>Runs the camp policy's decisions over the current root for 1 000 ms without committing.</summary>
    private static CampBundle Policy(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        long now = root.ElapsedMilliseconds;
        return RunCampPolicy.Decide(candidate: RunCampPolicy.Of(root: root), interval: new CampInterval(
                previous: now, now: checked(now + 1000), definitions: root.Definitions));
    }

    /// <summary>Predicts the survivor the next Respawn draw assigns (the SurvivorsSuccessionTests pattern).</summary>
    private static string Drawn(FoundationSession session)
    {
        ImmutableArray<RunSurvivor> candidates = session.Population.Candidates();
        SuccessionState state = session.UnderInventoryAuthority(action: current => current?.Succession)
                .ShouldNotBeNull();
        var random = new ReplayRandom(seed: state.Seed, runtimeContract: ReplayRandom.PinnedRuntimeContract,
                drawPosition: state.DrawPosition);
        return candidates[(int)(random.Draw() % candidates.Length)].Id;
    }
}

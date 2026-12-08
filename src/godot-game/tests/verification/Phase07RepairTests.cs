using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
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
/// Proves flat-fee repairs to full health: one priced camp-repair command, worker repair at the configured health
/// per worker-second, closure once at full health, and blocked requests that charge nothing. Holds the structure
/// seeding and purchase helpers that the upgrade and rebuild tests reuse.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07RepairTests
{
    /// <summary>A damaged wall bought for one fee is repaired by a worker to full health and closes once.</summary>
    [Fact]
    public void RepairTracer_DamagedWall_RepairsToFullOnce()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -25_000);
        Completed(session: session, id: Wall, tier: 1, health: 150);
        _ = Phase07RecruitTests.Fund(session: session, amount: 10);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        Rows(session: session, kind: Kind).Single(predicate: row => Phase07OrderTests.Same(left: row.TargetId,
                right: Wall)).ShouldBe(expected: new RunCampActions.Eligibility(kind: Kind, targetId: Wall, price: 10,
                        status: RunCamp.Status.Accepted));
        (string status, bool replayed, long revision) = Dispatch(session: session, sequence: 1, kind: Kind,
                request: Phase07OrderTests.Request(site: Wall, price: 10));
        (status, replayed, revision).ShouldBe(expected: ("Accepted", false, before.Snapshot.Revision + 1));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: Wall).Order.ShouldNotBeNull())
                .ShouldBe(expected: (RunCampSites.OrderKind.Repair, 1, 10, (decimal?)null, 0m, string.Empty,
                        before.ElapsedMilliseconds));
        Phase07RecruitTests.NewEvents(before: before, after: Phase07OrderTests.Root(session: session)).ShouldBe(
                expected: [(RunCamp.EventKind.OrderAccepted, Wall),
                    (RunCamp.EventKind.Payment, Phase06MeleeTests.Owner)]);
        Line(session: session, id: Wall).ShouldBe(expected: ("Completed", 1, 150m, (decimal?)250m, "Repair", (int?)1,
                (decimal?)null, 0));
        Worker(session: session, survivorId: "survivor-02", kind: RunCampPeople.ActivityKind.Repairing, targetId: Wall,
                x: -25_000);
        List<RunCamp.Event> seen = [.. Phase07OrderTests.Events(session: session)];
        Run(session: session, steps: 1, seen: seen);
        Health(session: session, id: Wall).ShouldBe(expected: 160m);
        Phase07OrderTests.Structure(session: session, id: Wall).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 1m);
        Line(session: session, id: Wall).workers.ShouldBe(expected: 1);
        string terms = Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: Wall).Order
                .ShouldNotBeNull()).ToString();
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: Wall).Order.ShouldNotBeNull())
                .ToString().ShouldBe(expected: terms);
        Health(session: session, id: Wall).ShouldBe(expected: 160m);
        Run(session: session, steps: 8, seen: seen);
        (Health(session: session, id: Wall), Phase07OrderTests.Structure(session: session, id: Wall).Order is null)
                .ShouldBe(expected: (240m, false));
        Run(session: session, steps: 1, seen: seen);
        Health(session: session, id: Wall).ShouldBe(expected: 250m);
        RunCampSites.Structure closed = Phase07OrderTests.Structure(session: session, id: Wall);
        (closed.Order, closed.CompletedTier, closed.LastCompletedTier).ShouldBe(expected: (null, 1, 1));
        Line(session: session, id: Wall).ShouldBe(expected: ("Completed", 1, 250m, (decimal?)250m, null, (int?)null,
                (decimal?)null, 0));
        Run(session: session, steps: 2, seen: seen);
        Health(session: session, id: Wall).ShouldBe(expected: 250m);
        Phase07OrderTests.Structure(session: session, id: Wall).ShouldBe(expected: closed);
        Count(seen: seen, kind: RunCamp.EventKind.OrderCompleted, subject: Wall).ShouldBe(expected: 1);
        seen.Count(predicate: item => item.Kind == RunCamp.EventKind.Payment).ShouldBe(expected: 1);
    }

    /// <summary>Every blocked camp-repair returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Repair_BlockedRequests_RejectWithoutCharge()
    {
        Refused(session: Damaged(contactX: -25_000 + 3_001), kind: Kind, site: Wall, price: 10,
                expected: RunCamp.Status.OutOfReach);
        FoundationSession ordered = Damaged(contactX: -25_000);
        _ = Phase07RecruitTests.Fund(session: ordered, amount: 20);
        Buy(session: ordered, sequence: 1, kind: Kind, site: Wall, price: 10).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
        Refused(session: ordered, kind: Kind, site: Wall, price: 10, expected: RunCamp.Status.OrderInProgress,
                sequence: 2);
        FoundationSession upgrading = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07RecruitTests.MainTier(session: upgrading, tier: 2);
        Seat(session: upgrading, id: Wall, tier: 1, last: 1, order: Phase07OrderTests.OrderJson(
                kind: RunCampSites.OrderKind.Upgrade, tier: 2, paid: 60, total: 35, done: 0), body: Body(id: Wall,
                        x: -25_000, completed: true, living: true, health: 150, maximum: 250));
        Refused(session: upgrading, kind: Kind, site: Wall, price: 10, expected: RunCamp.Status.OrderInProgress);
        foreach ((FoundationSession session, string site) in Ineligible())
        {
            Refused(session: session, kind: Kind, site: site, price: 10, expected: RunCamp.Status.NotEligible);
        }

        FoundationSession destroyed = Phase07OrderTests.Plain(contactX: -25_000);
        Destroyed(session: destroyed, id: Wall, lastTier: 1);
        Refused(session: destroyed, kind: Kind, site: Wall, price: 10, expected: RunCamp.Status.Destroyed);
        FoundationSession full = Phase07OrderTests.Plain(contactX: -25_000);
        Completed(session: full, id: Wall, tier: 1);
        Refused(session: full, kind: Kind, site: Wall, price: 10, expected: RunCamp.Status.FullHealth);
        foreach (int price in new[] { 9, 11, 40 })
        {
            Refused(session: Damaged(contactX: -25_000), kind: Kind, site: Wall, price: price,
                    expected: RunCamp.Status.StaleQuote);
        }

        Refused(session: Damaged(contactX: -25_000), kind: Kind, site: Wall, price: 10,
                expected: RunCamp.Status.InsufficientMoney, money: 9);
        Malformed(session: Damaged(contactX: -25_000), kind: Kind, price: 10);
    }

    /// <summary>One camp-repair row per completed living structure mirrors the handler status and fee.</summary>
    [Fact]
    public void RepairEligibility_CompletedStructures_MirrorHandlerStatus()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -23_000);
        Completed(session: session, id: Wall, tier: 1, health: 150);
        Completed(session: session, id: "left.tower.1", tier: 1);
        Completed(session: session, id: "right.wall.1", tier: 1, health: 10);
        Completed(session: session, id: RunCampSites.MainId, tier: 1, health: 300);
        Seat(session: session, id: "left.wall.2", tier: 0, last: 0, order: null, body: null);
        _ = Phase07RecruitTests.Fund(session: session, amount: 25);
        RunCampActions.Eligibility[] rows = Rows(session: session, kind: Kind);
        rows.Select(selector: row => (row.TargetId, row.Price, row.Status)).ShouldBe(expected:
        [
            ("left.tower.1", (int?)20, RunCamp.Status.FullHealth), (Wall, 10, RunCamp.Status.Accepted),
            (RunCampSites.MainId, 50, RunCamp.Status.OutOfReach), ("right.wall.1", 10, RunCamp.Status.OutOfReach),
        ]);
        Mirror(session: session, kind: Kind, rows: rows);
        Rows(session: session, kind: Kind).Single(predicate: row => Phase07OrderTests.Same(left: row.TargetId,
                right: Wall)).Status.ShouldBe(expected: RunCamp.Status.OrderInProgress);
        FoundationSession authored = Phase07OrderTests.Authored(contactX: 0);
        Rows(session: authored, kind: Kind).ShouldBe(expected:
                [new RunCampActions.Eligibility(kind: Kind, targetId: RunCampSites.MainId, price: 50,
                        status: RunCamp.Status.FullHealth)]);
        Rows(session: Phase07OrderTests.Plain(), kind: Kind).ShouldBeEmpty();
        RunCampActions.Eligibility[] all = [.. RunCampActions.Eligibilities(root: Phase07OrderTests.Root(
                session: session), actor: Phase06MeleeTests.Survivor(session: session))];
        all.Select(selector: row => (row.Kind, row.TargetId)).Distinct().Count().ShouldBe(expected: all.Length);
    }

    /// <summary>
    /// E128: every tier's fee is max(1, ceil(0.5 x full valuation)) whatever the missing health; exact money buys it,
    /// every boundary refusal charges nothing, and accrual reaching the maximum closes once without overshoot.
    /// </summary>
    [Fact]
    public void Phase07_E128_RepairFeesAreFlatAndBounded()
    {
        RunCampDefinitions.StructureSettings settings = RunDefinitions.Default.Camp.Structures;
        foreach ((string id, long x, int tier, int fee) in Fees)
        {
            RunCampDefinitions.StructureTier rule = RunCampSites.TierOf(definitions: RunDefinitions.Default,
                    kind: KindOf(id: id), tier: tier);
            rule.RepairFee.ShouldBe(expected: fee, customMessage: id);
            rule.RepairFee.ShouldBe(expected: Math.Max(val1: settings.MinimumRepairFee,
                    val2: (int)Math.Ceiling(d: settings.RepairFraction * rule.FullValuation)), customMessage: id);
            foreach (decimal health in new[] { rule.MaximumHealth - 0.001m, 0.001m })
            {
                FoundationSession session = Hurt(id: id, x: x, tier: tier, health: health);
                Purse(session: session, amount: fee);
                Buy(session: session, sequence: 1, kind: Kind, site: id, price: fee).ShouldBe(
                        expected: (RunCamp.Status.Accepted, false), customMessage: id);
                Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0, customMessage: id);
                Phase07OrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull().Paid
                        .ShouldBe(expected: fee, customMessage: id);
            }

            Refused(session: Hurt(id: id, x: x, tier: tier, health: 1), kind: Kind, site: id, price: fee,
                    expected: RunCamp.Status.InsufficientMoney, money: fee - 1);
            foreach (int stale in new[] { fee - 1, fee + 1 })
            {
                Refused(session: Hurt(id: id, x: x, tier: tier, health: 1), kind: Kind, site: id, price: stale,
                        expected: RunCamp.Status.StaleQuote);
            }

            Refused(session: Hurt(id: id, x: x, tier: tier, health: rule.MaximumHealth), kind: Kind, site: id,
                    price: fee, expected: RunCamp.Status.FullHealth);
        }

        FoundationSession destroyed = Phase07OrderTests.Plain(contactX: 22_500);
        Destroyed(session: destroyed, id: RightWall, lastTier: 1);
        Refused(session: destroyed, kind: Kind, site: RightWall, price: 10, expected: RunCamp.Status.Destroyed);
        FoundationSession frame = Phase07OrderTests.Plain(contactX: 22_500);
        Phase07OrderTests.Seed(session: frame, edit: root => Phase07OrderTests.Frame(root: root, id: RightWall,
                x: 25_000, health: 62.5m, maximum: 250, done: 0));
        Refused(session: frame, kind: Kind, site: RightWall, price: 10, expected: RunCamp.Status.OrderInProgress);
        FoundationSession closing = Paid(health: 245);
        Worker(session: closing, survivorId: "survivor-02", kind: RunCampPeople.ActivityKind.Repairing,
                targetId: RightWall, x: 22_500);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: closing);
        closing.Step(elapsedMilliseconds: 1000);
        Health(session: closing, id: RightWall).ShouldBe(expected: 250m);
        Phase07OrderTests.Structure(session: closing, id: RightWall).Order.ShouldBeNull();
        Phase07RecruitTests.NewEvents(before: before, after: Phase07OrderTests.Root(session: closing)).Count(
                predicate: item => item.kind == RunCamp.EventKind.OrderCompleted).ShouldBe(expected: 1);
    }

    /// <summary>
    /// E129: repair restores exactly 10 health per counted worker-second, capped at three workers and at the
    /// maximum; exterior repair stops at nightfall while the interior main keeps working, and new damage is covered.
    /// </summary>
    [Fact]
    public void Phase07_E129_RepairRestoresExactHealth()
    {
        FoundationSession one = Paid(health: 100);
        Worker(session: one, survivorId: "survivor-02", kind: RunCampPeople.ActivityKind.Repairing,
                targetId: RightWall, x: 22_500);
        for (int step = 0; step < 7; step++)
        {
            one.Step(elapsedMilliseconds: 333);
        }

        Health(session: one, id: RightWall).ShouldBe(expected: 123.31m);
        Phase07OrderTests.Structure(session: one, id: RightWall).Order.ShouldNotBeNull().WorkDone
                .ShouldBe(expected: 2.331m);
        foreach (bool fourth in new[] { false, true })
        {
            FoundationSession crew = Paid(health: 100);
            Crew(session: crew, kind: RunCampPeople.ActivityKind.Repairing, targetId: RightWall, x: 22_500);
            if (fourth)
            {
                Worker(session: crew, survivorId: "survivor-05", kind: RunCampPeople.ActivityKind.Repairing,
                        targetId: RightWall, x: 22_500);
            }

            crew.Step(elapsedMilliseconds: 250);
            Health(session: crew, id: RightWall).ShouldBe(expected: 107.5m);
            Line(session: crew, id: RightWall).workers.ShouldBe(expected: 3);
        }

        FoundationSession last = Paid(health: 249.5m);
        Worker(session: last, survivorId: "survivor-02", kind: RunCampPeople.ActivityKind.Repairing,
                targetId: RightWall, x: 22_500);
        last.Step(elapsedMilliseconds: 1000);
        Health(session: last, id: RightWall).ShouldBe(expected: 250m);
        Phase07OrderTests.Structure(session: last, id: RightWall).Order.ShouldBeNull();
        Night();
        Covered();
    }

    /// <summary>
    /// E130: a repeated purchase replays with no second fee; a new sequence during the order is refused even after
    /// more damage; a mid-repair round trip changes nothing; after closure new damage needs a new paid purchase.
    /// </summary>
    [Fact]
    public void Phase07_E130_RepairsChargeOncePerPurchase()
    {
        FoundationSession session = Paid(health: 150);
        FoundationSession.RunPublication committed = Phase07OrderTests.Root(session: session);
        Buy(session: session, sequence: 1, kind: Kind, site: RightWall, price: 10).ShouldBe(
                expected: (RunCamp.Status.Accepted, true));
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: committed);
        Archer(session: session, id: "archer", x: 35_000, arrows: 2);
        Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        Health(session: session, id: RightWall).ShouldBe(expected: 128m);
        Refused(session: session, kind: Kind, site: RightWall, price: 10, expected: RunCamp.Status.OrderInProgress,
                sequence: 2);
        string terms = Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall)
                .Order.ShouldNotBeNull()).ToString();
        long carried = Phase07PaymentTests.Carried(session: session);
        int events = Phase07OrderTests.Events(session: session).Length;
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall).Order
                .ShouldNotBeNull()).ToString().ShouldBe(expected: terms);
        (Health(session: session, id: RightWall), Phase07PaymentTests.Carried(session: session),
                Phase07OrderTests.Events(session: session).Length).ShouldBe(expected: (128m, carried, events));
        List<RunCamp.Event> seen = [.. Phase07OrderTests.Events(session: session)];
        Worker(session: session, survivorId: "survivor-02", kind: RunCampPeople.ActivityKind.Repairing,
                targetId: RightWall, x: 22_500);
        Run(session: session, steps: 15, seen: seen);
        Health(session: session, id: RightWall).ShouldBe(expected: 250m);
        Count(seen: seen, kind: RunCamp.EventKind.OrderCompleted, subject: RightWall).ShouldBe(expected: 1);
        Fire(session: session, id: "archer", sequence: 2, at: 25_000);
        Run(session: session, steps: 1, seen: seen);
        Health(session: session, id: RightWall).ShouldBe(expected: 228m);
        Phase07OrderTests.Structure(session: session, id: RightWall).Order.ShouldBeNull();
        Buy(session: session, sequence: 3, kind: Kind, site: RightWall, price: 10).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: carried - 10);
        Phase07OrderTests.Events(session: session).Count(predicate: item => item.Kind == RunCamp.EventKind.Payment
                && item.At == Phase07OrderTests.Root(session: session).ElapsedMilliseconds).ShouldBe(expected: 1);
    }

    /// <summary>
    /// E131: concurrent host and guest repairs commit one order and one fee; a repair racing the destroying arrow
    /// either commits and ends without refund or returns Destroyed without charge, never repairing the dead row.
    /// </summary>
    [Fact]
    public async Task Phase07_E131_ConcurrentRepairsCommitOneOrder()
    {
        FoundationSession session = Hurt(id: RightWall, x: 25_000, tier: 1, health: 150);
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        Purse(session: session, amount: 10);
        Purse(session: session, amount: 10, owner: guestId);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        (RunCamp.Status, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Buy(session: session, sequence: 1, kind: Kind, site: RightWall, price: 10)),
                Task.Run(function: () => Buy(session: session, sequence: 1, kind: Kind, site: RightWall, price: 10,
                        controller: guest)));
        results.Count(predicate: result => result == (RunCamp.Status.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (RunCamp.Status.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == RunCamp.Status.Accepted ? Phase06MeleeTests.Owner : guestId;
        string loser = Phase07OrderTests.Same(left: winner, right: guestId) ? Phase06MeleeTests.Owner : guestId;
        Phase07RecruitTests.NewEvents(before: before, after: Phase07OrderTests.Root(session: session)).ShouldBe(
                expected: [(RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.Payment, winner)]);
        (Phase07PaymentTests.Carried(session: session, survivorId: winner),
                Phase07PaymentTests.Carried(session: session, survivorId: loser)).ShouldBe(expected: (0L, 10L));
        Phase07OrderTests.Structure(session: session, id: RightWall).Order.ShouldNotBeNull().Kind
                .ShouldBe(expected: RunCampSites.OrderKind.Repair);
        await Race();
    }

    /// <summary>
    /// E167: a paid repair without a counted worker keeps its order, payment and health; the buyer's death and a
    /// guest buyer's disconnection keep it without another charge, and a later worker closes it once.
    /// </summary>
    [Fact]
    public void Phase07_E167_PaidRepairsWaitWithoutWorkers()
    {
        long at = Phase07OrderTests.Relative(session: Phase07OrderTests.Plain(contactX: 22_500), x: 22_500);
        Idle(seed: null);
        Idle(seed: root =>
        {
            Phase07OrderTests.Work(root: root, survivor: "survivor-02", position: at, target: RightWall, kind: Repair);
            Phase07SafetyTests.Survivor(root: root, id: "survivor-02")["Role"] = "gatherer";
        });
        Idle(seed: root => Phase07OrderTests.Work(root: root, survivor: Phase06MeleeTests.Owner, position: at,
                target: RightWall, kind: Repair));
        Idle(seed: root => Phase07OrderTests.Work(root: root, survivor: "survivor-02", position: at - 501,
                target: RightWall, kind: Repair));
        Idle(seed: root => Phase07OrderTests.Work(root: root, survivor: "survivor-02", position: at,
                target: RightWall, reason: RunCampPeople.Interruption.Danger, kind: Repair));
        Idle(seed: root => Phase07OrderTests.Work(root: root, survivor: "survivor-02", position: at,
                target: RightWall, kind: Repair), threat: 11_500);
        FoundationSession dead = Paid(health: 150);
        List<RunCamp.Event> seen = [.. Phase07OrderTests.Events(session: dead)];
        Phase07RecruitTests.Place(session: dead, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: dead, x: 0));
        dead.TryUpdateVitals(survivorId: Phase06MeleeTests.Owner, health: 22, stamina: 100).ShouldBeTrue();
        Archer(session: dead, id: "archer", x: 10_000);
        Fire(session: dead, id: "archer", sequence: 1, at: 0);
        Run(session: dead, steps: 1, seen: seen);
        Phase06MeleeTests.Survivor(session: dead).Health.ShouldBe(expected: 0);
        Waits(session: dead, seen: seen);
        FoundationSession gone = Hurt(id: RightWall, x: 25_000, tier: 1, health: 150);
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: gone);
        string guestId = gone.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        Purse(session: gone, amount: 10, owner: guestId);
        Buy(session: gone, sequence: 1, kind: Kind, site: RightWall, price: 10, controller: guest).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
        List<RunCamp.Event> left = [.. Phase07OrderTests.Events(session: gone)];
        gone.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        Waits(session: gone, seen: left);
    }

    /// <summary>
    /// A destroyed main building ends its upgrade without completion or revival: it keeps its dead row and last
    /// tier, refuses repair, upgrade and rebuild without charge, accrues nothing and has no eligibility row.
    /// </summary>
    [Fact]
    public void MainDestruction_UpgradingMain_EndsWorkWithoutRevival()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -3_000);
        Seat(session: session, id: RunCampSites.MainId, tier: 2, last: 2, order: Phase07OrderTests.OrderJson(
                kind: RunCampSites.OrderKind.Upgrade, tier: 3, paid: 500, total: 150, done: 149.5m),
                body: Body(id: RunCampSites.MainId, x: 0, completed: true, living: true, health: 22, maximum: 1400));
        Worker(session: session, survivorId: "survivor-02", kind: RunCampPeople.ActivityKind.Building,
                targetId: RunCampSites.MainId, x: -3_000);
        Archer(session: session, id: "archer", x: 10_000);
        Fire(session: session, id: "archer", sequence: 1, at: 0);
        session.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.OrderEvents(session: session).ShouldBe(expected:
                [(RunCamp.EventKind.OrderEnded, RunCampSites.MainId)]);
        RunCampSites.Structure main = Phase07OrderTests.Structure(session: session, id: RunCampSites.MainId);
        (main.CompletedTier, main.LastCompletedTier, main.Order).ShouldBe(expected: (0, 2, null));
        RunWorld.Defense body = Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull();
        (body.Living, body.Health).ShouldBe(expected: (false, 0m));
        Line(session: session, id: RunCampSites.MainId).ShouldBe(expected: ("Destroyed", 2, 0m, (decimal?)1400m, null,
                (int?)null, (decimal?)null, 0));
        Refused(session: session, kind: Kind, site: RunCampSites.MainId, price: 150,
                expected: RunCamp.Status.Destroyed);
        Refused(session: session, kind: "camp-upgrade", site: RunCampSites.MainId, price: 500,
                expected: RunCamp.Status.Destroyed, sequence: 2);
        Refused(session: session, kind: "camp-rebuild", site: RunCampSites.MainId, price: 0,
                expected: RunCamp.Status.NotEligible, sequence: 3);
        Worker(session: session, survivorId: "survivor-03", kind: Repair, targetId: RunCampSites.MainId, x: -3_000);
        string kept = Phase07OrderTests.Others(session: session, except: string.Empty);
        for (int step = 0; step < 2; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Phase07OrderTests.Others(session: session, except: string.Empty).ShouldBe(expected: kept);
        Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldBe(expected: body);
        RunCampActions.Eligibilities(root: Phase07OrderTests.Root(session: session),
                actor: Phase06MeleeTests.Survivor(session: session)).Where(predicate: row => Phase07OrderTests.Same(
                        left: row.TargetId, right: RunCampSites.MainId)).ShouldBeEmpty();
    }

    internal const string Wall = "left.wall.1";

    /// <summary>
    /// Seeds a completed structure at its DT-09 (or main-building) point: the record at the tier with no order and a
    /// living, completed Defense with the health (default the maximum) and the maximum (default the tier maximum).
    /// </summary>
    internal static void Completed(FoundationSession session, string id, int tier, decimal? health = null,
            decimal? maximum = null)
    {
        (RunCampSites.SiteKind kind, long x) = Locate(session: session, id: id);
        decimal full = maximum ?? RunCampSites.TierOf(definitions: session.Definitions, kind: kind, tier: tier)
                .MaximumHealth;
        Seat(session: session, id: id, tier: tier, last: tier, order: null, body: Body(id: id, x: x, completed: true,
                living: true, health: health ?? full, maximum: full));
    }

    /// <summary>Seeds a destroyed structure: completed tier 0, the last completed tier and a dead Defense.</summary>
    internal static void Destroyed(FoundationSession session, string id, int lastTier)
    {
        (RunCampSites.SiteKind kind, long x) = Locate(session: session, id: id);
        decimal maximum = RunCampSites.TierOf(definitions: session.Definitions, kind: kind, tier: lastTier)
                .MaximumHealth;
        Seat(session: session, id: id, tier: 0, last: lastTier, order: null, body: Body(id: id, x: x, completed: true,
                living: false, health: 0, maximum: maximum));
    }

    /// <summary>Seeds one structure record and its optional Defense row, replacing any rows with the same ID.</summary>
    internal static void Seat(FoundationSession session, string id, int tier, int last, string? order,
            JsonObject? body)
    {
        (RunCampSites.SiteKind kind, long x) = Locate(session: session, id: id);
        Phase07OrderTests.Seed(session: session, edit: root =>
        {
            Drop(rows: Phase07CampSeamTests.Rows(root: root, section: "Sites", name: "Structures"), id: id);
            Phase07OrderTests.Place(root: root, id: id, kind: kind, x: x, tier: tier, last: last, order: order);
            JsonArray defenses = root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray();
            Drop(rows: defenses, id: id);
            if (body is not null)
            {
                defenses.Add(item: body);
            }
        });
    }

    /// <summary>Builds one snapshot Defense row at the ground point x; a null maximum is kept as null.</summary>
    internal static JsonObject Body(string id, long x, bool completed, bool living, decimal health, decimal? maximum)
    {
        return new JsonObject
        {
            ["Id"] = id,
            ["Contact"] = new JsonObject
            {
                ["X"] = x,
                ["Y"] = 0,
            },
            ["Completed"] = completed,
            ["Living"] = living,
            ["IsWall"] = id.Contains(value: ".wall.", comparisonType: StringComparison.Ordinal),
            ["Health"] = health,
            ["Maximum"] = maximum,
        };
    }

    /// <summary>Gets the kind and ground x of a DT-09 site, or of the main building for <c>main</c>.</summary>
    internal static (RunCampSites.SiteKind kind, long x) Locate(FoundationSession session, string id)
    {
        if (Phase07OrderTests.Same(left: id, right: RunCampSites.MainId))
        {
            return (RunCampSites.SiteKind.Main, Phase07OrderTests.Root(session: session).World.MainBuilding.X);
        }

        RunCampDefinitions.Site site = RunCampSites.SiteOf(definitions: session.Definitions, id: id).ShouldNotBeNull();
        return (id.Contains(value: ".wall.", comparisonType: StringComparison.Ordinal) ? RunCampSites.SiteKind.Wall
                : RunCampSites.SiteKind.Tower, site.XSubunits);
    }

    /// <summary>Moves a survivor to the world x and gives it one activity record of the kind on the target.</summary>
    internal static void Worker(FoundationSession session, string survivorId, RunCampPeople.ActivityKind kind,
            string targetId, long x)
    {
        long position = Phase07OrderTests.Relative(session: session, x: x);
        Phase07OrderTests.Seed(session: session, edit: root => Phase07OrderTests.Work(root: root, survivor: survivorId,
                position: position, target: targetId, kind: kind));
    }

    /// <summary>
    /// Submits one priced structure command: through the local wire dispatch, or through the camp seam for a joined
    /// guest's controller.
    /// </summary>
    internal static (RunCamp.Status status, bool replayed) Buy(FoundationSession session, long sequence, string kind,
            string site, int price, RunItemActions.Controller? controller = null)
    {
        JsonElement request = Phase07OrderTests.Request(site: site, price: price);
        if (controller is { } other)
        {
            return RunCampActions.Submit(session: session, controller: other, sequence: sequence, kind: kind,
                    request: request);
        }

        (string status, bool replayed, _) = Dispatch(session: session, sequence: sequence, kind: kind,
                request: request);
        return (Enum.Parse<RunCamp.Status>(value: status), replayed);
    }

    /// <summary>Arms a hostile archer stand-in at the world x with the IT-07 bow and IT-02 arrows.</summary>
    internal static void Archer(FoundationSession session, string id, long x, int arrows = 1)
    {
        Phase07StructureTests.Archer(session: session, position: Phase07OrderTests.Relative(session: session, x: x),
                arrows: arrows, id: id);
    }

    /// <summary>Fires one arrow from the archer at the ground point x, left of the archer.</summary>
    internal static void Fire(FoundationSession session, string id, long sequence, long at)
    {
        session.AttackUncontrolled(survivorId: id, sequence: sequence, aim: new RunCombat.Aim(x: at, y: 0)).Status
                .ShouldBe(expected: RunCombat.Status.Accepted);
    }

    /// <summary>Lists the camp eligibility rows of one kind for the local actor.</summary>
    internal static RunCampActions.Eligibility[] Rows(FoundationSession session, string kind)
    {
        return [.. RunCampActions.Eligibilities(root: Phase07OrderTests.Root(session: session),
                actor: Phase06MeleeTests.Survivor(session: session)).Where(predicate: row =>
                        Phase07OrderTests.Same(left: row.Kind, right: kind))];
    }

    /// <summary>
    /// Submits each non-Accepted row's terms (a null price as 0) and expects its status with the revision unchanged,
    /// then commits each Accepted row.
    /// </summary>
    internal static void Mirror(FoundationSession session, string kind, RunCampActions.Eligibility[] rows)
    {
        long sequence = 100;
        foreach (RunCampActions.Eligibility row in rows.Where(predicate: row => row.Status != RunCamp.Status.Accepted))
        {
            long revision = session.Snapshot.Revision;
            sequence++;
            Buy(session: session, sequence: sequence, kind: kind, site: row.TargetId.ShouldNotBeNull(),
                    price: row.Price ?? 0).ShouldBe(expected: (row.Status, false), customMessage: row.TargetId);
            session.Snapshot.Revision.ShouldBe(expected: revision);
        }

        foreach (RunCampActions.Eligibility row in rows.Where(predicate: row => row.Status == RunCamp.Status.Accepted))
        {
            sequence++;
            Buy(session: session, sequence: sequence, kind: kind, site: row.TargetId.ShouldNotBeNull(),
                    price: row.Price.ShouldNotBeNull()).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        }
    }

    /// <summary>Expects a blocked purchase: its status, the same publication and the actor's money unchanged.</summary>
    internal static void Refused(FoundationSession session, string kind, string site, int price,
            RunCamp.Status expected, long sequence = 1, int money = 100)
    {
        if (Phase07PaymentTests.Carried(session: session) == 0)
        {
            Purse(session: session, amount: money);
        }

        long carried = Phase07PaymentTests.Carried(session: session);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        Buy(session: session, sequence: sequence, kind: kind, site: site, price: price).ShouldBe(
                expected: (expected, false), customMessage: site + " " + expected);
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }

    /// <summary>Expects every malformed structure request to be an invalid action that charges nothing.</summary>
    internal static void Malformed(FoundationSession session, string kind, int price)
    {
        string terms = price.ToString(provider: CultureInfo.InvariantCulture);
        string[] requests =
        [
            "{}", "{\"Site\":\"left.wall.1\",\"Price\":" + terms + ",\"Extra\":1}",
            "{\"Site\":\"left.wall.1\",\"Site\":\"left.wall.1\",\"Price\":" + terms + "}",
            "{\"Site\":\"left.wall.1\",\"Price\":\"" + terms + "\"}", "{\"Site\":\"left.wall.1\",\"Price\":10.5}",
            "{\"Site\":\" \",\"Price\":" + terms + "}",
            "{\"Site\":\"" + new string(c: 'x', count: 129) + "\",\"Price\":" + terms + "}",
        ];
        _ = Phase07RecruitTests.Fund(session: session, amount: 100);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        long sequence = 0;
        foreach (string text in requests)
        {
            sequence++;
            using var request = JsonDocument.Parse(json: text);
            RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: sequence,
                    kind: kind, request: request.RootElement).ShouldBe(expected: (RunCamp.Status.InvalidAction, false),
                            customMessage: text);
            Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        }
    }

    /// <summary>Reads the committed health of one Defense row.</summary>
    internal static decimal Health(FoundationSession session, string id)
    {
        return Phase07OrderTests.Defense(session: session, id: id).ShouldNotBeNull().Health;
    }

    /// <summary>Reads the public Sites row members that the structure care proofs compare.</summary>
    internal static (string? state, int tier, decimal? health, decimal? maximum, string? order, int? orderTier,
            decimal? total, int workers) Line(FoundationSession session, string id)
    {
        JsonElement row = Phase07OrderTests.Row(session: session, id: id);
        return (Phase07OrderTests.Text(row: row, name: "State"), row.GetProperty(propertyName: "Tier").GetInt32(),
                Number(row: row, name: "Health"), Number(row: row, name: "Maximum"),
                Phase07OrderTests.Text(row: row, name: "Order"), Whole(row: row, name: "OrderTier"),
                Number(row: row, name: "WorkTotal"), row.GetProperty(propertyName: "Workers").GetInt32());
    }

    /// <summary>Steps 1 000 ms at a time and collects every committed event.</summary>
    internal static void Run(FoundationSession session, int steps, List<RunCamp.Event> seen, long milliseconds = 1000)
    {
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: milliseconds);
            long last = seen.Count == 0 ? 0 : seen[^1].Sequence;
            seen.AddRange(collection: Phase07OrderTests.Events(session: session).Where(predicate: item =>
                    item.Sequence > last));
        }
    }

    /// <summary>Counts the collected events of one kind and subject.</summary>
    internal static int Count(IEnumerable<RunCamp.Event> seen, RunCamp.EventKind kind, string subject)
    {
        return seen.Count(predicate: item => item.Kind == kind && Phase07OrderTests.Same(left: item.Subject,
                right: subject));
    }

    /// <summary>
    /// Gives the owner carried money in stacks of at most one hundred, filling the free shirt and trouser cells.
    /// </summary>
    internal static void Purse(FoundationSession session, int amount, string owner = Phase06MeleeTests.Owner)
    {
        RunDefinitions.Item rule = session.Definitions.Items["IT-01"];
        int left = amount;
        foreach ((string slot, int x, int y) in Cells.TakeWhile(predicate: _ => left > 0))
        {
            int quantity = Math.Min(val1: left, val2: 100);
            RunInventory.Item container = session.Inventory.Equipped(survivorId: owner, slot: slot).ShouldNotBeNull();
            var item = new RunInventory.Item(id: session.Inventory.NextItemId, definitionId: rule.Id,
                    quantity: quantity, condition: rule.MaximumCondition, location: RunItemTransfer.Container(
                            definition: rule, containerId: container.Id, x: x, y: y), storageGrid: rule.Storage);
            if (session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(
                    items: inventory.Items.Add(item: item), nextItemId: checked(item.Id + 1))))
            {
                left -= quantity;
            }
        }

        left.ShouldBe(expected: 0);
    }

    /// <summary>Moves the three seeded crew NPCs to the world x with one activity record each on the target.</summary>
    internal static void Crew(FoundationSession session, RunCampPeople.ActivityKind kind, string targetId, long x,
            int count = 3)
    {
        long position = Phase07OrderTests.Relative(session: session, x: x);
        Phase07OrderTests.Seed(session: session, edit: root =>
        {
            foreach (string worker in Phase07OrderTests.Crew.Take(count: count))
            {
                Phase07OrderTests.Work(root: root, survivor: worker, position: position, target: targetId, kind: kind);
            }
        });
    }

    /// <summary>
    /// Lists sessions whose left.wall.1 (or named site) is no completed structure: an unknown site, a clearing ID, an
    /// unbuilt site, a frame without an order, a completed Defense on tier 0 and, when asked, one without a maximum.
    /// </summary>
    internal static IEnumerable<(FoundationSession session, string site)> Ineligible(bool unbounded = true)
    {
        yield return (Damaged(contactX: -25_000), "left.wall.9");
        yield return (Phase07OrderTests.Plain(contactX: -30_000), "left.clearing.1");
        FoundationSession unbuilt = Phase07OrderTests.Plain(contactX: -25_000);
        Seat(session: unbuilt, id: Wall, tier: 0, last: 0, order: null, body: null);
        yield return (unbuilt, Wall);
        FoundationSession frame = Phase07OrderTests.Plain(contactX: -25_000);
        Seat(session: frame, id: Wall, tier: 0, last: 0, order: null, body: Body(id: Wall, x: -25_000,
                completed: false, living: true, health: 62.5m, maximum: 250));
        yield return (frame, Wall);
        FoundationSession untiered = Phase07OrderTests.Plain(contactX: -25_000);
        Seat(session: untiered, id: Wall, tier: 0, last: 0, order: null, body: Body(id: Wall, x: -25_000,
                completed: true, living: true, health: 150, maximum: 250));
        yield return (untiered, Wall);
        if (unbounded)
        {
            FoundationSession open = Phase07OrderTests.Plain(contactX: -25_000);
            Seat(session: open, id: Wall, tier: 1, last: 1, order: null, body: Body(id: Wall, x: -25_000,
                    completed: true, living: true, health: 150, maximum: null));
            yield return (open, Wall);
        }
    }

    private const string Kind = "camp-repair";

    private const string RightWall = Phase07OrderTests.RightWall;

    private const RunCampPeople.ActivityKind Repair = RunCampPeople.ActivityKind.Repairing;

    /// <summary>Gets the owner's free outfit storage cells that money stacks fill in order.</summary>
    private static ImmutableArray<(string slot, int x, int y)> Cells { get; } =
    [
        ("torso-clothing", 0, 0), ("torso-clothing", 1, 0), ("legs", 0, 0), ("legs", 1, 0), ("legs", 0, 1),
        ("legs", 1, 1),
    ];

    /// <summary>Gets the nine configured repair fees with each structure's ground x (DT-10 literal table).</summary>
    private static ImmutableArray<(string id, long x, int tier, int fee)> Fees { get; } =
    [
        (RunCampSites.MainId, 0, 1, 50), (RunCampSites.MainId, 0, 2, 150), (RunCampSites.MainId, 0, 3, 400),
        (RightWall, 25_000, 1, 10), (RightWall, 25_000, 2, 40), (RightWall, 25_000, 3, 110),
        ("right.tower.1", 21_000, 1, 20), ("right.tower.1", 21_000, 2, 65), ("right.tower.1", 21_000, 3, 155),
    ];

    /// <summary>
    /// Races a repair purchase against the Step whose in-flight arrow destroys the 22-health wall while a worker
    /// stands ready, and checks the invariants of either host order.
    /// </summary>
    private static async Task Race()
    {
        FoundationSession session = Hurt(id: RightWall, x: 25_000, tier: 1, health: 22);
        Purse(session: session, amount: 10);
        Worker(session: session, survivorId: "survivor-02", kind: Repair, targetId: RightWall, x: 22_500);
        Archer(session: session, id: "archer", x: 35_000);
        Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        Task<(RunCamp.Status status, bool replayed)> buy = Task.Run(function: () => Buy(session: session,
                sequence: 1, kind: Kind, site: RightWall, price: 10));
        await Task.WhenAll(buy, Task.Run(action: () => session.Step(elapsedMilliseconds: 1000)));
        (RunCamp.Status status, bool replayed) = await buy;
        bool accepted = status == RunCamp.Status.Accepted;
        (accepted ? RunCamp.Status.Accepted : RunCamp.Status.Destroyed).ShouldBe(expected: status);
        replayed.ShouldBeFalse();
        Phase07OrderTests.OrderEvents(session: session).ShouldBe(expected: accepted
                ? [(RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.OrderEnded, RightWall)] : []);
        Phase07OrderTests.Events(session: session).Count(predicate: item => item.Kind == RunCamp.EventKind.Payment)
                .ShouldBe(expected: accepted ? 1 : 0);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: accepted ? 0 : 10);
        RunCampSites.Structure ended = Phase07OrderTests.Structure(session: session, id: RightWall);
        (ended.CompletedTier, ended.LastCompletedTier, ended.Order).ShouldBe(expected: (0, 1, null));
        RunWorld.Defense body = Phase07OrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull();
        (body.Living, body.Health).ShouldBe(expected: (false, 0m));
        string published = Phase07OrderTests.Row(session: session, id: RightWall).GetRawText();
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Row(session: session, id: RightWall).GetRawText().ShouldBe(expected: published);
    }

    /// <summary>Starts a plain session 2.5 u left of a completed structure at the tier and health.</summary>
    private static FoundationSession Hurt(string id, long x, int tier, decimal health)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: x - 2_500);
        Completed(session: session, id: id, tier: tier, health: health);
        return session;
    }

    /// <summary>Buys a repair of the tier-1 right.wall.1 at the health with exactly the 10 fee.</summary>
    private static FoundationSession Paid(decimal health)
    {
        FoundationSession session = Hurt(id: RightWall, x: 25_000, tier: 1, health: health);
        Purse(session: session, amount: 10);
        Buy(session: session, sequence: 1, kind: Kind, site: RightWall, price: 10).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
        return session;
    }

    private static RunCampSites.SiteKind KindOf(string id)
    {
        return Phase07OrderTests.Same(left: id, right: RunCampSites.MainId) ? RunCampSites.SiteKind.Main
                : id.Contains(value: ".wall.", comparisonType: StringComparison.Ordinal) ? RunCampSites.SiteKind.Wall
                        : RunCampSites.SiteKind.Tower;
    }

    /// <summary>
    /// Runs a paid right.wall.1 repair for three 1 000 ms Steps with one seeded variant and expects the order,
    /// payment, progress and health unchanged with no counted worker.
    /// </summary>
    private static void Idle(Action<JsonObject>? seed, long? threat = null)
    {
        FoundationSession session = Paid(health: 150);
        string terms = Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall)
                .Order.ShouldNotBeNull()).ToString();
        if (seed is not null)
        {
            Phase07OrderTests.Seed(session: session, edit: seed);
        }

        if (threat is { } x)
        {
            Phase07SafetyTests.Threat(session: session, id: "hostile-1",
                    x: Phase07OrderTests.Relative(session: session, x: x));
        }

        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall).Order
                .ShouldNotBeNull()).ToString().ShouldBe(expected: terms);
        Health(session: session, id: RightWall).ShouldBe(expected: 150m);
        Line(session: session, id: RightWall).workers.ShouldBe(expected: 0);
    }

    /// <summary>
    /// Expects a paid repair to wait unchanged without workers and without another payment, then a later counted
    /// worker to repair it from 150 to full health and close it once.
    /// </summary>
    private static void Waits(FoundationSession session, List<RunCamp.Event> seen)
    {
        string terms = Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall)
                .Order.ShouldNotBeNull()).ToString();
        Run(session: session, steps: 2, seen: seen);
        Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall).Order
                .ShouldNotBeNull()).ToString().ShouldBe(expected: terms);
        Health(session: session, id: RightWall).ShouldBe(expected: 150m);
        Worker(session: session, survivorId: "survivor-02", kind: Repair, targetId: RightWall, x: 22_500);
        Run(session: session, steps: 11, seen: seen);
        Health(session: session, id: RightWall).ShouldBe(expected: 250m);
        Phase07OrderTests.Structure(session: session, id: RightWall).Order.ShouldBeNull();
        Count(seen: seen, kind: RunCamp.EventKind.OrderCompleted, subject: RightWall).ShouldBe(expected: 1);
        seen.Count(predicate: item => item.Kind == RunCamp.EventKind.Payment).ShouldBe(expected: 1);
    }

    /// <summary>
    /// Steps an exterior right.tower.1 repair and an interior main repair across the nightfall instant: the tower
    /// repairs only the daylight half second and the main building the whole second.
    /// </summary>
    private static void Night()
    {
        const string Tower = "right.tower.1";
        FoundationSession session = Phase07OrderTests.Plain(contactX: 22_500);
        Seat(session: session, id: Tower, tier: 1, last: 1, order: Phase07OrderTests.OrderJson(
                kind: RunCampSites.OrderKind.Repair, tier: 1, paid: 20, total: null, done: 0),
                body: Body(id: Tower, x: 21_000, completed: true, living: true, health: 100, maximum: 300));
        Seat(session: session, id: RunCampSites.MainId, tier: 1, last: 1, order: Phase07OrderTests.OrderJson(
                kind: RunCampSites.OrderKind.Repair, tier: 1, paid: 50, total: null, done: 0),
                body: Body(id: RunCampSites.MainId, x: 0, completed: true, living: true, health: 100, maximum: 600));
        session.Step(elapsedMilliseconds: 599_500);
        (Health(session: session, id: Tower), Health(session: session, id: RunCampSites.MainId))
                .ShouldBe(expected: (100m, 100m));
        Phase07OrderTests.Borders(session: session).right.ShouldBe(expected: 12_000);
        Worker(session: session, survivorId: "survivor-02", kind: Repair, targetId: Tower, x: 18_500);
        Worker(session: session, survivorId: "survivor-03", kind: Repair, targetId: RunCampSites.MainId, x: -2_500);
        session.Step(elapsedMilliseconds: 1000);
        (Health(session: session, id: Tower), Health(session: session, id: RunCampSites.MainId))
                .ShouldBe(expected: (105m, 110m));
    }

    /// <summary>Repairs arrow damage taken during a paid order to full health for the same single fee.</summary>
    private static void Covered()
    {
        FoundationSession session = Paid(health: 200);
        List<RunCamp.Event> seen = [.. Phase07OrderTests.Events(session: session)];
        Worker(session: session, survivorId: "survivor-02", kind: Repair, targetId: RightWall, x: 22_500);
        Archer(session: session, id: "archer", x: 35_000);
        Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        Run(session: session, steps: 1, seen: seen);
        Health(session: session, id: RightWall).ShouldBe(expected: 188m);
        Run(session: session, steps: 7, seen: seen);
        Health(session: session, id: RightWall).ShouldBe(expected: 250m);
        Phase07OrderTests.Structure(session: session, id: RightWall).Order.ShouldBeNull();
        Count(seen: seen, kind: RunCamp.EventKind.OrderCompleted, subject: RightWall).ShouldBe(expected: 1);
        seen.Count(predicate: item => item.Kind == RunCamp.EventKind.Payment).ShouldBe(expected: 1);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session, long sequence,
            string kind, JsonElement request)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (Phase06MeleeTests.Owner, 1, sequence), kind: kind, request: request);
    }

    private static FoundationSession Damaged(long contactX)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: contactX);
        Completed(session: session, id: Wall, tier: 1, health: 150);
        return session;
    }

    private static void Drop(JsonArray rows, string id)
    {
        foreach (JsonNode? row in rows.Where(predicate: row => Phase07OrderTests.Same(
                left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>(), right: id)).ToArray())
        {
            _ = rows.Remove(item: row);
        }
    }

    private static decimal? Number(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        return value.ValueKind == JsonValueKind.Null ? null : value.GetDecimal();
    }

    private static int? Whole(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        return value.ValueKind == JsonValueKind.Null ? null : value.GetInt32();
    }
}

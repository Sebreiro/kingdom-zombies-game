using System.Linq;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves priced upgrades: one camp-upgrade command buys the next tier, the old tier keeps working at its actual
/// health until workers complete the order at full destination health, and destruction forfeits it without refund.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07UpgradeTests
{
    /// <summary>Every blocked camp-upgrade returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Upgrade_BlockedRequests_RejectWithoutCharge()
    {
        Phase07RepairTests.Refused(session: Ready(health: 150, contactX: 25_000 - 3_001), kind: Kind,
                site: RightWall, price: 60, expected: RunCamp.Status.OutOfReach);
        FoundationSession ordered = Ready(health: 150);
        Phase07RepairTests.Purse(session: ordered, amount: 120);
        Buy(session: ordered, sequence: 1, price: 60).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RepairTests.Refused(session: ordered, kind: Kind, site: RightWall, price: 60,
                expected: RunCamp.Status.OrderInProgress, sequence: 2);
        FoundationSession repairing = Ready(health: 150);
        Phase07RepairTests.Seat(session: repairing, id: RightWall, tier: 1, last: 1, order: Phase07OrderTests.OrderJson(
                kind: RunCampSites.OrderKind.Repair, tier: 1, paid: 10, total: null, done: 0),
                body: Phase07RepairTests.Body(id: RightWall, x: 25_000, completed: true, living: true, health: 150,
                        maximum: 250));
        Phase07RepairTests.Refused(session: repairing, kind: Kind, site: RightWall, price: 60,
                expected: RunCamp.Status.OrderInProgress);
        foreach ((FoundationSession session, string site) in Phase07RepairTests.Ineligible(unbounded: false))
        {
            Phase07RepairTests.Refused(session: session, kind: Kind, site: site, price: 60,
                    expected: RunCamp.Status.NotEligible);
        }

        FoundationSession destroyed = Ready(health: 150);
        Phase07RepairTests.Destroyed(session: destroyed, id: RightWall, lastTier: 1);
        Phase07RepairTests.Refused(session: destroyed, kind: Kind, site: RightWall, price: 60,
                expected: RunCamp.Status.Destroyed);
        Phase07RepairTests.Refused(session: Highest(), kind: Kind, site: RightWall, price: 140,
                expected: RunCamp.Status.HighestTier);
        FoundationSession low = Phase07OrderTests.Plain(contactX: 22_500);
        Phase07RecruitTests.MainTier(session: low, tier: 1);
        Phase07RepairTests.Completed(session: low, id: RightWall, tier: 2);
        Phase07RepairTests.Refused(session: low, kind: Kind, site: RightWall, price: 140,
                expected: RunCamp.Status.TierRequired);
        foreach (int price in new[] { 59, 61, 140 })
        {
            Phase07RepairTests.Refused(session: Ready(health: 150), kind: Kind, site: RightWall, price: price,
                    expected: RunCamp.Status.StaleQuote);
        }

        Phase07RepairTests.Refused(session: Ready(health: 150), kind: Kind, site: RightWall, price: 60,
                expected: RunCamp.Status.InsufficientMoney, money: 59);
        FoundationSession malformed = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07RecruitTests.MainTier(session: malformed, tier: 2);
        Phase07RepairTests.Completed(session: malformed, id: Phase07RepairTests.Wall, tier: 1, health: 150);
        Phase07RepairTests.Malformed(session: malformed, kind: Kind, price: 60);
    }

    /// <summary>One camp-upgrade row per completed living structure mirrors the handler status and price.</summary>
    [Fact]
    public void UpgradeEligibility_CompletedStructures_MirrorHandlerStatus()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -23_000);
        Phase07RepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        Phase07RepairTests.Completed(session: session, id: Phase07RepairTests.Wall, tier: 1, health: 150);
        Phase07RepairTests.Completed(session: session, id: "left.tower.1", tier: 3);
        Phase07RepairTests.Completed(session: session, id: RightWall, tier: 1);
        Phase07RepairTests.Seat(session: session, id: "left.wall.2", tier: 0, last: 0, order: null, body: null);
        Phase07RepairTests.Purse(session: session, amount: 100);
        RunCampActions.Eligibility[] rows = Phase07RepairTests.Rows(session: session, kind: Kind);
        rows.Select(selector: row => (row.TargetId, row.Price, row.Status)).ShouldBe(expected:
        [
            ("left.tower.1", (int?)null, RunCamp.Status.HighestTier), (Phase07RepairTests.Wall, 60,
                    RunCamp.Status.Accepted),
            (RunCampSites.MainId, 500, RunCamp.Status.OutOfReach), (RightWall, 60, RunCamp.Status.OutOfReach),
        ]);
        Phase07RepairTests.Mirror(session: session, kind: Kind, rows: rows);
        foreach (string kind in new[] { Kind, "camp-repair" })
        {
            Phase07RepairTests.Rows(session: session, kind: kind).Single(predicate: row => Phase07OrderTests.Same(
                    left: row.TargetId, right: Phase07RepairTests.Wall)).Status.ShouldBe(
                            expected: RunCamp.Status.OrderInProgress, customMessage: kind);
        }

        RunCampActions.Eligibility main = Phase07RepairTests.Rows(session: Phase07OrderTests.Authored(contactX: 0),
                kind: Kind).ShouldHaveSingleItem();
        (main.TargetId, main.Price, main.Status).ShouldBe(expected: (RunCampSites.MainId, (int?)200,
                RunCamp.Status.InsufficientMoney));
        Phase07RepairTests.Rows(session: Phase07OrderTests.Plain(), kind: Kind).ShouldBeEmpty();
    }

    /// <summary>Main tiers bought through camp-upgrade and completed by workers raise the fireside limit.</summary>
    [Fact]
    public void MainUpgrade_PurchasedTiers_RaiseFiresideLimits()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 0);
        Phase07RepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 1);
        Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health
                .ShouldBe(expected: 600m);
        Phase07RepairTests.Crew(session: session, kind: RunCampPeople.ActivityKind.Building,
                targetId: RunCampSites.MainId, x: 0);
        foreach ((int price, int steps, int before, int after, decimal health) in new[]
        {
            (200, 30, 8, 12, 1400m), (500, 50, 12, 16, 3200m),
        })
        {
            Phase07RepairTests.Purse(session: session, amount: price);
            Phase07RepairTests.Buy(session: session, sequence: price, kind: Kind, site: RunCampSites.MainId,
                    price: price).ShouldBe(expected: (RunCamp.Status.Accepted, false));
            Phase07OrderTests.Structure(session: session, id: RunCampSites.MainId).Order.ShouldNotBeNull().WorkTotal
                    .ShouldBe(expected: (decimal?)(steps * 3m));
            for (int step = 1; step < steps; step++)
            {
                session.Step(elapsedMilliseconds: 1000);
            }

            Limit(session: session).ShouldBe(expected: before);
            session.Step(elapsedMilliseconds: 1000);
            Limit(session: session).ShouldBe(expected: after);
            RunWorld.Defense main = Phase07OrderTests.Defense(session: session, id: RunCampSites.MainId)
                    .ShouldNotBeNull();
            (main.Health, main.Maximum).ShouldBe(expected: (health, (decimal?)health));
        }

        Phase07RecruitTests.Grow(session: session, count: 8, role: session.Definitions.InitialRole);
        RunCampPeople.Counts(root: Phase07OrderTests.Root(session: session)).Fireside.ShouldBe(expected: 15);
        _ = Phase07RecruitTests.Fund(session: session, amount: 24);
        Phase07RecruitTests.Recruit(session: session, sequence: 1000).ShouldBe(expected: (RunCamp.Status.Accepted,
                false));
        Phase07RecruitTests.Recruit(session: session, sequence: 1001).ShouldBe(
                expected: (RunCamp.Status.FiresideFull, false));
    }

    /// <summary>
    /// E124: an upgrade commits one order at the exact price, every boundary refusal charges nothing, the old tier
    /// keeps its damaged health and border during the order, and exactly the work total completes it at 900.
    /// </summary>
    [Fact]
    public void Phase07_E124_UpgradeBoundariesKeepTheOldTier()
    {
        FoundationSession session = Ready(health: 1);
        Phase07RepairTests.Purse(session: session, amount: 60);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        Phase07OrderTests.Terms(order: Order(session: session)).ShouldBe(expected: (RunCampSites.OrderKind.Upgrade, 2,
                60, (decimal?)35m, 0m, string.Empty, before.ElapsedMilliseconds));
        Phase07RecruitTests.NewEvents(before: before, after: Phase07OrderTests.Root(session: session)).ShouldBe(
                expected: [(RunCamp.EventKind.OrderAccepted, RightWall),
                    (RunCamp.EventKind.Payment, Phase06MeleeTests.Owner)]);
        Old(session: session, health: 1);
        Phase07RepairTests.Refused(session: Ready(health: 1), kind: Kind, site: RightWall, price: 60,
                expected: RunCamp.Status.InsufficientMoney, money: 59);
        foreach (int price in new[] { 59, 61 })
        {
            Phase07RepairTests.Refused(session: Ready(health: 1), kind: Kind, site: RightWall, price: price,
                    expected: RunCamp.Status.StaleQuote);
        }

        FoundationSession low = Ready(health: 1);
        Phase07RecruitTests.MainTier(session: low, tier: 1);
        Phase07RepairTests.Refused(session: low, kind: Kind, site: RightWall, price: 60,
                expected: RunCamp.Status.TierRequired);
        FoundationSession highest = Highest();
        Phase07RepairTests.Refused(session: highest, kind: Kind, site: RightWall, price: 0,
                expected: RunCamp.Status.HighestTier);
        Phase07RepairTests.Rows(session: highest, kind: Kind).Single().Price.ShouldBeNull();
        Near(session: session, done: 34.998m);
        session.Step(elapsedMilliseconds: 1);
        Order(session: session).WorkDone.ShouldBe(expected: 34.999m);
        Old(session: session, health: 1);
        session.Step(elapsedMilliseconds: 1);
        RunCampSites.Structure done = Phase07OrderTests.Structure(session: session, id: RightWall);
        (done.CompletedTier, done.LastCompletedTier, done.Order).ShouldBe(expected: (2, 2, null));
        RunWorld.Defense body = Phase07OrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull();
        (body.Completed, body.Living, body.Health, body.Maximum).ShouldBe(expected: (true, true, 900m, (decimal?)900m));
        Phase07OrderTests.OrderEvents(session: session).Count(predicate: item =>
                item.kind == RunCamp.EventKind.OrderCompleted).ShouldBe(expected: 1);
        Phase07OrderTests.Borders(session: session).right.ShouldBe(expected: 25_000);
    }

    /// <summary>
    /// E125: an upgrading wall keeps its exact damaged health, takes exact arrow damage against the old maximum,
    /// accrues exact worker-seconds and completes at exactly 900; every tier charges its own price and work.
    /// </summary>
    [Fact]
    public void Phase07_E125_UpgradeValuesStayExact()
    {
        FoundationSession session = Ready(health: 137.5m);
        Phase07RepairTests.Purse(session: session, amount: 60);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RepairTests.Worker(session: session, survivorId: "survivor-02",
                kind: RunCampPeople.ActivityKind.Building, targetId: RightWall, x: 22_500);
        for (int step = 0; step < 7; step++)
        {
            session.Step(elapsedMilliseconds: 333);
        }

        Order(session: session).WorkDone.ShouldBe(expected: 2.331m);
        Old(session: session, health: 137.5m);
        Phase07RepairTests.Archer(session: session, id: "archer", x: 35_000);
        Phase07RepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        Old(session: session, health: 115.5m);
        Order(session: session).WorkDone.ShouldBe(expected: 3.331m);
        Near(session: session, done: 34.5m);
        session.Step(elapsedMilliseconds: 1000);
        Phase07RepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 900m);
        Phase07OrderTests.Structure(session: session, id: RightWall).CompletedTier.ShouldBe(expected: 2);
        foreach ((string id, long x, int tier, int price, decimal work) in new[]
        {
            (RightWall, 25_000L, 2, 60, 35m), (RightWall, 25_000L, 3, 140, 50m),
            ("right.tower.1", 21_000L, 2, 90, 45m), ("right.tower.1", 21_000L, 3, 180, 60m),
            (RunCampSites.MainId, 0L, 2, 200, 90m), (RunCampSites.MainId, 0L, 3, 500, 150m),
        })
        {
            Charged(id: id, x: x, tier: tier, price: price, work: work);
        }
    }

    /// <summary>
    /// E126: a repeated accepted upgrade replays once, also after a restore; new sequences are OrderInProgress; a
    /// mid-upgrade round trip is byte-identical; completion commits once and later damage is never re-healed.
    /// </summary>
    [Fact]
    public void Phase07_E126_UpgradesCommitOnce()
    {
        FoundationSession session = Ready(health: 150);
        Phase07RepairTests.Purse(session: session, amount: 60);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        FoundationSession.RunPublication committed = Phase07OrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: committed);
        string terms = Phase07OrderTests.Terms(order: Order(session: session)).ToString();
        Phase07OrderTests.RoundTrip(session: session);
        FoundationSession.RunPublication restored = Phase07OrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Buy(session: session, sequence: 2, price: 60).ShouldBe(expected: (RunCamp.Status.OrderInProgress, false));
        Phase07RepairTests.Buy(session: session, sequence: 3, kind: "camp-repair", site: RightWall, price: 10)
                .ShouldBe(expected: (RunCamp.Status.OrderInProgress, false));
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: restored);
        Phase07OrderTests.Terms(order: Order(session: session)).ToString().ShouldBe(expected: terms);
        Old(session: session, health: 150);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        Phase07OrderTests.OrderEvents(session: session).ShouldBe(expected: [(RunCamp.EventKind.OrderAccepted,
                RightWall)]);
        Phase07OrderTests.Events(session: session).Count(predicate: item => item.Kind == RunCamp.EventKind.Payment)
                .ShouldBe(expected: 1);
        Near(session: session, done: 34.5m);
        System.Collections.Generic.List<RunCamp.Event> seen = [.. Phase07OrderTests.Events(session: session)];
        Phase07RepairTests.Run(session: session, steps: 1, seen: seen);
        RunCampSites.Structure finished = Phase07OrderTests.Structure(session: session, id: RightWall);
        finished.CompletedTier.ShouldBe(expected: 2);
        Phase07RepairTests.Run(session: session, steps: 2, seen: seen);
        Phase07OrderTests.Structure(session: session, id: RightWall).ShouldBe(expected: finished);
        Phase07RepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 900m);
        Phase07RepairTests.Count(seen: seen, kind: RunCamp.EventKind.OrderCompleted, subject: RightWall)
                .ShouldBe(expected: 1);
        Phase07RepairTests.Archer(session: session, id: "archer", x: 35_000);
        Phase07RepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        Phase07RepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 878m);
        Phase07OrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 1000);
        Phase07RepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 878m);
        Phase07OrderTests.Structure(session: session, id: RightWall).Order.ShouldBeNull();
    }

    /// <summary>
    /// E127: concurrent host and guest upgrades commit one order and one charge; a purchase racing the destroying
    /// arrow either commits and ends without refund or returns Destroyed without charge.
    /// </summary>
    [Fact]
    public async Task Phase07_E127_ConcurrentUpgradesCommitOneOrder()
    {
        FoundationSession session = Ready(health: 150);
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        Phase07RepairTests.Purse(session: session, amount: 60);
        Phase07RepairTests.Purse(session: session, amount: 60, owner: guestId);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        (RunCamp.Status, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 60)),
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 60, controller: guest)));
        results.Count(predicate: result => result == (RunCamp.Status.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (RunCamp.Status.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == RunCamp.Status.Accepted ? Phase06MeleeTests.Owner : guestId;
        string loser = Phase07OrderTests.Same(left: winner, right: guestId) ? Phase06MeleeTests.Owner : guestId;
        Phase07OrderTests.Root(session: session).Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        Phase07RecruitTests.NewEvents(before: before, after: Phase07OrderTests.Root(session: session)).ShouldBe(
                expected: [(RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.Payment, winner)]);
        Phase07PaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        Phase07PaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 60);
        Order(session: session).Paid.ShouldBe(expected: 60);
        await Race();
    }

    private const string Kind = "camp-upgrade";

    private const string RightWall = Phase07OrderTests.RightWall;

    /// <summary>
    /// Races an upgrade purchase against the Step whose in-flight arrow destroys the 22-health wall and checks the
    /// invariants of either host order.
    /// </summary>
    private static async Task Race()
    {
        FoundationSession session = Ready(health: 22);
        Phase07RepairTests.Purse(session: session, amount: 60);
        Phase07RepairTests.Archer(session: session, id: "archer", x: 35_000);
        Phase07RepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        Task<(RunCamp.Status status, bool replayed)> buy = Task.Run(function: () => Buy(session: session, sequence: 1,
                price: 60));
        await Task.WhenAll(buy, Task.Run(action: () => session.Step(elapsedMilliseconds: 1000)));
        (RunCamp.Status status, bool replayed) = await buy;
        bool accepted = status == RunCamp.Status.Accepted;
        (accepted ? RunCamp.Status.Accepted : RunCamp.Status.Destroyed).ShouldBe(expected: status);
        replayed.ShouldBeFalse();
        Phase07OrderTests.OrderEvents(session: session).ShouldBe(expected: accepted
                ? [(RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.OrderEnded, RightWall)] : []);
        Phase07OrderTests.Events(session: session).Count(predicate: item => item.Kind == RunCamp.EventKind.Payment)
                .ShouldBe(expected: accepted ? 1 : 0);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: accepted ? 0 : 60);
        RunCampSites.Structure ended = Phase07OrderTests.Structure(session: session, id: RightWall);
        (ended.CompletedTier, ended.LastCompletedTier, ended.Order).ShouldBe(expected: (0, 1, null));
        Phase07OrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull().Living.ShouldBeFalse();
        string published = Phase07OrderTests.Row(session: session, id: RightWall).GetRawText();
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Row(session: session, id: RightWall).GetRawText().ShouldBe(expected: published);
        Phase07OrderTests.Text(row: Phase07OrderTests.Row(session: session, id: RightWall), name: "State")
                .ShouldBe(expected: "Destroyed");
    }

    /// <summary>Starts a plain session with the completed main at tier 2 and a completed tier-1 right.wall.1.</summary>
    private static FoundationSession Ready(decimal health, long contactX = 22_500)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: contactX);
        Phase07RecruitTests.MainTier(session: session, tier: 2);
        Phase07RepairTests.Completed(session: session, id: RightWall, tier: 1, health: health);
        return session;
    }

    private static FoundationSession Highest()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 22_500);
        Phase07RecruitTests.MainTier(session: session, tier: 3);
        Phase07RepairTests.Completed(session: session, id: RightWall, tier: 3);
        return session;
    }

    private static (RunCamp.Status status, bool replayed) Buy(FoundationSession session, long sequence, int price,
            RunItemActions.Controller? controller = null)
    {
        return Phase07RepairTests.Buy(session: session, sequence: sequence, kind: Kind, site: RightWall, price: price,
                controller: controller);
    }

    private static RunCampSites.Order Order(FoundationSession session)
    {
        return Phase07OrderTests.Structure(session: session, id: RightWall).Order.ShouldNotBeNull();
    }

    /// <summary>Expects the upgrading wall to keep its completed tier 1, its health and the old border.</summary>
    private static void Old(FoundationSession session, decimal health)
    {
        Phase07OrderTests.Structure(session: session, id: RightWall).CompletedTier.ShouldBe(expected: 1);
        RunWorld.Defense body = Phase07OrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull();
        (body.Completed, body.Living, body.Health, body.Maximum).ShouldBe(expected: (true, true, health,
                (decimal?)250m));
        Phase07OrderTests.Borders(session: session).right.ShouldBe(expected: 25_000);
        Phase07RepairTests.Line(session: session, id: RightWall).tier.ShouldBe(expected: 1);
    }

    /// <summary>Sets the upgrade's work done and gives it one Building worker 2.5 u left of the wall.</summary>
    private static void Near(FoundationSession session, decimal done)
    {
        Phase07OrderTests.EditStructure(session: session, id: RightWall, edit: row =>
                row["Order"].ShouldNotBeNull()["WorkDone"] = done);
        Phase07RepairTests.Worker(session: session, survivorId: "survivor-02",
                kind: RunCampPeople.ActivityKind.Building, targetId: RightWall, x: 22_500);
    }

    /// <summary>Buys one tier on a damaged structure and expects exactly that tier's price and work.</summary>
    private static void Charged(string id, long x, int tier, int price, decimal work)
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: x - 2_500);
        if (!Phase07OrderTests.Same(left: id, right: RunCampSites.MainId))
        {
            Phase07RecruitTests.MainTier(session: session, tier: 3);
        }

        Phase07RepairTests.Completed(session: session, id: id, tier: tier - 1, health: 1);
        Phase07RepairTests.Purse(session: session, amount: price + 5);
        Phase07RepairTests.Buy(session: session, sequence: 1, kind: Kind, site: id, price: price).ShouldBe(
                expected: (RunCamp.Status.Accepted, false), customMessage: id);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 5);
        RunCampSites.Order order = Phase07OrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull();
        (order.TargetTier, order.Paid, order.WorkTotal).ShouldBe(expected: (tier, price, (decimal?)work),
                customMessage: id);
    }

    private static int Limit(FoundationSession session)
    {
        return RunCampPeople.Counts(root: Phase07OrderTests.Root(session: session)).FiresideLimit;
    }
}

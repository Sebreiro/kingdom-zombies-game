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

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves priced upgrades: one camp-upgrade command buys the next tier, the old tier keeps working at its actual
/// health until workers complete the order at full destination health, and destruction forfeits it without refund.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampUpgradeTests
{
    /// <summary>Every blocked camp-upgrade returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Upgrade_BlockedRequests_RejectWithoutCharge()
    {
        CampRepairTests.Refused(session: Ready(health: 150, contactX: 25_000 - 3_001), kind: Kind,
                site: RightWall, price: 60, expected: CampActionStatus.OutOfReach);
        FoundationSession ordered = Ready(health: 150);
        CampRepairTests.Purse(session: ordered, amount: 120);
        Buy(session: ordered, sequence: 1, price: 60).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampRepairTests.Refused(session: ordered, kind: Kind, site: RightWall, price: 60,
                expected: CampActionStatus.OrderInProgress, sequence: 2);
        FoundationSession repairing = Ready(health: 150);
        CampRepairTests.Seat(session: repairing, id: RightWall, tier: 1, last: 1, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Repair, tier: 1, paid: 10, total: null, done: 0),
                body: CampRepairTests.Body(id: RightWall, x: 25_000, completed: true, living: true, health: 150,
                        maximum: 250));
        CampRepairTests.Refused(session: repairing, kind: Kind, site: RightWall, price: 60,
                expected: CampActionStatus.OrderInProgress);
        foreach ((FoundationSession session, string site) in CampRepairTests.Ineligible(unbounded: false))
        {
            CampRepairTests.Refused(session: session, kind: Kind, site: site, price: 60,
                    expected: CampActionStatus.NotEligible);
        }

        FoundationSession destroyed = Ready(health: 150);
        CampRepairTests.Destroyed(session: destroyed, id: RightWall, lastTier: 1);
        CampRepairTests.Refused(session: destroyed, kind: Kind, site: RightWall, price: 60,
                expected: CampActionStatus.Destroyed);
        CampRepairTests.Refused(session: Highest(), kind: Kind, site: RightWall, price: 140,
                expected: CampActionStatus.HighestTier);
        FoundationSession low = CampOrderTests.Plain(contactX: 22_500);
        CampRecruitTests.MainTier(session: low, tier: 1);
        CampRepairTests.Completed(session: low, id: RightWall, tier: 2);
        CampRepairTests.Refused(session: low, kind: Kind, site: RightWall, price: 140,
                expected: CampActionStatus.TierRequired);
        foreach (int price in new[] { 59, 61, 140 })
        {
            CampRepairTests.Refused(session: Ready(health: 150), kind: Kind, site: RightWall, price: price,
                    expected: CampActionStatus.StaleQuote);
        }

        CampRepairTests.Refused(session: Ready(health: 150), kind: Kind, site: RightWall, price: 60,
                expected: CampActionStatus.InsufficientMoney, money: 59);
        FoundationSession malformed = CampOrderTests.Plain(contactX: -25_000);
        CampRecruitTests.MainTier(session: malformed, tier: 2);
        CampRepairTests.Completed(session: malformed, id: CampRepairTests.Wall, tier: 1, health: 150);
        CampRepairTests.Malformed(session: malformed, kind: Kind, price: 60);
    }

    /// <summary>One camp-upgrade row per completed living structure mirrors the handler status and price.</summary>
    [Fact]
    public void UpgradeEligibility_CompletedStructures_MirrorHandlerStatus()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: -23_000);
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        CampRepairTests.Completed(session: session, id: CampRepairTests.Wall, tier: 1, health: 150);
        CampRepairTests.Completed(session: session, id: "left.tower.1", tier: 3);
        CampRepairTests.Completed(session: session, id: RightWall, tier: 1);
        CampRepairTests.Seat(session: session, id: "left.wall.2", tier: 0, last: 0, order: null, body: null);
        CampRepairTests.Purse(session: session, amount: 100);
        CampActionEligibility[] rows = CampRepairTests.Rows(session: session, kind: Kind);
        rows.Select(selector: row => (row.TargetId, row.Price, row.Status)).ShouldBe(expected:
        [
            ("left.tower.1", (int?)null, CampActionStatus.HighestTier), (CampRepairTests.Wall, 60,
                    CampActionStatus.Accepted),
            (RunCampSites.MainId, 500, CampActionStatus.OutOfReach), (RightWall, 60, CampActionStatus.OutOfReach),
        ]);
        CampRepairTests.Mirror(session: session, kind: Kind, rows: rows);
        foreach (string kind in new[] { Kind, "camp-repair" })
        {
            CampRepairTests.Rows(session: session, kind: kind).Single(predicate: row => CampOrderTests.Same(
                    left: row.TargetId, right: CampRepairTests.Wall)).Status.ShouldBe(
                            expected: CampActionStatus.OrderInProgress, customMessage: kind);
        }

        CampActionEligibility main = CampRepairTests.Rows(session: CampOrderTests.Authored(contactX: 0),
                kind: Kind).ShouldHaveSingleItem();
        (main.TargetId, main.Price, main.Status).ShouldBe(expected: (RunCampSites.MainId, (int?)200,
                CampActionStatus.InsufficientMoney));
        CampRepairTests.Rows(session: CampOrderTests.Plain(), kind: Kind).ShouldBeEmpty();
    }

    /// <summary>
    /// Main levels bought through camp-upgrade raise the places when workers complete them, never when they are only
    /// paid (specification 17.9), and the last place is the limit of the recruits.
    /// </summary>
    [Fact]
    public void MainUpgrade_PurchasedTiers_RaisePlaces()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: 0);
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 1);
        CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health
                .ShouldBe(expected: 600m);
        CampRepairTests.Crew(session: session, kind: CampActivityKind.Building,
                targetId: RunCampSites.MainId, x: 0);
        foreach ((int price, int steps, int before, int after, decimal health) in new[]
        {
            (200, 30, 6, 8, 1400m), (500, 50, 8, 10, 3200m),
        })
        {
            CampRepairTests.Purse(session: session, amount: price);
            CampRepairTests.Buy(session: session, sequence: price, kind: Kind, site: RunCampSites.MainId,
                    price: price).ShouldBe(expected: (CampActionStatus.Accepted, false));
            CampOrderTests.Structure(session: session, id: RunCampSites.MainId).Order.ShouldNotBeNull().WorkTotal
                    .ShouldBe(expected: (decimal?)(steps * 3m));
            for (int step = 1; step < steps; step++)
            {
                session.Step(elapsedMilliseconds: 1000);
            }

            Limit(session: session).ShouldBe(expected: before);
            session.Step(elapsedMilliseconds: 1000);
            Limit(session: session).ShouldBe(expected: after);
            WorldDefense main = CampOrderTests.Defense(session: session, id: RunCampSites.MainId)
                    .ShouldNotBeNull();
            (main.Health, main.Maximum).ShouldBe(expected: (health, (decimal?)health));
        }

        CampRecruitTests.Grow(session: session, count: 3, role: session.Definitions.InitialRole);
        RunCampPeople.Counts(root: CampOrderTests.Root(session: session)).Population.ShouldBe(expected: 9);
        _ = CampRecruitTests.Fund(session: session, amount: 24);
        CampRecruitTests.Recruit(session: session, sequence: 1000).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        CampRecruitTests.Recruit(session: session, sequence: 1001).ShouldBe(
                expected: (CampActionStatus.PopulationLimit, false));
    }

    /// <summary>
    /// E124: an upgrade commits one order at the exact price, every boundary refusal charges nothing, the old tier
    /// keeps its damaged health and border during the order, and exactly the work total completes it at 900.
    /// </summary>
    [Fact]
    public void Phase07_E124_UpgradeBoundariesKeepTheOldTier()
    {
        FoundationSession session = Ready(health: 1);
        CampRepairTests.Purse(session: session, amount: 60);
        RunPublication before = CampOrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        CampOrderTests.Terms(order: Order(session: session)).ShouldBe(expected: (SiteOrderKind.Upgrade, 2,
                60, (decimal?)35m, 0m, string.Empty, before.ElapsedMilliseconds));
        CampRecruitTests.NewEvents(before: before, after: CampOrderTests.Root(session: session)).ShouldBe(
                expected: [(CampEventKind.OrderAccepted, RightWall),
                    (CampEventKind.Payment, SurvivorsMeleeTests.Owner)]);
        Old(session: session, health: 1);
        CampRepairTests.Refused(session: Ready(health: 1), kind: Kind, site: RightWall, price: 60,
                expected: CampActionStatus.InsufficientMoney, money: 59);
        foreach (int price in new[] { 59, 61 })
        {
            CampRepairTests.Refused(session: Ready(health: 1), kind: Kind, site: RightWall, price: price,
                    expected: CampActionStatus.StaleQuote);
        }

        FoundationSession low = Ready(health: 1);
        CampRecruitTests.MainTier(session: low, tier: 1);
        CampRepairTests.Refused(session: low, kind: Kind, site: RightWall, price: 60,
                expected: CampActionStatus.TierRequired);
        FoundationSession highest = Highest();
        CampRepairTests.Refused(session: highest, kind: Kind, site: RightWall, price: 0,
                expected: CampActionStatus.HighestTier);
        CampRepairTests.Rows(session: highest, kind: Kind).Single().Price.ShouldBeNull();
        Near(session: session, done: 34.998m);
        session.Step(elapsedMilliseconds: 1);
        Order(session: session).WorkDone.ShouldBe(expected: 34.999m);
        Old(session: session, health: 1);
        session.Step(elapsedMilliseconds: 1);
        CampStructure done = CampOrderTests.Structure(session: session, id: RightWall);
        (done.CompletedTier, done.LastCompletedTier, done.Order).ShouldBe(expected: (2, 2, null));
        WorldDefense body = CampOrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull();
        (body.Completed, body.Living, body.Health, body.Maximum).ShouldBe(expected: (true, true, 900m, (decimal?)900m));
        CampOrderTests.OrderEvents(session: session).Count(predicate: item =>
                item.kind == CampEventKind.OrderCompleted).ShouldBe(expected: 1);
        CampOrderTests.Borders(session: session).right.ShouldBe(expected: 25_000);
    }

    /// <summary>
    /// E125: an upgrading wall keeps its exact damaged health, takes exact arrow damage against the old maximum,
    /// accrues exact worker-seconds and completes at exactly 900; every tier charges its own price and work.
    /// </summary>
    [Fact]
    public void Phase07_E125_UpgradeValuesStayExact()
    {
        FoundationSession session = Ready(health: 137.5m);
        CampRepairTests.Purse(session: session, amount: 60);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampRepairTests.Worker(session: session, survivorId: "survivor-02",
                kind: CampActivityKind.Building, targetId: RightWall, x: 22_500);
        for (int step = 0; step < 7; step++)
        {
            session.Step(elapsedMilliseconds: 333);
        }

        Order(session: session).WorkDone.ShouldBe(expected: 2.331m);
        Old(session: session, health: 137.5m);
        CampRepairTests.Archer(session: session, id: "archer", x: 35_000);
        CampRepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        Old(session: session, health: 115.5m);
        Order(session: session).WorkDone.ShouldBe(expected: 3.331m);
        Near(session: session, done: 34.5m);
        session.Step(elapsedMilliseconds: 1000);
        CampRepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 900m);
        CampOrderTests.Structure(session: session, id: RightWall).CompletedTier.ShouldBe(expected: 2);
        foreach ((string id, long x, int tier, int price, decimal work) in new[]
        {
            (RightWall, 25_000L, 2, 60, 35m), (RightWall, 25_000L, 3, 140, 50m),
            ("right.tower.1", 21_000L, 2, 90, 45m), ("right.tower.1", 21_000L, 3, 180, 60m),
            (RunCampSites.MainId, 0L, 2, 200, 90m), (RunCampSites.MainId, 0L, 3, 500, 150m),
            ("left.barracks.1", -6_700L, 2, 120, 60m), ("left.barracks.1", -6_700L, 3, 200, 80m),
            ("right.sawmill.1", 13_100L, 2, 100, 60m), ("right.sawmill.1", 13_100L, 3, 160, 80m),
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
        CampRepairTests.Purse(session: session, amount: 60);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication committed = CampOrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (CampActionStatus.Accepted, true));
        CampOrderTests.Root(session: session).ShouldBeSameAs(expected: committed);
        string terms = CampOrderTests.Terms(order: Order(session: session)).ToString();
        CampOrderTests.RoundTrip(session: session);
        RunPublication restored = CampOrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 60).ShouldBe(expected: (CampActionStatus.Accepted, true));
        Buy(session: session, sequence: 2, price: 60).ShouldBe(expected: (CampActionStatus.OrderInProgress, false));
        CampRepairTests.Buy(session: session, sequence: 3, kind: "camp-repair", site: RightWall, price: 10)
                .ShouldBe(expected: (CampActionStatus.OrderInProgress, false));
        CampOrderTests.Root(session: session).ShouldBeSameAs(expected: restored);
        CampOrderTests.Terms(order: Order(session: session)).ToString().ShouldBe(expected: terms);
        Old(session: session, health: 150);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        CampOrderTests.OrderEvents(session: session).ShouldBe(expected: [(CampEventKind.OrderAccepted,
                RightWall)]);
        CampOrderTests.Events(session: session).Count(predicate: item => item.Kind == CampEventKind.Payment)
                .ShouldBe(expected: 1);
        Near(session: session, done: 34.5m);
        System.Collections.Generic.List<CampEvent> seen = [.. CampOrderTests.Events(session: session)];
        CampRepairTests.Run(session: session, steps: 1, seen: seen);
        CampStructure finished = CampOrderTests.Structure(session: session, id: RightWall);
        finished.CompletedTier.ShouldBe(expected: 2);
        CampRepairTests.Run(session: session, steps: 2, seen: seen);
        CampOrderTests.Structure(session: session, id: RightWall).ShouldBe(expected: finished);
        CampRepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 900m);
        CampRepairTests.Count(seen: seen, kind: CampEventKind.OrderCompleted, subject: RightWall)
                .ShouldBe(expected: 1);
        CampRepairTests.Archer(session: session, id: "archer", x: 35_000);
        CampRepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        CampRepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 878m);
        CampOrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 1000);
        CampRepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 878m);
        CampOrderTests.Structure(session: session, id: RightWall).Order.ShouldBeNull();
    }

    /// <summary>
    /// E127: concurrent host and guest upgrades commit one order and one charge; a purchase racing the destroying
    /// arrow either commits and ends without refund or returns Destroyed without charge.
    /// </summary>
    [Fact]
    public async Task Phase07_E127_ConcurrentUpgradesCommitOneOrder()
    {
        FoundationSession session = Ready(health: 150);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampRepairTests.Purse(session: session, amount: 60);
        CampRepairTests.Purse(session: session, amount: 60, owner: guestId);
        RunPublication before = CampOrderTests.Root(session: session);
        (CampActionStatus, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 60)),
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 60, controller: guest)));
        results.Count(predicate: result => result == (CampActionStatus.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (CampActionStatus.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == CampActionStatus.Accepted ? SurvivorsMeleeTests.Owner : guestId;
        string loser = CampOrderTests.Same(left: winner, right: guestId) ? SurvivorsMeleeTests.Owner : guestId;
        CampOrderTests.Root(session: session).Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        CampRecruitTests.NewEvents(before: before, after: CampOrderTests.Root(session: session)).ShouldBe(
                expected: [(CampEventKind.OrderAccepted, RightWall), (CampEventKind.Payment, winner)]);
        CampPaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        CampPaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 60);
        Order(session: session).Paid.ShouldBe(expected: 60);
        await Race();
    }

    private const string Kind = "camp-upgrade";

    private const string RightWall = CampOrderTests.RightWall;

    /// <summary>
    /// Races an upgrade purchase against the Step whose in-flight arrow destroys the 22-health wall and checks the
    /// invariants of either host order.
    /// </summary>
    private static async Task Race()
    {
        FoundationSession session = Ready(health: 22);
        CampRepairTests.Purse(session: session, amount: 60);
        CampRepairTests.Archer(session: session, id: "archer", x: 35_000);
        CampRepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        Task<(CampActionStatus status, bool replayed)> buy = Task.Run(function: () => Buy(session: session, sequence: 1,
                price: 60));
        await Task.WhenAll(buy, Task.Run(action: () => session.Step(elapsedMilliseconds: 1000)));
        (CampActionStatus status, bool replayed) = await buy;
        bool accepted = status == CampActionStatus.Accepted;
        (accepted ? CampActionStatus.Accepted : CampActionStatus.Destroyed).ShouldBe(expected: status);
        replayed.ShouldBeFalse();
        CampOrderTests.OrderEvents(session: session).ShouldBe(expected: accepted
                ? [(CampEventKind.OrderAccepted, RightWall), (CampEventKind.OrderEnded, RightWall)] : []);
        CampOrderTests.Events(session: session).Count(predicate: item => item.Kind == CampEventKind.Payment)
                .ShouldBe(expected: accepted ? 1 : 0);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: accepted ? 0 : 60);
        CampStructure ended = CampOrderTests.Structure(session: session, id: RightWall);
        (ended.CompletedTier, ended.LastCompletedTier, ended.Order).ShouldBe(expected: (0, 1, null));
        CampOrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull().Living.ShouldBeFalse();
        string published = CampOrderTests.Row(session: session, id: RightWall).GetRawText();
        CampOrderTests.RoundTrip(session: session);
        CampOrderTests.Row(session: session, id: RightWall).GetRawText().ShouldBe(expected: published);
        CampOrderTests.Text(row: CampOrderTests.Row(session: session, id: RightWall), name: "State")
                .ShouldBe(expected: "Destroyed");
    }

    /// <summary>Starts a plain session with the completed main at tier 2 and a completed tier-1 right.wall.1.</summary>
    private static FoundationSession Ready(decimal health, long contactX = 22_500)
    {
        FoundationSession session = CampOrderTests.Plain(contactX: contactX);
        CampRecruitTests.MainTier(session: session, tier: 2);
        CampRepairTests.Completed(session: session, id: RightWall, tier: 1, health: health);
        return session;
    }

    private static FoundationSession Highest()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: 22_500);
        CampRecruitTests.MainTier(session: session, tier: 3);
        CampRepairTests.Completed(session: session, id: RightWall, tier: 3);
        return session;
    }

    private static (CampActionStatus status, bool replayed) Buy(FoundationSession session, long sequence, int price,
            ItemActionController? controller = null)
    {
        return CampRepairTests.Buy(session: session, sequence: sequence, kind: Kind, site: RightWall, price: price,
                controller: controller);
    }

    private static SiteOrder Order(FoundationSession session)
    {
        return CampOrderTests.Structure(session: session, id: RightWall).Order.ShouldNotBeNull();
    }

    /// <summary>Expects the upgrading wall to keep its completed tier 1, its health and the old border.</summary>
    private static void Old(FoundationSession session, decimal health)
    {
        CampOrderTests.Structure(session: session, id: RightWall).CompletedTier.ShouldBe(expected: 1);
        WorldDefense body = CampOrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull();
        (body.Completed, body.Living, body.Health, body.Maximum).ShouldBe(expected: (true, true, health,
                (decimal?)250m));
        CampOrderTests.Borders(session: session).right.ShouldBe(expected: 25_000);
        CampRepairTests.Line(session: session, id: RightWall).tier.ShouldBe(expected: 1);
    }

    /// <summary>Sets the upgrade's work done and gives it one Building worker 2.5 u left of the wall.</summary>
    private static void Near(FoundationSession session, decimal done)
    {
        CampOrderTests.EditStructure(session: session, id: RightWall, edit: row =>
                row["Order"].ShouldNotBeNull()["WorkDone"] = done);
        CampRepairTests.Worker(session: session, survivorId: "survivor-02",
                kind: CampActivityKind.Building, targetId: RightWall, x: 22_500);
    }

    /// <summary>Buys one tier on a damaged structure and expects exactly that tier's price and work.</summary>
    private static void Charged(string id, long x, int tier, int price, decimal work)
    {
        FoundationSession session = CampOrderTests.Plain(contactX: x - 2_500);
        if (!CampOrderTests.Same(left: id, right: RunCampSites.MainId))
        {
            CampRecruitTests.MainTier(session: session, tier: 3);
        }

        CampRepairTests.Completed(session: session, id: id, tier: tier - 1, health: 1);
        CampRepairTests.Purse(session: session, amount: price + 5);
        CampRepairTests.Buy(session: session, sequence: 1, kind: Kind, site: id, price: price).ShouldBe(
                expected: (CampActionStatus.Accepted, false), customMessage: id);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 5);
        SiteOrder order = CampOrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull();
        (order.TargetTier, order.Paid, order.WorkTotal).ShouldBe(expected: (tier, price, (decimal?)work),
                customMessage: id);
    }

    private static int Limit(FoundationSession session)
    {
        return RunCampPeople.Counts(root: CampOrderTests.Root(session: session)).PopulationCap;
    }
}

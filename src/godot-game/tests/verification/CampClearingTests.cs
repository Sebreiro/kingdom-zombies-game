using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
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
/// Proves paid tree clearing: one priced camp-clear command per clearing, worker-second accrual in the camp tick,
/// completion once and the wall and tower pair it opens only through the shared site access rule.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampClearingTests
{
    /// <summary>A player among a clearing's trees buys it with one priced command that commits once.</summary>
    [Fact]
    public void ClearTracer_FirstClearing_StartsPaidOrder()
    {
        FoundationSession session = Camp(contactX: -50_000);
        InventoryItem money = CampRecruitTests.Fund(session: session, amount: 40);
        RunPublication before = Root(session: session);
        CampActionEligibility[] rows = ClearRows(session: session);
        rows.Single(predicate: row => Same(left: row.TargetId, right: First)).ShouldBe(expected:
                new CampActionEligibility(kind: "camp-clear", targetId: First, price: 15,
                        status: CampActionStatus.Accepted));
        rows.Single(predicate: row => Same(left: row.TargetId, right: "left.clearing.2")).Status
                .ShouldBe(expected: CampActionStatus.OutOfReach);
        rows.Single(predicate: row => Same(left: row.TargetId, right: "right.clearing.1")).Status
                .ShouldBe(expected: CampActionStatus.OutOfReach);
        (string status, bool replayed, long revision) = Dispatch(session: session, sequence: 1,
                request: Request(site: First, price: 15));
        (status, replayed, revision).ShouldBe(expected: ("Accepted", false, before.Snapshot.Revision + 1));
        TerritoryClearing clearing = Clearing(session: session, id: First);
        clearing.Cleared.ShouldBeFalse();
        SiteOrder order = clearing.Order.ShouldNotBeNull();
        CampOrderTests.Terms(order: order).ShouldBe(expected: (SiteOrderKind.Clearing, 1, 15,
                (decimal?)30m, 0m, string.Empty, before.ElapsedMilliseconds));
        session.Inventory.Find(itemId: money.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 25);
        CampRecruitTests.NewEvents(before: before, after: Root(session: session)).ShouldBe(expected:
                [(CampEventKind.OrderAccepted, First), (CampEventKind.Payment, SurvivorsMeleeTests.Owner)]);
        SiteRow(session: session, id: First).ShouldBe(expected: ("Clearing", "Unbuilt", "Clearing", 1, 0m, 30m, 0));
        ClearRows(session: session).Single(predicate: row => Same(left: row.TargetId, right: First)).Status
                .ShouldBe(expected: CampActionStatus.OrderInProgress);
        CampOrderTests.RoundTrip(session: session);
        CampOrderTests.Terms(order: Clearing(session: session, id: First).Order.ShouldNotBeNull())
                .ShouldBe(expected: CampOrderTests.Terms(order: order));
        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: CampActionStatus.TreesBlock);
    }

    /// <summary>Every blocked camp-clear returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Clear_BlockedRequests_RejectWithoutCharge()
    {
        Blocked(session: Camp(contactX: RunPopulation.StartingPosition), site: First, price: 15,
                expected: CampActionStatus.OutOfReach);
        foreach (string site in new[] { "left.clearing.9", "left.wall.2", RunCampSites.MainId })
        {
            Blocked(session: Camp(contactX: -50_000), site: site, price: 15, expected: CampActionStatus.NotEligible);
        }

        FoundationSession cleared = Camp(contactX: -50_000);
        CampSafetyTests.Seed(session: cleared, edit: root =>
                CampSafetyTests.Clearing(root: root, id: First)["Cleared"] = true);
        Blocked(session: cleared, site: First, price: 15, expected: CampActionStatus.NotEligible);
        FoundationSession ordered = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: ordered, amount: 40);
        Clear(session: ordered, sequence: 1, site: First, price: 15).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        Blocked(session: ordered, site: First, price: 15, expected: CampActionStatus.OrderInProgress, sequence: 2);
        Blocked(session: CampOrderTests.Authored(contactX: -125_000), site: "left.clearing.2", price: 25,
                expected: CampActionStatus.PortalBlocks);
        FoundationSession open = CampOrderTests.Authored(contactX: -125_000, destroyedPortals: ["left.portal.1"]);
        _ = CampRecruitTests.Fund(session: open, amount: 25);
        Clear(session: open, sequence: 1, site: "left.clearing.2", price: 25).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Blocked(session: Camp(contactX: -50_000), site: First, price: 14, expected: CampActionStatus.StaleQuote);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 16, expected: CampActionStatus.StaleQuote);
        Blocked(session: Camp(contactX: -125_000), site: "left.clearing.2", price: 15,
                expected: CampActionStatus.StaleQuote);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 15, expected: CampActionStatus.InsufficientMoney,
                money: 14);
        Malformed();
    }

    /// <summary>One camp-clear row per uncleared clearing mirrors the handler status and configured price.</summary>
    [Fact]
    public void ClearEligibility_ClearingRows_MirrorHandlerStatus()
    {
        int[] prices = [15, 25, 35, 15, 25, 35];
        foreach ((long contact, int money) in new (long, int)[] { (-50_000, 40), (-125_000, 40), (215_000, 40),
                (-50_000, 14) })
        {
            FoundationSession session = Camp(contactX: contact);
            _ = CampRecruitTests.Fund(session: session, amount: money);
            CampActionEligibility[] rows = ClearRows(session: session);
            rows.Select(selector: row => row.TargetId).ShouldBe(expected: Ids);
            rows.Select(selector: row => row.Price ?? 0).ShouldBe(expected: prices);
            Mirror(session: session, rows: rows);
        }

        FoundationSession cleared = Camp(contactX: -50_000);
        CampSafetyTests.Seed(session: cleared, edit: root =>
                CampSafetyTests.Clearing(root: root, id: First)["Cleared"] = true);
        ClearRows(session: cleared).Select(selector: row => row.TargetId).ShouldBe(expected: Ids.Skip(count: 1));
        FoundationSession plain = CampOrderTests.Plain(contactX: -50_000);
        ClearRows(session: plain).ShouldBeEmpty();
        RunCampActions.Eligibilities(root: Root(session: cleared),
                actor: SurvivorsMeleeTests.Survivor(session: cleared))
                .Select(selector: row => (row.Kind, row.TargetId)).Distinct().Count()
                .ShouldBe(expected: RunCampActions.Eligibilities(root: Root(session: cleared),
                        actor: SurvivorsMeleeTests.Survivor(session: cleared)).Length);
    }

    /// <summary>Three seeded workers clear a bought clearing in ten seconds; only then its site pair opens.</summary>
    [Fact]
    public void ClearingWork_SeededWorkers_UnlockTheSitePair()
    {
        FoundationSession session = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: session, amount: 60);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        foreach (string worker in CampOrderTests.Crew)
        {
            Work(session: session, survivorId: worker, clearingId: First, x: -50_000);
        }

        for (int step = 0; step < 9; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        TerritoryClearing working = Clearing(session: session, id: First);
        working.Cleared.ShouldBeFalse();
        SiteOrder order = working.Order.ShouldNotBeNull();
        (order.WorkDone, order.Contributors.Length).ShouldBe(expected: (27m, 3));
        SiteRow(session: session, id: First).ShouldBe(expected: ("Clearing", "Unbuilt", "Clearing", 1, 27m, 30m, 3));
        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: CampActionStatus.TreesBlock);
        session.Step(elapsedMilliseconds: 1000);
        TerritoryClearing cleared = Clearing(session: session, id: First);
        (cleared.Cleared, cleared.Order).ShouldBe(expected: (true, null));
        CampOrderTests.OrderEvents(session: session).ShouldBe(expected:
                [(CampEventKind.OrderAccepted, First), (CampEventKind.OrderCompleted, First)]);
        SiteRow(session: session, id: First).ShouldBe(expected: ("Clearing", "Completed", null, null, null, null, 0));
        BuildStatus(session: session, site: "left.tower.2", contactX: -71_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
        CampOrderTests.Build(session: session, sequence: 2, site: "left.wall.2", price: 20)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>Malformed clearing orders fail restore and keep the previous publication and capture.</summary>
    [Fact]
    public void ClearingOrders_MalformedData_RejectAtomically()
    {
        FoundationSession session = Camp(contactX: -50_000);
        SeedOrder(session: session, id: First, paid: 15, workTotal: 30, workDone: 4, tier: 1);
        byte[] baseline = session.CaptureRunSnapshot();
        (string problem, Action<JsonObject> edit)[] edits =
        [
            ("ORDER_KIND", root => Order(root: root, id: First)["Kind"] = (int)SiteOrderKind.Construction),
            ("ORDER_KIND", root => Order(root: root, id: First)["WorkTotal"] = null),
            ("CLEARING_UNKNOWN", root => CampSafetyTests.Clearing(root: root, id: First)["Id"] = "left.clearing.9"),
            ("CLEARING", root => CampSafetyTests.Clearing(root: root, id: First)["Cleared"] = true),
            ("ORDER", root => Order(root: root, id: First)["WorkDone"] = 31),
            ("ORDER", root => Order(root: root, id: First)["Contributors"] = new JsonArray("nobody")),
        ];
        foreach ((string problem, Action<JsonObject> edit) in edits)
        {
            JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
            edit(obj: changes);
            RunPublication before = Root(session: session);
            session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: changes.ToJsonString()),
                    error: out string? error).ShouldBeFalse(customMessage: problem);
            error.ShouldNotBeNull().ShouldEndWith(expected: "_" + problem, customMessage: error);
            Root(session: session).ShouldBeSameAs(expected: before);
            session.CaptureRunSnapshot().ShouldBe(expected: baseline);
        }
    }

    /// <summary>
    /// Clearing rows report counted workers and why a paid clearing nobody works is waiting: by day it waits for a
    /// worker, and at night for the day.
    /// </summary>
    [Fact]
    public void ClearingRows_PaidOrder_ReportWorkersAndWaiting()
    {
        FoundationSession session = Camp(contactX: -50_000);
        Waiting(session: session, id: First).ShouldBeNull();
        SeedOrder(session: session, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        Waiting(session: session, id: First).ShouldBe(expected: "Worker");
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        session.Step(elapsedMilliseconds: 1000);
        (Waiting(session: session, id: First), SiteRow(session: session, id: First).workers)
                .ShouldBe(expected: ((string?)null, 1));
        FoundationSession night = Camp(contactX: -50_000);
        SeedOrder(session: night, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        CampSafetyTests.StepTo(session: night, elapsed: 599_500);
        Waiting(session: night, id: First).ShouldBe(expected: "Worker");
        night.Step(elapsedMilliseconds: 1000);
        Waiting(session: night, id: First).ShouldBe(expected: "Night");
        FoundationSession danger = Camp(contactX: -50_000);
        SeedOrder(session: danger, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        CampSafetyTests.Threat(session: danger, id: "hostile-1",
                x: CampOrderTests.Relative(session: danger, x: -40_000));
        Waiting(session: danger, id: First).ShouldBe(expected: "Danger");
        FoundationSession route = CampOrderTests.Authored(contactX: RunPopulation.StartingPosition);
        SeedOrder(session: route, id: "left.clearing.2", paid: 25, workTotal: 45, workDone: 0, tier: 2);
        Waiting(session: route, id: "left.clearing.2").ShouldBe(expected: "Route");
    }

    /// <summary>
    /// Authored starts with no, the first or the first two left portals destroyed decide which outer clearings can be
    /// bought and which outer site pairs open once cleared; the camp-portal fixture allows the second left clearing.
    /// </summary>
    [Fact]
    public void PortalStates_RepresentativeFixtures_GateOuterPairs()
    {
        string[][] states = [[], ["left.portal.1"], ["left.portal.1", "left.portal.2"]];
        foreach (string[] destroyed in states)
        {
            FoundationSession session = CampOrderTests.Authored(contactX: -125_000, destroyedPortals: destroyed);
            _ = CampRecruitTests.Fund(session: session, amount: 100);
            bool second = destroyed.Length >= 1;
            bool third = destroyed.Length >= 2;
            Clear(session: session, sequence: 1, site: "left.clearing.2", price: 25).status.ShouldBe(
                    expected: second ? CampActionStatus.Accepted : CampActionStatus.PortalBlocks);
            CampRecruitTests.Place(session: session, id: SurvivorsMeleeTests.Owner,
                    position: CampOrderTests.Relative(session: session, x: -215_000));
            Clear(session: session, sequence: 2, site: "left.clearing.3", price: 35).status.ShouldBe(
                    expected: third ? CampActionStatus.Accepted : CampActionStatus.PortalBlocks);
            List<(string id, long x)> bought = [];
            if (second)
            {
                bought.Add(item: ("left.clearing.2", -125_000));
            }

            if (third)
            {
                bought.Add(item: ("left.clearing.3", -215_000));
            }

            Finish(session: session, clearings: bought);
            Clearing(session: session, id: "left.clearing.2").Cleared.ShouldBe(expected: second);
            Clearing(session: session, id: "left.clearing.3").Cleared.ShouldBe(expected: third);
            CampActionStatus inner = second ? CampActionStatus.Accepted : CampActionStatus.TreesBlock;
            CampActionStatus outer = third ? CampActionStatus.Accepted : CampActionStatus.TreesBlock;
            foreach ((string site, long x, CampActionStatus expected) in new[]
                    {
                        ("left.wall.3", -155_000L, inner), ("left.tower.3", -151_000L, inner),
                        ("left.wall.4", -245_000L, outer), ("left.tower.4", -241_000L, outer),
                        ("right.wall.2", 75_000L, CampActionStatus.TreesBlock),
                        ("right.tower.2", 71_000L, CampActionStatus.TreesBlock),
                    })
            {
                BuildStatus(session: session, site: site, contactX: x).ShouldBe(expected: expected,
                        customMessage: site + " " + destroyed.Length);
            }
        }

        var fixture = FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host",
                actorId: "actor", secret: "camp", read: SurvivorsLoadTests.Resource, fixture: "camp-portal");
        _ = CampRecruitTests.Fund(session: fixture, amount: 60);
        CampRecruitTests.Place(session: fixture, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: fixture, x: 125_000));
        Clear(session: fixture, sequence: 1, site: "right.clearing.2", price: 25).ShouldBe(
                expected: (CampActionStatus.PortalBlocks, false));
        CampRecruitTests.Place(session: fixture, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: fixture, x: -125_000));
        Clear(session: fixture, sequence: 2, site: "left.clearing.2", price: 25).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
    }

    /// <summary>
    /// E103: each clearing costs exactly its ordinal's price and work on both sides, a price one off or one money
    /// short charges nothing, reach is the 6 u extent inclusive, and the clearing clears at exactly its work total.
    /// </summary>
    [Fact]
    public void Phase07_E103_ClearingPricesWorkAndReachAreExact()
    {
        foreach ((string id, long x, int price, decimal total, int ordinal) in Terms)
        {
            Blocked(session: Camp(contactX: x), site: id, price: price - 1, expected: CampActionStatus.StaleQuote);
            Blocked(session: Camp(contactX: x), site: id, price: price + 1, expected: CampActionStatus.StaleQuote);
            Blocked(session: Camp(contactX: x), site: id, price: price, expected: CampActionStatus.InsufficientMoney,
                    money: price - 1);
            FoundationSession session = Camp(contactX: x);
            _ = CampRecruitTests.Fund(session: session, amount: price);
            long elapsed = Root(session: session).ElapsedMilliseconds;
            Clear(session: session, sequence: 1, site: id, price: price).ShouldBe(
                    expected: (CampActionStatus.Accepted, false), customMessage: id);
            CampOrderTests.Terms(order: Clearing(session: session, id: id).Order.ShouldNotBeNull()).ShouldBe(
                    expected: (SiteOrderKind.Clearing, ordinal, price, (decimal?)total, 0m, string.Empty,
                            elapsed), customMessage: id);
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        }

        FoundationSession reach = Camp(contactX: -50_000);
        CampRecruitTests.Place(session: reach, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: reach, x: -43_999));
        Blocked(session: reach, site: First, price: 15, expected: CampActionStatus.OutOfReach);
        CampRecruitTests.Place(session: reach, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: reach, x: -44_000));
        Clear(session: reach, sequence: 2, site: First, price: 15).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        SeedOrder(session: reach, id: First, paid: 15, workTotal: 30, workDone: 29.998m, tier: 1);
        Work(session: reach, survivorId: "survivor-02", clearingId: First, x: -50_000);
        reach.Step(elapsedMilliseconds: 1);
        TerritoryClearing short1 = Clearing(session: reach, id: First);
        (short1.Cleared, short1.Order.ShouldNotBeNull().WorkDone).ShouldBe(expected: (false, 29.999m));
        reach.Step(elapsedMilliseconds: 1);
        (Clearing(session: reach, id: First).Cleared, Clearing(session: reach, id: First).Order)
                .ShouldBe(expected: (true, null));
    }

    /// <summary>
    /// E104: a completed clearing opens exactly its own wall and tower pair, leaves every other clearing and the food
    /// plants as they were, and a cleared outer clearing behind an active portal still reads PortalBlocks.
    /// </summary>
    [Fact]
    public void Phase07_E104_ClearingUnlocksOnlyItsPairAndKeepsPlants()
    {
        FoundationSession first = Camp(contactX: -25_000);
        _ = CampRecruitTests.Fund(session: first, amount: 60);
        BuildStatus(session: first, site: "left.wall.1", contactX: -25_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
        BuildStatus(session: first, site: "left.tower.1", contactX: -21_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
        FoundationSession session = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: session, amount: 60);
        Clear(session: session, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: CampActionStatus.Accepted);
        string others = Others(session: session);
        Finish(session: session, clearings: [(First, -50_000)]);
        Clearing(session: session, id: First).Cleared.ShouldBeTrue();
        Others(session: session).ShouldBe(expected: others);
        foreach ((string site, long x, CampActionStatus expected) in new[]
                {
                    ("left.wall.2", -75_000L, CampActionStatus.Accepted), ("left.tower.2", -71_000L,
                            CampActionStatus.Accepted),
                    ("left.wall.3", -155_000L, CampActionStatus.TreesBlock), ("left.tower.3", -151_000L,
                            CampActionStatus.TreesBlock),
                    ("right.wall.2", 75_000L, CampActionStatus.TreesBlock), ("right.tower.2", 71_000L,
                            CampActionStatus.TreesBlock),
                })
        {
            BuildStatus(session: session, site: site, contactX: x).ShouldBe(expected: expected, customMessage: site);
        }

        FoundationSession authored = CampOrderTests.Authored(contactX: -50_000);
        authored.Step(elapsedMilliseconds: 1000);
        (string id, string food, long x, int stock)[] plants = Plants(session: authored);
        plants.ShouldContain(expected: ("left.berry.2", "IT-08", -50_000L, 8));
        _ = CampRecruitTests.Fund(session: authored, amount: 15);
        Clear(session: authored, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: CampActionStatus.Accepted);
        Finish(session: authored, clearings: [(First, -50_000)]);
        Clearing(session: authored, id: First).Cleared.ShouldBeTrue();
        Plants(session: authored).ShouldBe(expected: plants);
        FoundationSession behind = CampOrderTests.Authored(contactX: -155_000);
        CampSafetyTests.Seed(session: behind, edit: root =>
        {
            CampSafetyTests.Clearing(root: root, id: First)["Cleared"] = true;
            CampSafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true;
        });
        _ = CampRecruitTests.Fund(session: behind, amount: 60);
        BuildStatus(session: behind, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: CampActionStatus.PortalBlocks);
        BuildStatus(session: behind, site: "left.tower.3", contactX: -151_000)
                .ShouldBe(expected: CampActionStatus.PortalBlocks);
        BuildStatus(session: behind, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
        BuildStatus(session: behind, site: "left.tower.2", contactX: -71_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
    }

    /// <summary>
    /// E105: completing a clearing mints no item, an order nobody may work keeps its payment and progress, Step(0)
    /// accrues nothing, and requests without a clearable target are rejected without charge.
    /// </summary>
    [Fact]
    public void Phase07_E105_ClearingMintsNothingAndIdleOrdersKeepPayment()
    {
        FoundationSession session = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        Clear(session: session, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: CampActionStatus.Accepted);
        (string items, long next) before = Items(session: session);
        Finish(session: session, clearings: [(First, -50_000)]);
        Clearing(session: session, id: First).Cleared.ShouldBeTrue();
        Items(session: session).ShouldBe(expected: before);
        foreach (Action<FoundationSession> idle in Idle)
        {
            FoundationSession ordered = Camp(contactX: -50_000);
            SeedOrder(session: ordered, id: First, paid: 15, workTotal: 30, workDone: 4, tier: 1);
            SiteOrder seeded = Clearing(session: ordered, id: First).Order.ShouldNotBeNull();
            idle(obj: ordered);
            for (int step = 0; step < 3; step++)
            {
                ordered.Step(elapsedMilliseconds: 1000);
            }

            SiteOrder kept = Clearing(session: ordered, id: First).Order.ShouldNotBeNull();
            (kept.Paid, kept.WorkDone, kept.AcceptedAt, kept.Contributors.Length).ShouldBe(
                    expected: (seeded.Paid, seeded.WorkDone, seeded.AcceptedAt, 0));
            SiteRow(session: ordered, id: First).workers.ShouldBe(expected: 0);
        }

        FoundationSession paused = Camp(contactX: -50_000);
        SeedOrder(session: paused, id: First, paid: 15, workTotal: 30, workDone: 4, tier: 1);
        Work(session: paused, survivorId: "survivor-02", clearingId: First, x: -50_000);
        paused.Step(elapsedMilliseconds: 0);
        Clearing(session: paused, id: First).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 4);
        FoundationSession plain = CampOrderTests.Plain(contactX: -50_000);
        ClearRows(session: plain).ShouldBeEmpty();
        Blocked(session: plain, site: First, price: 15, expected: CampActionStatus.NotEligible);
        Blocked(session: session, site: First, price: 15, expected: CampActionStatus.NotEligible, sequence: 2);
        ClearRows(session: session).Count(predicate: row => Same(left: row.TargetId, right: First))
                .ShouldBe(expected: 0);
        long carried = CampPaymentTests.Carried(session: session);
        RunPublication unchanged = Root(session: session);
        using var empty = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: 3,
                kind: "camp-clear", request: empty.RootElement).ShouldBe(expected: (CampActionStatus.InvalidAction,
                false));
        Root(session: session).ShouldBeSameAs(expected: unchanged);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }

    /// <summary>
    /// E106: the purchase checks run in one order and append OrderAccepted then Payment; payment alone unlocks
    /// nothing, completion and the unlock share one publication, same-Step completions follow ordinal ID order, and
    /// an outer pair opens only once both its clearing is cleared and its portal is passable, in either order.
    /// </summary>
    [Fact]
    public void Phase07_E106_ChecksPaymentAndUnlockFollowOneOrder()
    {
        FoundationSession ordered = Camp(contactX: -50_000);
        SeedOrder(session: ordered, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        CampRecruitTests.Place(session: ordered, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: ordered, x: -60_000));
        Blocked(session: ordered, site: First, price: 14, expected: CampActionStatus.OutOfReach, money: 1);
        CampRecruitTests.Place(session: ordered, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: ordered, x: -50_000));
        Blocked(session: ordered, site: First, price: 14, expected: CampActionStatus.OrderInProgress, sequence: 2);
        FoundationSession cleared = CampOrderTests.Authored(contactX: -125_000);
        CampSafetyTests.Seed(session: cleared, edit: root =>
                CampSafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true);
        Blocked(session: cleared, site: "left.clearing.2", price: 14, expected: CampActionStatus.NotEligible, money: 1);
        Blocked(session: CampOrderTests.Authored(contactX: -125_000), site: "left.clearing.2", price: 14,
                expected: CampActionStatus.PortalBlocks, money: 1);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 14, expected: CampActionStatus.StaleQuote,
                money: 1);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 15, expected: CampActionStatus.InsufficientMoney,
                money: 1);
        PaidThenUnlocked();
        FoundationSession together = Camp(contactX: 0);
        foreach ((string id, decimal total, int tier) in new[] { ("right.clearing.1", 30m, 1),
                ("left.clearing.2", 45m, 2), (First, 30m, 1) })
        {
            SeedOrder(session: together, id: id, paid: 15, workTotal: total, workDone: 0, tier: tier);
        }

        RunPublication start = Root(session: together);
        Finish(session: together, clearings: [(First, -50_000), ("left.clearing.2", -125_000),
            ("right.clearing.1", 50_000)]);
        CampRecruitTests.NewEvents(before: start, after: Root(session: together)).Where(predicate: item =>
                item.kind == CampEventKind.OrderCompleted).ShouldBe(expected:
                [(CampEventKind.OrderCompleted, First), (CampEventKind.OrderCompleted, "left.clearing.2"),
                    (CampEventKind.OrderCompleted, "right.clearing.1")]);
        PortalThenClearing();
        ClearingThenPortal();
    }

    /// <summary>
    /// E107: clearing work accrues in exact decimal worker-seconds from the captured total, capped at three workers,
    /// split at nightfall outside and inside the camp borders, and captured terms and integer prices survive restore.
    /// </summary>
    [Fact]
    public void Phase07_E107_ClearingWorkAccruesExactly()
    {
        FoundationSession single = Camp(contactX: -50_000);
        SeedOrder(session: single, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        Work(session: single, survivorId: "survivor-02", clearingId: First, x: -50_000);
        for (int step = 0; step < 7; step++)
        {
            single.Step(elapsedMilliseconds: 333);
        }

        Clearing(session: single, id: First).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 2.331m);
        FoundationSession crowd = Camp(contactX: -50_000);
        SeedOrder(session: crowd, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        foreach (string worker in new[] { "survivor-02", "survivor-03", "survivor-04", "survivor-05" })
        {
            Work(session: crowd, survivorId: worker, clearingId: First, x: -50_000);
        }

        crowd.Step(elapsedMilliseconds: 250);
        SiteOrder counted = Clearing(session: crowd, id: First).Order.ShouldNotBeNull();
        (counted.WorkDone, string.Join(separator: ',', values: counted.Contributors)).ShouldBe(
                expected: (0.75m, "survivor-02,survivor-03,survivor-04"));
        Nightfall(wall: false).ShouldBe(expected: 0.5m);
        Nightfall(wall: true).ShouldBe(expected: 0.5m);
        FoundationSession kept = Camp(contactX: -50_000);
        SeedOrder(session: kept, id: First, paid: 15, workTotal: 30, workDone: 12.345m, tier: 1);
        CampOrderTests.RoundTrip(session: kept);
        SiteOrder restored = Clearing(session: kept, id: First).Order.ShouldNotBeNull();
        (restored.WorkDone, restored.WorkTotal, restored.Paid).ShouldBe(expected: (12.345m, (decimal?)30m, 15));
        JsonNode paid = Order(root: JsonNode.Parse(utf8Json: kept.CaptureRunSnapshot()).ShouldNotBeNull().AsObject(),
                id: First)["Paid"].ShouldNotBeNull();
        paid.ToJsonString().ShouldBe(expected: "15");
        FoundationSession priced = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: priced, amount: 40);
        RunPublication before = Root(session: priced);
        long sequence = 0;
        foreach (string text in new[] { """{"Site":"left.clearing.1","Price":15.5}""",
                """{"Site":"left.clearing.1","Price":"15"}""" })
        {
            sequence++;
            using var request = JsonDocument.Parse(json: text);
            (CampActionStatus status, bool _) = RunCampActions.Submit(session: priced,
                    controller: SurvivorsMeleeTests.Control(), sequence: sequence, kind: "camp-clear",
                    request: request.RootElement);
            status.ShouldBe(expected: CampActionStatus.InvalidAction, customMessage: text);
            Root(session: priced).ShouldBeSameAs(expected: before);
        }
    }

    /// <summary>
    /// E108: a clearing is bought and cleared once: replays run no handler, also after restore, completion appends
    /// one OrderCompleted, a restore just before completion completes once, and an interrupted worker's progress
    /// stays for a replacement worker without repurchase.
    /// </summary>
    [Fact]
    public void Phase07_E108_ClearingCommitsOnce()
    {
        FoundationSession session = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        RunPublication accepted = Root(session: session);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (CampActionStatus.Accepted,
                true));
        Root(session: session).ShouldBeSameAs(expected: accepted);
        CampOrderTests.RoundTrip(session: session);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (CampActionStatus.Accepted,
                true));
        Blocked(session: session, site: First, price: 15, expected: CampActionStatus.OrderInProgress, sequence: 2);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 25);
        List<CampEvent> seen = Replaced(session: session);
        Run(session: session, steps: 3, seen: seen);
        (seen.Count(predicate: item => item.Kind == CampEventKind.OrderCompleted),
                Clearing(session: session, id: First).Cleared, Clearing(session: session, id: First).Order)
                .ShouldBe(expected: (1, true, null));
        CampOrderTests.RoundTrip(session: session);
        Blocked(session: session, site: First, price: 15, expected: CampActionStatus.NotEligible, sequence: 3);
        FoundationSession near = Camp(contactX: -50_000);
        SeedOrder(session: near, id: First, paid: 15, workTotal: 30, workDone: 29.5m, tier: 1);
        Work(session: near, survivorId: "survivor-02", clearingId: First, x: -50_000);
        FoundationSession twin = CampSeamTests.Load(data: near.CaptureRunSnapshot());
        Clearing(session: twin, id: First).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 29.5m);
        List<CampEvent> restored = [];
        Run(session: twin, steps: 3, seen: restored);
        restored.Count(predicate: item => item.Kind == CampEventKind.OrderCompleted).ShouldBe(expected: 1);
        restored.Count(predicate: item => item.Kind == CampEventKind.Payment).ShouldBe(expected: 0);
        Clearing(session: twin, id: First).Cleared.ShouldBeTrue();
    }

    /// <summary>
    /// E109: racing purchases of one clearing commit one order in host order, and a camp-build racing the Step that
    /// completes the clearing is refused without charge before it and accepted after it.
    /// </summary>
    [Fact]
    public async Task Phase07_E109_ConcurrentClearingAndBuildsCommitInHostOrder()
    {
        FoundationSession session = Camp(contactX: -50_000);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        _ = CampRecruitTests.Fund(session: session, amount: 15);
        _ = CampRecruitTests.Fund(session: session, amount: 15, owner: guestId);
        RunPublication before = Root(session: session);
        (CampActionStatus, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Clear(session: session, sequence: 1, site: First, price: 15),
                        cancellationToken: TestContext.Current.CancellationToken),
                Task.Run(function: () => Clear(session: session, sequence: 1, site: First, price: 15,
                        controller: guest), cancellationToken: TestContext.Current.CancellationToken));
        results.Count(predicate: result => result == (CampActionStatus.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (CampActionStatus.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == CampActionStatus.Accepted ? SurvivorsMeleeTests.Owner : guestId;
        string loser = Same(left: winner, right: guestId) ? SurvivorsMeleeTests.Owner : guestId;
        RunPublication after = Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        Clearing(session: session, id: First).Order.ShouldNotBeNull().Paid.ShouldBe(expected: 15);
        CampRecruitTests.NewEvents(before: before, after: after).ShouldBe(expected:
                [(CampEventKind.OrderAccepted, First), (CampEventKind.Payment, winner)]);
        CampPaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        CampPaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 15);
        string published = CampOrderTests.Row(session: session, id: First).GetRawText();
        CampOrderTests.RoundTrip(session: session);
        CampOrderTests.Row(session: session, id: First).GetRawText().ShouldBe(expected: published);
        await BuildRace();
    }

    internal const string First = "left.clearing.1";

    /// <summary>Gets the six DT-09 clearing IDs in ordinal order.</summary>
    internal static ImmutableArray<string> Ids { get; } =
    [
        "left.clearing.1", "left.clearing.2", "left.clearing.3", "right.clearing.1", "right.clearing.2",
        "right.clearing.3",
    ];

    /// <summary>Gets each DT-09 clearing with its x, DT-10 price, worker-seconds and ordinal.</summary>
    internal static ImmutableArray<(string id, long x, int price, decimal total, int ordinal)> Terms { get; } =
    [
        ("left.clearing.1", -50_000, 15, 30m, 1), ("left.clearing.2", -125_000, 25, 45m, 2),
        ("left.clearing.3", -215_000, 35, 60m, 3), ("right.clearing.1", 50_000, 15, 30m, 1),
        ("right.clearing.2", 125_000, 25, 45m, 2), ("right.clearing.3", 215_000, 35, 60m, 3),
    ];

    /// <summary>
    /// Starts a plain session (no portals, so no survivor barriers and no NPC policy) with the six DT-09 clearings and
    /// the sixteen unbuilt wall and tower records of an authored start, and every starting survivor at the contact x.
    /// </summary>
    internal static FoundationSession Camp(long contactX)
    {
        JsonObject source = JsonNode.Parse(utf8Json: CampOrderTests.Authored(contactX: contactX)
                .CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        JsonNode clearings = CampSeamTests.Rows(root: source, section: "Territory", name: "Clearings")
                .DeepClone();
        JsonNode[] structures = [.. CampSeamTests.Rows(root: source, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull())
                .Where(predicate: row => row["Kind"].ShouldNotBeNull().GetValue<int>()
                        is (int)SiteKind.Wall or (int)SiteKind.Tower)
                .Select(selector: row => row.DeepClone())];
        FoundationSession session = CampOrderTests.Plain(contactX: contactX);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSeamTests.Section(root: root, name: "Territory")["Clearings"] = clearings;
            JsonArray rows = CampSeamTests.Rows(root: root, section: "Sites", name: "Structures");
            foreach (JsonNode row in structures)
            {
                rows.Add(item: row);
            }
        });
        return session;
    }

    /// <summary>Submits camp-clear through the local wire dispatch, or through the camp seam for a guest.</summary>
    internal static (CampActionStatus status, bool replayed) Clear(FoundationSession session, long sequence,
            string site, int price, ItemActionController? controller = null)
    {
        JsonElement request = Request(site: site, price: price);
        if (controller is { } other)
        {
            return RunCampActions.Submit(session: session, controller: other, sequence: sequence, kind: "camp-clear",
                    request: request);
        }

        (string status, bool replayed, _) = Dispatch(session: session, sequence: sequence, request: request);
        return (Enum.Parse<CampActionStatus>(value: status), replayed);
    }

    /// <summary>Builds the exact camp-clear request object.</summary>
    internal static JsonElement Request(string site, int price)
    {
        return JsonSerializer.SerializeToElement(value: new { Site = site, Price = price });
    }

    /// <summary>Reads one committed territory clearing.</summary>
    internal static TerritoryClearing Clearing(FoundationSession session, string id)
    {
        return RunCampTerritory.Find(state: Root(session: session).Camp.Territory, id: id).ShouldNotBeNull();
    }

    /// <summary>Seeds a paid Clearing order on the clearing, accepted at the current elapsed time.</summary>
    internal static void SeedOrder(FoundationSession session, string id, int paid, decimal workTotal,
            decimal workDone, int tier)
    {
        long accepted = Root(session: session).ElapsedMilliseconds;
        CampSafetyTests.Seed(session: session, edit: root =>
                CampSafetyTests.Clearing(root: root, id: id)["Order"] = JsonNode.Parse(json:
                        CampOrderTests.OrderJson(kind: SiteOrderKind.Clearing, tier: tier, paid: paid,
                                total: workTotal, done: workDone, accepted: accepted)));
    }

    /// <summary>
    /// Makes a survivor a worker with a hammer at the world x with one Clearing record on the clearing, uninterrupted
    /// when no reason is given.
    /// </summary>
    internal static void Work(FoundationSession session, string survivorId, string clearingId, long x,
            CampInterruption? reason = null)
    {
        long position = CampOrderTests.Relative(session: session, x: x);
        CampSafetyTests.Seed(session: session, edit: root => CampOrderTests.Work(root: root,
                survivor: survivorId, position: position, target: clearingId, reason: reason,
                kind: CampActivityKind.Clearing));
    }

    /// <summary>Reads the current publication.</summary>
    internal static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Lists the camp-clear eligibility rows of the local survivor.</summary>
    internal static CampActionEligibility[] ClearRows(FoundationSession session)
    {
        return [.. RunCampActions.Eligibilities(root: Root(session: session),
                actor: SurvivorsMeleeTests.Survivor(session: session)).Where(predicate: row =>
                        Same(left: row.Kind, right: "camp-clear"))];
    }

    /// <summary>Places the local survivor at the world x and reads the status of its camp-build row.</summary>
    internal static CampActionStatus BuildStatus(FoundationSession session, string site, long contactX)
    {
        CampRecruitTests.Place(session: session, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: session, x: contactX));
        return RunCampActions.Eligibilities(root: Root(session: session),
                actor: SurvivorsMeleeTests.Survivor(session: session))
                .Single(predicate: row => Same(left: row.Kind, right: "camp-build") && Same(left: row.TargetId,
                        right: site)).Status;
    }

    /// <summary>Reads the kind, state and order members of one public Sites row.</summary>
    internal static (string? kind, string? state, string? order, int? tier, decimal? done, decimal? total,
            int workers) SiteRow(FoundationSession session, string id)
    {
        JsonElement row = CampOrderTests.Row(session: session, id: id);
        return (CampOrderTests.Text(row: row, name: "Kind"), CampOrderTests.Text(row: row, name: "State"),
                CampOrderTests.Text(row: row, name: "Order"), Number(row: row, name: "OrderTier"),
                Exact(row: row, name: "WorkDone"), Exact(row: row, name: "WorkTotal"),
                row.GetProperty(propertyName: "Workers").GetInt32());
    }

    /// <summary>Reads the Waiting reason of one public Sites row, or null.</summary>
    internal static string? Waiting(FoundationSession session, string id)
    {
        return CampOrderTests.Text(row: CampOrderTests.Row(session: session, id: id), name: "Waiting");
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>Gets the order object of one clearing in a parsed snapshot.</summary>
    internal static JsonObject Order(JsonObject root, string id)
    {
        return CampSafetyTests.Clearing(root: root, id: id)["Order"].ShouldNotBeNull().AsObject();
    }

    /// <summary>
    /// Completes bought clearings with one 1 000 ms Step: one Seed leaves each order one worker-second short and gives
    /// it one Clearing worker at the clearing (survivor-02 onward), which the territory slot reads before the NPC
    /// policy re-decides.
    /// </summary>
    internal static void Finish(FoundationSession session, IReadOnlyList<(string id, long x)> clearings)
    {
        if (clearings.Count == 0)
        {
            return;
        }

        long[] positions = [.. clearings.Select(selector: row => CampOrderTests.Relative(session: session,
                x: row.x))];
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            for (int index = 0; index < clearings.Count; index++)
            {
                JsonObject order = Order(root: root, id: clearings[index].id);
                order["WorkDone"] = order["WorkTotal"].ShouldNotBeNull().GetValue<decimal>() - 1;
                CampOrderTests.Work(root: root, survivor: CampOrderTests.Crew[index],
                        position: positions[index], target: clearings[index].id,
                        kind: CampActivityKind.Clearing);
            }
        });
        session.Step(elapsedMilliseconds: 1000);
    }

    /// <summary>
    /// Gets the seeded survivors that never count for left.clearing.1: a worker 6.001 u away, a guard, an unemployed
    /// survivor, a worker with a broken hammer, the leased survivor-01, a worker with an interrupted record and one
    /// with a hostile within 12 u.
    /// </summary>
    private static ImmutableArray<Action<FoundationSession>> Idle { get; } =
    [
        session => Work(session: session, survivorId: "survivor-02", clearingId: First, x: -43_999),
        session =>
        {
            Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
            CampRecruitTests.Assign(session: session, role: "melee-warrior", ids: "survivor-02");
        },
        session =>
        {
            Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
            CampRecruitTests.Assign(session: session, role: "unassigned", ids: "survivor-02");
        },
        session =>
        {
            Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
            CampSafetyTests.Seed(session: session, edit: root => CampCrew.Break(root: root, id: "survivor-02"));
        },
        session => Work(session: session, survivorId: SurvivorsMeleeTests.Owner, clearingId: First, x: -50_000),
        session => Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000,
                reason: CampInterruption.Danger),
        session =>
        {
            Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
            CampSafetyTests.Threat(session: session, id: "hostile-1",
                    x: CampOrderTests.Relative(session: session, x: -60_000));
        },
    ];

    private static int? Number(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        return value.ValueKind == JsonValueKind.Null ? null : value.GetInt32();
    }

    private static decimal? Exact(JsonElement row, string name)
    {
        JsonElement value = row.GetProperty(propertyName: name);
        return value.ValueKind == JsonValueKind.Null ? null : value.GetDecimal();
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session, long sequence,
            JsonElement request)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (SurvivorsMeleeTests.Owner, 1, sequence), kind: "camp-clear", request: request);
    }

    /// <summary>Submits each row's terms: blocked rows keep the revision, the accepted row commits once.</summary>
    private static void Mirror(FoundationSession session, CampActionEligibility[] rows)
    {
        long sequence = 0;
        foreach (CampActionEligibility row in rows)
        {
            sequence++;
            long revision = session.Snapshot.Revision;
            (CampActionStatus, bool) result = Clear(session: session, sequence: sequence,
                    site: row.TargetId.ShouldNotBeNull(), price: row.Price.ShouldNotBeNull());
            result.ShouldBe(expected: (row.Status, false), customMessage: row.TargetId);
            session.Snapshot.Revision.ShouldBe(expected: row.Status == CampActionStatus.Accepted ? revision + 1
                    : revision);
            if (row.Status == CampActionStatus.Accepted)
            {
                ClearRows(session: session).Single(predicate: item => Same(left: item.TargetId, right: row.TargetId))
                        .Status.ShouldBe(expected: CampActionStatus.OrderInProgress);
            }
        }
    }

    /// <summary>Malformed camp-clear requests are invalid actions that charge nothing.</summary>
    private static void Malformed()
    {
        string[] requests =
        [
            "{}", """{"Site":"left.clearing.1","Price":15,"Extra":1}""",
            """{"Site":"left.clearing.1","Site":"left.clearing.1","Price":15}""",
            """{"Site":"left.clearing.1","Price":"15"}""", """{"Site":"left.clearing.1","Price":15.5}""",
            """{"Site":" ","Price":15}""", "{\"Site\":\"" + new string(c: 'x', count: 129) + "\",\"Price\":15}",
        ];
        FoundationSession session = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        RunPublication before = Root(session: session);
        long carried = CampPaymentTests.Carried(session: session);
        long sequence = 0;
        foreach (string text in requests)
        {
            sequence++;
            using var request = JsonDocument.Parse(json: text);
            (CampActionStatus, bool) result = RunCampActions.Submit(session: session,
                    controller: SurvivorsMeleeTests.Control(), sequence: sequence, kind: "camp-clear",
                    request: request.RootElement);
            result.ShouldBe(expected: (CampActionStatus.InvalidAction, false), customMessage: text);
            Root(session: session).ShouldBeSameAs(expected: before);
            CampPaymentTests.Carried(session: session).ShouldBe(expected: carried);
        }
    }

    /// <summary>
    /// Proves that payment and partial work unlock nothing, and that the completing Step publishes Cleared, the
    /// OrderCompleted event and the Accepted camp-build row of left.wall.2 together.
    /// </summary>
    private static void PaidThenUnlocked()
    {
        FoundationSession session = Camp(contactX: -50_000);
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        RunPublication before = Root(session: session);
        Clear(session: session, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: CampActionStatus.Accepted);
        CampRecruitTests.NewEvents(before: before, after: Root(session: session)).ShouldBe(expected:
                [(CampEventKind.OrderAccepted, First), (CampEventKind.Payment, SurvivorsMeleeTests.Owner)]);
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: CampActionStatus.TreesBlock);
        CampSafetyTests.Seed(session: session, edit: root => Order(root: root, id: First)["WorkDone"] = 29);
        RunPublication working = Root(session: session);
        Clearing(session: session, id: First).Cleared.ShouldBeFalse();
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = Root(session: session);
        RunCampTerritory.Find(state: root.Camp.Territory, id: First).ShouldNotBeNull().Cleared.ShouldBeTrue();
        CampRecruitTests.NewEvents(before: working, after: root).ShouldContain(
                expected: (CampEventKind.OrderCompleted, First));
        RunSurvivor owner = CampSafetyTests.Find(root: root, id: SurvivorsMeleeTests.Owner);
        RunCampActions.Eligibilities(root: root, actor: owner)
                .Single(predicate: row => Same(left: row.Kind, right: "camp-build")
                        && Same(left: row.TargetId, right: "left.wall.2")).Status
                .ShouldBe(expected: CampActionStatus.Accepted);
    }

    /// <summary>A destroyedPortals start reads TreesBlock until left.clearing.2 is cleared, then Accepted.</summary>
    private static void PortalThenClearing()
    {
        FoundationSession session = CampOrderTests.Authored(contactX: -155_000, destroyedPortals: ["left.portal.1"]);
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: CampActionStatus.TreesBlock);
        SeedOrder(session: session, id: "left.clearing.2", paid: 25, workTotal: 45, workDone: 0, tier: 2);
        Finish(session: session, clearings: [("left.clearing.2", -125_000)]);
        Clearing(session: session, id: "left.clearing.2").Cleared.ShouldBeTrue();
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
    }

    /// <summary>A cleared left.clearing.2 reads PortalBlocks until a restore makes left.portal.1 inactive.</summary>
    private static void ClearingThenPortal()
    {
        FoundationSession session = CampOrderTests.Authored(contactX: -155_000);
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        CampSafetyTests.Seed(session: session, edit: root =>
                CampSafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true);
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: CampActionStatus.PortalBlocks);
        CampSafetyTests.Seed(session: session, edit: root => CampSeamTests.Rows(root: root,
                section: "Territory", name: "Portals").Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(),
                        right: "left.portal.1"))["Active"] = false);
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: CampActionStatus.Accepted);
    }

    /// <summary>
    /// Steps a left.clearing.1 order from 599 500 to 600 500 ms with one worker and returns the work done: only
    /// the daylight counts, also when a completed living wall at -75 u makes the clearing interior.
    /// </summary>
    private static decimal Nightfall(bool wall)
    {
        FoundationSession session = Camp(contactX: -50_000);
        if (wall)
        {
            CampOrderTests.AddDefense(session: session, defense: new WorldDefense(id: "left.wall.2",
                    contact: new WorldPoint(x: -75_000, y: 0), completed: true, living: true, isWall: true));
        }

        CampSafetyTests.StepTo(session: session, elapsed: 599_500);
        SeedOrder(session: session, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        session.Step(elapsedMilliseconds: 1000);
        return Clearing(session: session, id: First).Order.ShouldNotBeNull().WorkDone;
    }

    /// <summary>
    /// Works a bought left.clearing.1 with survivor-02 for 2 s, interrupts it with a Danger record for 1 s and lets
    /// survivor-03 finish the same order; returns the events seen since the purchase.
    /// </summary>
    private static List<CampEvent> Replaced(FoundationSession session)
    {
        List<CampEvent> seen = [.. Root(session: session).Camp.Events];
        SiteOrder bought = Clearing(session: session, id: First).Order.ShouldNotBeNull();
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        Run(session: session, steps: 2, seen: seen);
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000,
                reason: CampInterruption.Danger);
        Run(session: session, steps: 1, seen: seen);
        SiteOrder paused = Clearing(session: session, id: First).Order.ShouldNotBeNull();
        (paused.WorkDone, paused.Contributors.Length, paused.Paid, paused.AcceptedAt).ShouldBe(
                expected: (2m, 0, bought.Paid, bought.AcceptedAt));
        Work(session: session, survivorId: "survivor-03", clearingId: First, x: -50_000);
        Run(session: session, steps: 27, seen: seen);
        SiteOrder last = Clearing(session: session, id: First).Order.ShouldNotBeNull();
        (last.WorkDone, last.Paid, last.AcceptedAt).ShouldBe(expected: (29m, bought.Paid, bought.AcceptedAt));
        Run(session: session, steps: 1, seen: seen);
        seen.Where(predicate: item => item.Kind is CampEventKind.OrderAccepted or CampEventKind.OrderCompleted)
                .Select(selector: item => item.Kind)
                .ShouldBe(expected: [CampEventKind.OrderAccepted, CampEventKind.OrderCompleted]);
        seen.Count(predicate: item => item.Kind == CampEventKind.Payment).ShouldBe(expected: 1);
        return seen;
    }

    /// <summary>
    /// Races the Step that completes a seeded left.clearing.1 order against camp-build at left.wall.2: before the
    /// completion the build is refused without charge, after it the build commits, ordered by event sequence.
    /// </summary>
    private static async Task BuildRace()
    {
        FoundationSession session = Camp(contactX: -50_000);
        SeedOrder(session: session, id: First, paid: 15, workTotal: 30, workDone: 29, tier: 1);
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        CampRecruitTests.Place(session: session, id: SurvivorsMeleeTests.Owner,
                position: CampOrderTests.Relative(session: session, x: -75_000));
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        RunPublication before = Root(session: session);
        Task<(CampActionStatus, bool)> build = Task.Run(function: () => CampOrderTests.Build(session: session,
                sequence: 1, site: "left.wall.2", price: 20), cancellationToken: TestContext.Current.CancellationToken);
        var step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                cancellationToken: TestContext.Current.CancellationToken);
        await Task.WhenAll(step, build);
        (CampActionStatus status, bool replayed) = await build;
        (CampEventKind kind, string subject)[] events = CampRecruitTests.NewEvents(before: before,
                after: Root(session: session));
        int completed = Array.IndexOf(array: events, value: (CampEventKind.OrderCompleted, First));
        completed.ShouldBeGreaterThanOrEqualTo(expected: 0);
        Clearing(session: session, id: First).Cleared.ShouldBeTrue();
        int paid = Array.FindIndex(array: events, match: item => item.kind == CampEventKind.Payment);
        if (status == CampActionStatus.Accepted)
        {
            paid.ShouldBeGreaterThan(expected: completed);
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
            CampOrderTests.Structure(session: session, id: "left.wall.2").Order.ShouldNotBeNull();
            return;
        }

        (status, replayed).ShouldBe(expected: (CampActionStatus.TreesBlock, false));
        paid.ShouldBe(expected: -1);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 20);
        CampOrderTests.Structure(session: session, id: "left.wall.2").Order.ShouldBeNull();
    }

    private static void Run(FoundationSession session, int steps, List<CampEvent> seen)
    {
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            long last = seen.Count == 0 ? 0 : seen[^1].Sequence;
            seen.AddRange(collection: Root(session: session).Camp.Events.Where(predicate: item =>
                    item.Sequence > last));
        }
    }

    /// <summary>Reads the public Plants rows: ID, food, X and stock.</summary>
    private static (string id, string food, long x, int stock)[] Plants(FoundationSession session)
    {
        (_, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return [.. world.GetProperty(propertyName: "Plants").EnumerateArray().Select(selector: row => (
                row.GetProperty(propertyName: "Id").GetString() ?? string.Empty,
                row.GetProperty(propertyName: "Food").GetString() ?? string.Empty,
                row.GetProperty(propertyName: "X").GetInt64(), row.GetProperty(propertyName: "Stock").GetInt32()))];
    }

    /// <summary>Describes every item (ID, definition, quantity) and the next item ID.</summary>
    private static (string items, long next) Items(FoundationSession session)
    {
        RunInventory inventory = session.Inventory;
        return (string.Join(separator: ';', values: inventory.Items.OrderBy(keySelector: item => item.Id)
                .Select(selector: item => FormattableString.Invariant(
                        formattable: $"{item.Id}:{item.DefinitionId}:{item.Quantity}"))), inventory.NextItemId);
    }

    /// <summary>Describes every clearing except left.clearing.1: cleared flag and order terms.</summary>
    private static string Others(FoundationSession session)
    {
        return string.Join(separator: ';', values: Root(session: session).Camp.Territory.Clearings
                .Where(predicate: item => !Same(left: item.Id, right: First))
                .Select(selector: item => FormattableString.Invariant(formattable:
                        $"{item.Id}:{item.Cleared}:{(item.Order is { } order ? CampOrderTests.Terms(order: order)
                                .ToString() : "none")}")));
    }

    private static void Blocked(FoundationSession session, string site, int price, CampActionStatus expected,
            long sequence = 1, int money = 40)
    {
        if (CampPaymentTests.Carried(session: session) == 0)
        {
            _ = CampRecruitTests.Fund(session: session, amount: money);
        }

        long carried = CampPaymentTests.Carried(session: session);
        RunPublication before = Root(session: session);
        Clear(session: session, sequence: sequence, site: site, price: price).ShouldBe(expected: (expected, false),
                customMessage: site + " " + expected);
        Root(session: session).ShouldBeSameAs(expected: before);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }
}

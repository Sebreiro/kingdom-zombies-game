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

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves paid tree clearing: one priced camp-clear command per clearing, worker-second accrual in the camp tick,
/// completion once and the wall and tower pair it opens only through the shared site access rule.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07ClearingTests
{
    /// <summary>A player among a clearing's trees buys it with one priced command that commits once.</summary>
    [Fact]
    public void ClearTracer_FirstClearing_StartsPaidOrder()
    {
        FoundationSession session = Camp(contactX: -50_000);
        RunInventory.Item money = Phase07RecruitTests.Fund(session: session, amount: 40);
        FoundationSession.RunPublication before = Root(session: session);
        RunCampActions.Eligibility[] rows = ClearRows(session: session);
        rows.Single(predicate: row => Same(left: row.TargetId, right: First)).ShouldBe(expected:
                new RunCampActions.Eligibility(kind: "camp-clear", targetId: First, price: 15,
                        status: RunCamp.Status.Accepted));
        rows.Single(predicate: row => Same(left: row.TargetId, right: "left.clearing.2")).Status
                .ShouldBe(expected: RunCamp.Status.OutOfReach);
        rows.Single(predicate: row => Same(left: row.TargetId, right: "right.clearing.1")).Status
                .ShouldBe(expected: RunCamp.Status.OutOfReach);
        (string status, bool replayed, long revision) = Dispatch(session: session, sequence: 1,
                request: Request(site: First, price: 15));
        (status, replayed, revision).ShouldBe(expected: ("Accepted", false, before.Snapshot.Revision + 1));
        RunCampTerritory.Clearing clearing = Clearing(session: session, id: First);
        clearing.Cleared.ShouldBeFalse();
        RunCampSites.Order order = clearing.Order.ShouldNotBeNull();
        Phase07OrderTests.Terms(order: order).ShouldBe(expected: (RunCampSites.OrderKind.Clearing, 1, 15,
                (decimal?)30m, 0m, string.Empty, before.ElapsedMilliseconds));
        session.Inventory.Find(itemId: money.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 25);
        Phase07RecruitTests.NewEvents(before: before, after: Root(session: session)).ShouldBe(expected:
                [(RunCamp.EventKind.OrderAccepted, First), (RunCamp.EventKind.Payment, Phase06MeleeTests.Owner)]);
        SiteRow(session: session, id: First).ShouldBe(expected: ("Clearing", "Unbuilt", "Clearing", 1, 0m, 30m, 0));
        ClearRows(session: session).Single(predicate: row => Same(left: row.TargetId, right: First)).Status
                .ShouldBe(expected: RunCamp.Status.OrderInProgress);
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Terms(order: Clearing(session: session, id: First).Order.ShouldNotBeNull())
                .ShouldBe(expected: Phase07OrderTests.Terms(order: order));
        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: RunCamp.Status.TreesBlock);
    }

    /// <summary>Every blocked camp-clear returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Clear_BlockedRequests_RejectWithoutCharge()
    {
        Blocked(session: Camp(contactX: RunPopulation.StartingPosition), site: First, price: 15,
                expected: RunCamp.Status.OutOfReach);
        foreach (string site in new[] { "left.clearing.9", "left.wall.2", RunCampSites.MainId })
        {
            Blocked(session: Camp(contactX: -50_000), site: site, price: 15, expected: RunCamp.Status.NotEligible);
        }

        FoundationSession cleared = Camp(contactX: -50_000);
        Phase07SafetyTests.Seed(session: cleared, edit: root =>
                Phase07SafetyTests.Clearing(root: root, id: First)["Cleared"] = true);
        Blocked(session: cleared, site: First, price: 15, expected: RunCamp.Status.NotEligible);
        FoundationSession ordered = Camp(contactX: -50_000);
        _ = Phase07RecruitTests.Fund(session: ordered, amount: 40);
        Clear(session: ordered, sequence: 1, site: First, price: 15).ShouldBe(expected: (RunCamp.Status.Accepted,
                false));
        Blocked(session: ordered, site: First, price: 15, expected: RunCamp.Status.OrderInProgress, sequence: 2);
        Blocked(session: Phase07OrderTests.Authored(contactX: -125_000), site: "left.clearing.2", price: 25,
                expected: RunCamp.Status.PortalBlocks);
        FoundationSession open = Phase07OrderTests.Authored(contactX: -125_000, destroyedPortals: ["left.portal.1"]);
        _ = Phase07RecruitTests.Fund(session: open, amount: 25);
        Clear(session: open, sequence: 1, site: "left.clearing.2", price: 25).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
        Blocked(session: Camp(contactX: -50_000), site: First, price: 14, expected: RunCamp.Status.StaleQuote);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 16, expected: RunCamp.Status.StaleQuote);
        Blocked(session: Camp(contactX: -125_000), site: "left.clearing.2", price: 15,
                expected: RunCamp.Status.StaleQuote);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 15, expected: RunCamp.Status.InsufficientMoney,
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
            _ = Phase07RecruitTests.Fund(session: session, amount: money);
            RunCampActions.Eligibility[] rows = ClearRows(session: session);
            rows.Select(selector: row => row.TargetId).ShouldBe(expected: Ids);
            rows.Select(selector: row => row.Price ?? 0).ShouldBe(expected: prices);
            Mirror(session: session, rows: rows);
        }

        FoundationSession cleared = Camp(contactX: -50_000);
        Phase07SafetyTests.Seed(session: cleared, edit: root =>
                Phase07SafetyTests.Clearing(root: root, id: First)["Cleared"] = true);
        ClearRows(session: cleared).Select(selector: row => row.TargetId).ShouldBe(expected: Ids.Skip(count: 1));
        FoundationSession plain = Phase07OrderTests.Plain(contactX: -50_000);
        ClearRows(session: plain).ShouldBeEmpty();
        RunCampActions.Eligibilities(root: Root(session: cleared), actor: Phase06MeleeTests.Survivor(session: cleared))
                .Select(selector: row => (row.Kind, row.TargetId)).Distinct().Count()
                .ShouldBe(expected: RunCampActions.Eligibilities(root: Root(session: cleared),
                        actor: Phase06MeleeTests.Survivor(session: cleared)).Length);
    }

    /// <summary>Three seeded workers clear a bought clearing in ten seconds; only then its site pair opens.</summary>
    [Fact]
    public void ClearingWork_SeededWorkers_UnlockTheSitePair()
    {
        FoundationSession session = Camp(contactX: -50_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 60);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (RunCamp.Status.Accepted,
                false));
        foreach (string worker in Phase07OrderTests.Crew)
        {
            Work(session: session, survivorId: worker, clearingId: First, x: -50_000);
        }

        for (int step = 0; step < 9; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        RunCampTerritory.Clearing working = Clearing(session: session, id: First);
        working.Cleared.ShouldBeFalse();
        RunCampSites.Order order = working.Order.ShouldNotBeNull();
        (order.WorkDone, order.Contributors.Length).ShouldBe(expected: (27m, 3));
        SiteRow(session: session, id: First).ShouldBe(expected: ("Clearing", "Unbuilt", "Clearing", 1, 27m, 30m, 3));
        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: RunCamp.Status.TreesBlock);
        session.Step(elapsedMilliseconds: 1000);
        RunCampTerritory.Clearing cleared = Clearing(session: session, id: First);
        (cleared.Cleared, cleared.Order).ShouldBe(expected: (true, null));
        Phase07OrderTests.OrderEvents(session: session).ShouldBe(expected:
                [(RunCamp.EventKind.OrderAccepted, First), (RunCamp.EventKind.OrderCompleted, First)]);
        SiteRow(session: session, id: First).ShouldBe(expected: ("Clearing", "Completed", null, null, null, null, 0));
        BuildStatus(session: session, site: "left.tower.2", contactX: -71_000)
                .ShouldBe(expected: RunCamp.Status.Accepted);
        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: RunCamp.Status.Accepted);
        Phase07OrderTests.Build(session: session, sequence: 2, site: "left.wall.2", price: 20)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07OrderTests.RoundTrip(session: session);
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
            ("ORDER_KIND", root => Order(root: root, id: First)["Kind"] = (int)RunCampSites.OrderKind.Construction),
            ("ORDER_KIND", root => Order(root: root, id: First)["WorkTotal"] = null),
            ("CLEARING_UNKNOWN", root => Phase07SafetyTests.Clearing(root: root, id: First)["Id"] = "left.clearing.9"),
            ("CLEARING", root => Phase07SafetyTests.Clearing(root: root, id: First)["Cleared"] = true),
            ("ORDER", root => Order(root: root, id: First)["WorkDone"] = 31),
            ("ORDER", root => Order(root: root, id: First)["Contributors"] = new JsonArray("nobody")),
        ];
        foreach ((string problem, Action<JsonObject> edit) in edits)
        {
            JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
            edit(obj: changes);
            FoundationSession.RunPublication before = Root(session: session);
            session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: changes.ToJsonString()),
                    error: out string? error).ShouldBeFalse(customMessage: problem);
            error.ShouldNotBeNull().ShouldEndWith(expected: "_" + problem, customMessage: error);
            Root(session: session).ShouldBeSameAs(expected: before);
            session.CaptureRunSnapshot().ShouldBe(expected: baseline);
        }
    }

    /// <summary>Clearing rows report counted workers and why a paid clearing nobody works is waiting.</summary>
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
        Phase07SafetyTests.StepTo(session: night, elapsed: 599_500);
        Waiting(session: night, id: First).ShouldBe(expected: "Worker");
        night.Step(elapsedMilliseconds: 1000);
        Waiting(session: night, id: First).ShouldBe(expected: "Night");
        FoundationSession danger = Camp(contactX: -50_000);
        SeedOrder(session: danger, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        Phase07SafetyTests.Threat(session: danger, id: "hostile-1",
                x: Phase07OrderTests.Relative(session: danger, x: -40_000));
        Waiting(session: danger, id: First).ShouldBe(expected: "Danger");
        FoundationSession route = Phase07OrderTests.Authored(contactX: RunPopulation.StartingPosition);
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
            FoundationSession session = Phase07OrderTests.Authored(contactX: -125_000, destroyedPortals: destroyed);
            _ = Phase07RecruitTests.Fund(session: session, amount: 100);
            bool second = destroyed.Length >= 1;
            bool third = destroyed.Length >= 2;
            Clear(session: session, sequence: 1, site: "left.clearing.2", price: 25).status.ShouldBe(
                    expected: second ? RunCamp.Status.Accepted : RunCamp.Status.PortalBlocks);
            Phase07RecruitTests.Place(session: session, id: Phase06MeleeTests.Owner,
                    position: Phase07OrderTests.Relative(session: session, x: -215_000));
            Clear(session: session, sequence: 2, site: "left.clearing.3", price: 35).status.ShouldBe(
                    expected: third ? RunCamp.Status.Accepted : RunCamp.Status.PortalBlocks);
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
            RunCamp.Status inner = second ? RunCamp.Status.Accepted : RunCamp.Status.TreesBlock;
            RunCamp.Status outer = third ? RunCamp.Status.Accepted : RunCamp.Status.TreesBlock;
            foreach ((string site, long x, RunCamp.Status expected) in new[]
                    {
                        ("left.wall.3", -155_000L, inner), ("left.tower.3", -151_000L, inner),
                        ("left.wall.4", -245_000L, outer), ("left.tower.4", -241_000L, outer),
                        ("right.wall.2", 75_000L, RunCamp.Status.TreesBlock),
                        ("right.tower.2", 71_000L, RunCamp.Status.TreesBlock),
                    })
            {
                BuildStatus(session: session, site: site, contactX: x).ShouldBe(expected: expected,
                        customMessage: site + " " + destroyed.Length);
            }
        }

        var fixture = FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host",
                actorId: "actor", read: Phase06LoadTests.Resource, fixture: "camp-portal");
        _ = Phase07RecruitTests.Fund(session: fixture, amount: 60);
        Phase07RecruitTests.Place(session: fixture, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: fixture, x: 125_000));
        Clear(session: fixture, sequence: 1, site: "right.clearing.2", price: 25).ShouldBe(
                expected: (RunCamp.Status.PortalBlocks, false));
        Phase07RecruitTests.Place(session: fixture, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: fixture, x: -125_000));
        Clear(session: fixture, sequence: 2, site: "left.clearing.2", price: 25).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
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
            Blocked(session: Camp(contactX: x), site: id, price: price - 1, expected: RunCamp.Status.StaleQuote);
            Blocked(session: Camp(contactX: x), site: id, price: price + 1, expected: RunCamp.Status.StaleQuote);
            Blocked(session: Camp(contactX: x), site: id, price: price, expected: RunCamp.Status.InsufficientMoney,
                    money: price - 1);
            FoundationSession session = Camp(contactX: x);
            _ = Phase07RecruitTests.Fund(session: session, amount: price);
            long elapsed = Root(session: session).ElapsedMilliseconds;
            Clear(session: session, sequence: 1, site: id, price: price).ShouldBe(
                    expected: (RunCamp.Status.Accepted, false), customMessage: id);
            Phase07OrderTests.Terms(order: Clearing(session: session, id: id).Order.ShouldNotBeNull()).ShouldBe(
                    expected: (RunCampSites.OrderKind.Clearing, ordinal, price, (decimal?)total, 0m, string.Empty,
                            elapsed), customMessage: id);
            Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        }

        FoundationSession reach = Camp(contactX: -50_000);
        Phase07RecruitTests.Place(session: reach, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: reach, x: -43_999));
        Blocked(session: reach, site: First, price: 15, expected: RunCamp.Status.OutOfReach);
        Phase07RecruitTests.Place(session: reach, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: reach, x: -44_000));
        Clear(session: reach, sequence: 2, site: First, price: 15).ShouldBe(expected: (RunCamp.Status.Accepted,
                false));
        SeedOrder(session: reach, id: First, paid: 15, workTotal: 30, workDone: 29.998m, tier: 1);
        Work(session: reach, survivorId: "survivor-02", clearingId: First, x: -50_000);
        reach.Step(elapsedMilliseconds: 1);
        RunCampTerritory.Clearing short1 = Clearing(session: reach, id: First);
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
        _ = Phase07RecruitTests.Fund(session: first, amount: 60);
        BuildStatus(session: first, site: "left.wall.1", contactX: -25_000).ShouldBe(expected: RunCamp.Status.Accepted);
        BuildStatus(session: first, site: "left.tower.1", contactX: -21_000)
                .ShouldBe(expected: RunCamp.Status.Accepted);
        FoundationSession session = Camp(contactX: -50_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 60);
        Clear(session: session, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: RunCamp.Status.Accepted);
        string others = Others(session: session);
        Finish(session: session, clearings: [(First, -50_000)]);
        Clearing(session: session, id: First).Cleared.ShouldBeTrue();
        Others(session: session).ShouldBe(expected: others);
        foreach ((string site, long x, RunCamp.Status expected) in new[]
                {
                    ("left.wall.2", -75_000L, RunCamp.Status.Accepted), ("left.tower.2", -71_000L,
                            RunCamp.Status.Accepted),
                    ("left.wall.3", -155_000L, RunCamp.Status.TreesBlock), ("left.tower.3", -151_000L,
                            RunCamp.Status.TreesBlock),
                    ("right.wall.2", 75_000L, RunCamp.Status.TreesBlock), ("right.tower.2", 71_000L,
                            RunCamp.Status.TreesBlock),
                })
        {
            BuildStatus(session: session, site: site, contactX: x).ShouldBe(expected: expected, customMessage: site);
        }

        FoundationSession authored = Phase07OrderTests.Authored(contactX: -50_000);
        authored.Step(elapsedMilliseconds: 1000);
        (string id, string food, long x, int stock)[] plants = Plants(session: authored);
        plants.ShouldContain(expected: ("left.berry.2", "IT-08", -50_000L, 8));
        _ = Phase07RecruitTests.Fund(session: authored, amount: 15);
        Clear(session: authored, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: RunCamp.Status.Accepted);
        Finish(session: authored, clearings: [(First, -50_000)]);
        Clearing(session: authored, id: First).Cleared.ShouldBeTrue();
        Plants(session: authored).ShouldBe(expected: plants);
        FoundationSession behind = Phase07OrderTests.Authored(contactX: -155_000);
        Phase07SafetyTests.Seed(session: behind, edit: root =>
        {
            Phase07SafetyTests.Clearing(root: root, id: First)["Cleared"] = true;
            Phase07SafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true;
        });
        _ = Phase07RecruitTests.Fund(session: behind, amount: 60);
        BuildStatus(session: behind, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: RunCamp.Status.PortalBlocks);
        BuildStatus(session: behind, site: "left.tower.3", contactX: -151_000)
                .ShouldBe(expected: RunCamp.Status.PortalBlocks);
        BuildStatus(session: behind, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: RunCamp.Status.Accepted);
        BuildStatus(session: behind, site: "left.tower.2", contactX: -71_000)
                .ShouldBe(expected: RunCamp.Status.Accepted);
    }

    /// <summary>
    /// E105: completing a clearing mints no item, an order nobody may work keeps its payment and progress, Step(0)
    /// accrues nothing, and requests without a clearable target are rejected without charge.
    /// </summary>
    [Fact]
    public void Phase07_E105_ClearingMintsNothingAndIdleOrdersKeepPayment()
    {
        FoundationSession session = Camp(contactX: -50_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 40);
        Clear(session: session, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: RunCamp.Status.Accepted);
        (string items, long next) before = Items(session: session);
        Finish(session: session, clearings: [(First, -50_000)]);
        Clearing(session: session, id: First).Cleared.ShouldBeTrue();
        Items(session: session).ShouldBe(expected: before);
        foreach (Action<FoundationSession> idle in Idle)
        {
            FoundationSession ordered = Camp(contactX: -50_000);
            SeedOrder(session: ordered, id: First, paid: 15, workTotal: 30, workDone: 4, tier: 1);
            RunCampSites.Order seeded = Clearing(session: ordered, id: First).Order.ShouldNotBeNull();
            idle(obj: ordered);
            for (int step = 0; step < 3; step++)
            {
                ordered.Step(elapsedMilliseconds: 1000);
            }

            RunCampSites.Order kept = Clearing(session: ordered, id: First).Order.ShouldNotBeNull();
            (kept.Paid, kept.WorkDone, kept.AcceptedAt, kept.Contributors.Length).ShouldBe(
                    expected: (seeded.Paid, seeded.WorkDone, seeded.AcceptedAt, 0));
            SiteRow(session: ordered, id: First).workers.ShouldBe(expected: 0);
        }

        FoundationSession paused = Camp(contactX: -50_000);
        SeedOrder(session: paused, id: First, paid: 15, workTotal: 30, workDone: 4, tier: 1);
        Work(session: paused, survivorId: "survivor-02", clearingId: First, x: -50_000);
        paused.Step(elapsedMilliseconds: 0);
        Clearing(session: paused, id: First).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 4);
        FoundationSession plain = Phase07OrderTests.Plain(contactX: -50_000);
        ClearRows(session: plain).ShouldBeEmpty();
        Blocked(session: plain, site: First, price: 15, expected: RunCamp.Status.NotEligible);
        Blocked(session: session, site: First, price: 15, expected: RunCamp.Status.NotEligible, sequence: 2);
        ClearRows(session: session).Count(predicate: row => Same(left: row.TargetId, right: First))
                .ShouldBe(expected: 0);
        long carried = Phase07PaymentTests.Carried(session: session);
        FoundationSession.RunPublication unchanged = Root(session: session);
        using var empty = JsonDocument.Parse(json: "{}");
        RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: 3,
                kind: "camp-clear", request: empty.RootElement).ShouldBe(expected: (RunCamp.Status.InvalidAction,
                false));
        Root(session: session).ShouldBeSameAs(expected: unchanged);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: carried);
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
        Phase07RecruitTests.Place(session: ordered, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: ordered, x: -60_000));
        Blocked(session: ordered, site: First, price: 14, expected: RunCamp.Status.OutOfReach, money: 1);
        Phase07RecruitTests.Place(session: ordered, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: ordered, x: -50_000));
        Blocked(session: ordered, site: First, price: 14, expected: RunCamp.Status.OrderInProgress, sequence: 2);
        FoundationSession cleared = Phase07OrderTests.Authored(contactX: -125_000);
        Phase07SafetyTests.Seed(session: cleared, edit: root =>
                Phase07SafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true);
        Blocked(session: cleared, site: "left.clearing.2", price: 14, expected: RunCamp.Status.NotEligible, money: 1);
        Blocked(session: Phase07OrderTests.Authored(contactX: -125_000), site: "left.clearing.2", price: 14,
                expected: RunCamp.Status.PortalBlocks, money: 1);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 14, expected: RunCamp.Status.StaleQuote,
                money: 1);
        Blocked(session: Camp(contactX: -50_000), site: First, price: 15, expected: RunCamp.Status.InsufficientMoney,
                money: 1);
        PaidThenUnlocked();
        FoundationSession together = Camp(contactX: 0);
        foreach ((string id, decimal total, int tier) in new[] { ("right.clearing.1", 30m, 1),
                ("left.clearing.2", 45m, 2), (First, 30m, 1) })
        {
            SeedOrder(session: together, id: id, paid: 15, workTotal: total, workDone: 0, tier: tier);
        }

        FoundationSession.RunPublication start = Root(session: together);
        Finish(session: together, clearings: [(First, -50_000), ("left.clearing.2", -125_000),
            ("right.clearing.1", 50_000)]);
        Phase07RecruitTests.NewEvents(before: start, after: Root(session: together)).Where(predicate: item =>
                item.kind == RunCamp.EventKind.OrderCompleted).ShouldBe(expected:
                [(RunCamp.EventKind.OrderCompleted, First), (RunCamp.EventKind.OrderCompleted, "left.clearing.2"),
                    (RunCamp.EventKind.OrderCompleted, "right.clearing.1")]);
        PortalThenClearing();
        ClearingThenPortal();
    }

    /// <summary>
    /// E107: clearing work accrues in exact decimal worker-seconds from the captured total, capped at three workers,
    /// split at nightfall for an exterior clearing, and captured terms and integer prices survive restore.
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
        RunCampSites.Order counted = Clearing(session: crowd, id: First).Order.ShouldNotBeNull();
        (counted.WorkDone, string.Join(separator: ',', values: counted.Contributors)).ShouldBe(
                expected: (0.75m, "survivor-02,survivor-03,survivor-04"));
        Nightfall(wall: false).ShouldBe(expected: 0.5m);
        Nightfall(wall: true).ShouldBe(expected: 1.0m);
        FoundationSession kept = Camp(contactX: -50_000);
        SeedOrder(session: kept, id: First, paid: 15, workTotal: 30, workDone: 12.345m, tier: 1);
        Phase07OrderTests.RoundTrip(session: kept);
        RunCampSites.Order restored = Clearing(session: kept, id: First).Order.ShouldNotBeNull();
        (restored.WorkDone, restored.WorkTotal, restored.Paid).ShouldBe(expected: (12.345m, (decimal?)30m, 15));
        JsonNode paid = Order(root: JsonNode.Parse(utf8Json: kept.CaptureRunSnapshot()).ShouldNotBeNull().AsObject(),
                id: First)["Paid"].ShouldNotBeNull();
        paid.ToJsonString().ShouldBe(expected: "15");
        FoundationSession priced = Camp(contactX: -50_000);
        _ = Phase07RecruitTests.Fund(session: priced, amount: 40);
        FoundationSession.RunPublication before = Root(session: priced);
        long sequence = 0;
        foreach (string text in new[] { """{"Site":"left.clearing.1","Price":15.5}""",
                """{"Site":"left.clearing.1","Price":"15"}""" })
        {
            sequence++;
            using var request = JsonDocument.Parse(json: text);
            (RunCamp.Status status, bool _) = RunCampActions.Submit(session: priced,
                    controller: Phase06MeleeTests.Control(), sequence: sequence, kind: "camp-clear",
                    request: request.RootElement);
            status.ShouldBe(expected: RunCamp.Status.InvalidAction, customMessage: text);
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
        _ = Phase07RecruitTests.Fund(session: session, amount: 40);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (RunCamp.Status.Accepted,
                false));
        FoundationSession.RunPublication accepted = Root(session: session);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (RunCamp.Status.Accepted,
                true));
        Root(session: session).ShouldBeSameAs(expected: accepted);
        Phase07OrderTests.RoundTrip(session: session);
        Clear(session: session, sequence: 1, site: First, price: 15).ShouldBe(expected: (RunCamp.Status.Accepted,
                true));
        Blocked(session: session, site: First, price: 15, expected: RunCamp.Status.OrderInProgress, sequence: 2);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 25);
        List<RunCamp.Event> seen = Replaced(session: session);
        Run(session: session, steps: 3, seen: seen);
        (seen.Count(predicate: item => item.Kind == RunCamp.EventKind.OrderCompleted),
                Clearing(session: session, id: First).Cleared, Clearing(session: session, id: First).Order)
                .ShouldBe(expected: (1, true, null));
        Phase07OrderTests.RoundTrip(session: session);
        Blocked(session: session, site: First, price: 15, expected: RunCamp.Status.NotEligible, sequence: 3);
        FoundationSession near = Camp(contactX: -50_000);
        SeedOrder(session: near, id: First, paid: 15, workTotal: 30, workDone: 29.5m, tier: 1);
        Work(session: near, survivorId: "survivor-02", clearingId: First, x: -50_000);
        FoundationSession twin = Phase07CampSeamTests.Load(data: near.CaptureRunSnapshot());
        Clearing(session: twin, id: First).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 29.5m);
        List<RunCamp.Event> restored = [];
        Run(session: twin, steps: 3, seen: restored);
        restored.Count(predicate: item => item.Kind == RunCamp.EventKind.OrderCompleted).ShouldBe(expected: 1);
        restored.Count(predicate: item => item.Kind == RunCamp.EventKind.Payment).ShouldBe(expected: 0);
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
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        _ = Phase07RecruitTests.Fund(session: session, amount: 15);
        _ = Phase07RecruitTests.Fund(session: session, amount: 15, owner: guestId);
        FoundationSession.RunPublication before = Root(session: session);
        (RunCamp.Status, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Clear(session: session, sequence: 1, site: First, price: 15),
                        cancellationToken: TestContext.Current.CancellationToken),
                Task.Run(function: () => Clear(session: session, sequence: 1, site: First, price: 15,
                        controller: guest), cancellationToken: TestContext.Current.CancellationToken));
        results.Count(predicate: result => result == (RunCamp.Status.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (RunCamp.Status.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == RunCamp.Status.Accepted ? Phase06MeleeTests.Owner : guestId;
        string loser = Same(left: winner, right: guestId) ? Phase06MeleeTests.Owner : guestId;
        FoundationSession.RunPublication after = Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        Clearing(session: session, id: First).Order.ShouldNotBeNull().Paid.ShouldBe(expected: 15);
        Phase07RecruitTests.NewEvents(before: before, after: after).ShouldBe(expected:
                [(RunCamp.EventKind.OrderAccepted, First), (RunCamp.EventKind.Payment, winner)]);
        Phase07PaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        Phase07PaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 15);
        string published = Phase07OrderTests.Row(session: session, id: First).GetRawText();
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Row(session: session, id: First).GetRawText().ShouldBe(expected: published);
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
        JsonObject source = JsonNode.Parse(utf8Json: Phase07OrderTests.Authored(contactX: contactX)
                .CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        JsonNode clearings = Phase07CampSeamTests.Rows(root: source, section: "Territory", name: "Clearings")
                .DeepClone();
        JsonNode[] structures = [.. Phase07CampSeamTests.Rows(root: source, section: "Sites", name: "Structures")
                .Select(selector: row => row.ShouldNotBeNull())
                .Where(predicate: row => row["Kind"].ShouldNotBeNull().GetValue<int>()
                        is (int)RunCampSites.SiteKind.Wall or (int)RunCampSites.SiteKind.Tower)
                .Select(selector: row => row.DeepClone())];
        FoundationSession session = Phase07OrderTests.Plain(contactX: contactX);
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07CampSeamTests.Section(root: root, name: "Territory")["Clearings"] = clearings;
            JsonArray rows = Phase07CampSeamTests.Rows(root: root, section: "Sites", name: "Structures");
            foreach (JsonNode row in structures)
            {
                rows.Add(item: row);
            }
        });
        return session;
    }

    /// <summary>Submits camp-clear through the local wire dispatch, or through the camp seam for a guest.</summary>
    internal static (RunCamp.Status status, bool replayed) Clear(FoundationSession session, long sequence,
            string site, int price, RunItemActions.Controller? controller = null)
    {
        JsonElement request = Request(site: site, price: price);
        if (controller is { } other)
        {
            return RunCampActions.Submit(session: session, controller: other, sequence: sequence, kind: "camp-clear",
                    request: request);
        }

        (string status, bool replayed, _) = Dispatch(session: session, sequence: sequence, request: request);
        return (Enum.Parse<RunCamp.Status>(value: status), replayed);
    }

    /// <summary>Builds the exact camp-clear request object.</summary>
    internal static JsonElement Request(string site, int price)
    {
        return JsonSerializer.SerializeToElement(value: new { Site = site, Price = price });
    }

    /// <summary>Reads one committed territory clearing.</summary>
    internal static RunCampTerritory.Clearing Clearing(FoundationSession session, string id)
    {
        return RunCampTerritory.Find(state: Root(session: session).Camp.Territory, id: id).ShouldNotBeNull();
    }

    /// <summary>Seeds a paid Clearing order on the clearing, accepted at the current elapsed time.</summary>
    internal static void SeedOrder(FoundationSession session, string id, int paid, decimal workTotal,
            decimal workDone, int tier)
    {
        long accepted = Root(session: session).ElapsedMilliseconds;
        Phase07SafetyTests.Seed(session: session, edit: root =>
                Phase07SafetyTests.Clearing(root: root, id: id)["Order"] = JsonNode.Parse(json:
                        Phase07OrderTests.OrderJson(kind: RunCampSites.OrderKind.Clearing, tier: tier, paid: paid,
                                total: workTotal, done: workDone, accepted: accepted)));
    }

    /// <summary>Places a survivor at the world x with one uninterrupted Clearing record on the clearing.</summary>
    internal static void Work(FoundationSession session, string survivorId, string clearingId, long x,
            RunCampPeople.Interruption? reason = null)
    {
        long position = Phase07OrderTests.Relative(session: session, x: x);
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07OrderTests.Work(root: root,
                survivor: survivorId, position: position, target: clearingId, reason: reason,
                kind: RunCampPeople.ActivityKind.Clearing));
    }

    /// <summary>Reads the current publication.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Lists the camp-clear eligibility rows of the local survivor.</summary>
    internal static RunCampActions.Eligibility[] ClearRows(FoundationSession session)
    {
        return [.. RunCampActions.Eligibilities(root: Root(session: session),
                actor: Phase06MeleeTests.Survivor(session: session)).Where(predicate: row =>
                        Same(left: row.Kind, right: "camp-clear"))];
    }

    /// <summary>Places the local survivor at the world x and reads the status of its camp-build row.</summary>
    internal static RunCamp.Status BuildStatus(FoundationSession session, string site, long contactX)
    {
        Phase07RecruitTests.Place(session: session, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: session, x: contactX));
        return RunCampActions.Eligibilities(root: Root(session: session),
                actor: Phase06MeleeTests.Survivor(session: session))
                .Single(predicate: row => Same(left: row.Kind, right: "camp-build") && Same(left: row.TargetId,
                        right: site)).Status;
    }

    /// <summary>Reads the kind, state and order members of one public Sites row.</summary>
    internal static (string? kind, string? state, string? order, int? tier, decimal? done, decimal? total,
            int workers) SiteRow(FoundationSession session, string id)
    {
        JsonElement row = Phase07OrderTests.Row(session: session, id: id);
        return (Phase07OrderTests.Text(row: row, name: "Kind"), Phase07OrderTests.Text(row: row, name: "State"),
                Phase07OrderTests.Text(row: row, name: "Order"), Number(row: row, name: "OrderTier"),
                Exact(row: row, name: "WorkDone"), Exact(row: row, name: "WorkTotal"),
                row.GetProperty(propertyName: "Workers").GetInt32());
    }

    /// <summary>Reads the Waiting reason of one public Sites row, or null.</summary>
    internal static string? Waiting(FoundationSession session, string id)
    {
        return Phase07OrderTests.Text(row: Phase07OrderTests.Row(session: session, id: id), name: "Waiting");
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>Gets the order object of one clearing in a parsed snapshot.</summary>
    internal static JsonObject Order(JsonObject root, string id)
    {
        return Phase07SafetyTests.Clearing(root: root, id: id)["Order"].ShouldNotBeNull().AsObject();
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

        long[] positions = [.. clearings.Select(selector: row => Phase07OrderTests.Relative(session: session,
                x: row.x))];
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            for (int index = 0; index < clearings.Count; index++)
            {
                JsonObject order = Order(root: root, id: clearings[index].id);
                order["WorkDone"] = order["WorkTotal"].ShouldNotBeNull().GetValue<decimal>() - 1;
                Phase07OrderTests.Work(root: root, survivor: Phase07OrderTests.Crew[index],
                        position: positions[index], target: clearings[index].id,
                        kind: RunCampPeople.ActivityKind.Clearing);
            }
        });
        session.Step(elapsedMilliseconds: 1000);
    }

    /// <summary>
    /// Gets the seeded worker variants that never count for left.clearing.1: a record 6.001 u away, a survivor in a
    /// non-initial role, the leased survivor-01, an interrupted record and a worker with a hostile within 12 u.
    /// </summary>
    private static ImmutableArray<Action<FoundationSession>> Idle { get; } =
    [
        session => Work(session: session, survivorId: "survivor-02", clearingId: First, x: -43_999),
        session =>
        {
            Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
            Phase07RecruitTests.Assign(session: session, role: "melee-warrior", ids: "survivor-02");
        },
        session => Work(session: session, survivorId: Phase06MeleeTests.Owner, clearingId: First, x: -50_000),
        session => Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000,
                reason: RunCampPeople.Interruption.Danger),
        session =>
        {
            Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
            Phase07SafetyTests.Threat(session: session, id: "hostile-1",
                    x: Phase07OrderTests.Relative(session: session, x: -60_000));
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
                key: (Phase06MeleeTests.Owner, 1, sequence), kind: "camp-clear", request: request);
    }

    /// <summary>Submits each row's terms: blocked rows keep the revision, the accepted row commits once.</summary>
    private static void Mirror(FoundationSession session, RunCampActions.Eligibility[] rows)
    {
        long sequence = 0;
        foreach (RunCampActions.Eligibility row in rows)
        {
            sequence++;
            long revision = session.Snapshot.Revision;
            (RunCamp.Status, bool) result = Clear(session: session, sequence: sequence,
                    site: row.TargetId.ShouldNotBeNull(), price: row.Price.ShouldNotBeNull());
            result.ShouldBe(expected: (row.Status, false), customMessage: row.TargetId);
            session.Snapshot.Revision.ShouldBe(expected: row.Status == RunCamp.Status.Accepted ? revision + 1
                    : revision);
            if (row.Status == RunCamp.Status.Accepted)
            {
                ClearRows(session: session).Single(predicate: item => Same(left: item.TargetId, right: row.TargetId))
                        .Status.ShouldBe(expected: RunCamp.Status.OrderInProgress);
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
        _ = Phase07RecruitTests.Fund(session: session, amount: 40);
        FoundationSession.RunPublication before = Root(session: session);
        long carried = Phase07PaymentTests.Carried(session: session);
        long sequence = 0;
        foreach (string text in requests)
        {
            sequence++;
            using var request = JsonDocument.Parse(json: text);
            (RunCamp.Status, bool) result = RunCampActions.Submit(session: session,
                    controller: Phase06MeleeTests.Control(), sequence: sequence, kind: "camp-clear",
                    request: request.RootElement);
            result.ShouldBe(expected: (RunCamp.Status.InvalidAction, false), customMessage: text);
            Root(session: session).ShouldBeSameAs(expected: before);
            Phase07PaymentTests.Carried(session: session).ShouldBe(expected: carried);
        }
    }

    /// <summary>
    /// Proves that payment and partial work unlock nothing, and that the completing Step publishes Cleared, the
    /// OrderCompleted event and the Accepted camp-build row of left.wall.2 together.
    /// </summary>
    private static void PaidThenUnlocked()
    {
        FoundationSession session = Camp(contactX: -50_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 40);
        FoundationSession.RunPublication before = Root(session: session);
        Clear(session: session, sequence: 1, site: First, price: 15).status.ShouldBe(
                expected: RunCamp.Status.Accepted);
        Phase07RecruitTests.NewEvents(before: before, after: Root(session: session)).ShouldBe(expected:
                [(RunCamp.EventKind.OrderAccepted, First), (RunCamp.EventKind.Payment, Phase06MeleeTests.Owner)]);
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        BuildStatus(session: session, site: "left.wall.2", contactX: -75_000)
                .ShouldBe(expected: RunCamp.Status.TreesBlock);
        Phase07SafetyTests.Seed(session: session, edit: root => Order(root: root, id: First)["WorkDone"] = 29);
        FoundationSession.RunPublication working = Root(session: session);
        Clearing(session: session, id: First).Cleared.ShouldBeFalse();
        session.Step(elapsedMilliseconds: 1000);
        FoundationSession.RunPublication root = Root(session: session);
        RunCampTerritory.Find(state: root.Camp.Territory, id: First).ShouldNotBeNull().Cleared.ShouldBeTrue();
        Phase07RecruitTests.NewEvents(before: working, after: root).ShouldContain(
                expected: (RunCamp.EventKind.OrderCompleted, First));
        RunPopulation.Survivor owner = Phase07SafetyTests.Find(root: root, id: Phase06MeleeTests.Owner);
        RunCampActions.Eligibilities(root: root, actor: owner)
                .Single(predicate: row => Same(left: row.Kind, right: "camp-build")
                        && Same(left: row.TargetId, right: "left.wall.2")).Status
                .ShouldBe(expected: RunCamp.Status.Accepted);
    }

    /// <summary>A destroyedPortals start reads TreesBlock until left.clearing.2 is cleared, then Accepted.</summary>
    private static void PortalThenClearing()
    {
        FoundationSession session = Phase07OrderTests.Authored(contactX: -155_000, destroyedPortals: ["left.portal.1"]);
        _ = Phase07RecruitTests.Fund(session: session, amount: 20);
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: RunCamp.Status.TreesBlock);
        SeedOrder(session: session, id: "left.clearing.2", paid: 25, workTotal: 45, workDone: 0, tier: 2);
        Finish(session: session, clearings: [("left.clearing.2", -125_000)]);
        Clearing(session: session, id: "left.clearing.2").Cleared.ShouldBeTrue();
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: RunCamp.Status.Accepted);
    }

    /// <summary>A cleared left.clearing.2 reads PortalBlocks until a restore makes left.portal.1 inactive.</summary>
    private static void ClearingThenPortal()
    {
        FoundationSession session = Phase07OrderTests.Authored(contactX: -155_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 20);
        Phase07SafetyTests.Seed(session: session, edit: root =>
                Phase07SafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true);
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: RunCamp.Status.PortalBlocks);
        Phase07SafetyTests.Seed(session: session, edit: root => Phase07CampSeamTests.Rows(root: root,
                section: "Territory", name: "Portals").Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(),
                        right: "left.portal.1"))["Active"] = false);
        BuildStatus(session: session, site: "left.wall.3", contactX: -155_000)
                .ShouldBe(expected: RunCamp.Status.Accepted);
    }

    /// <summary>
    /// Steps a left.clearing.1 order from 599 500 to 600 500 ms with one worker and returns the work done: exterior
    /// work stops at nightfall, and a completed living wall at -75 u makes the clearing interior.
    /// </summary>
    private static decimal Nightfall(bool wall)
    {
        FoundationSession session = Camp(contactX: -50_000);
        if (wall)
        {
            Phase07OrderTests.AddDefense(session: session, defense: new RunWorld.Defense(id: "left.wall.2",
                    contact: new RunWorld.Point(x: -75_000, y: 0), completed: true, living: true, isWall: true));
        }

        Phase07SafetyTests.StepTo(session: session, elapsed: 599_500);
        SeedOrder(session: session, id: First, paid: 15, workTotal: 30, workDone: 0, tier: 1);
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        session.Step(elapsedMilliseconds: 1000);
        return Clearing(session: session, id: First).Order.ShouldNotBeNull().WorkDone;
    }

    /// <summary>
    /// Works a bought left.clearing.1 with survivor-02 for 2 s, interrupts it with a Danger record for 1 s and lets
    /// survivor-03 finish the same order; returns the events seen since the purchase.
    /// </summary>
    private static List<RunCamp.Event> Replaced(FoundationSession session)
    {
        List<RunCamp.Event> seen = [.. Root(session: session).Camp.Events];
        RunCampSites.Order bought = Clearing(session: session, id: First).Order.ShouldNotBeNull();
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000);
        Run(session: session, steps: 2, seen: seen);
        Work(session: session, survivorId: "survivor-02", clearingId: First, x: -50_000,
                reason: RunCampPeople.Interruption.Danger);
        Run(session: session, steps: 1, seen: seen);
        RunCampSites.Order paused = Clearing(session: session, id: First).Order.ShouldNotBeNull();
        (paused.WorkDone, paused.Contributors.Length, paused.Paid, paused.AcceptedAt).ShouldBe(
                expected: (2m, 0, bought.Paid, bought.AcceptedAt));
        Work(session: session, survivorId: "survivor-03", clearingId: First, x: -50_000);
        Run(session: session, steps: 27, seen: seen);
        RunCampSites.Order last = Clearing(session: session, id: First).Order.ShouldNotBeNull();
        (last.WorkDone, last.Paid, last.AcceptedAt).ShouldBe(expected: (29m, bought.Paid, bought.AcceptedAt));
        Run(session: session, steps: 1, seen: seen);
        seen.Where(predicate: item => item.Kind is RunCamp.EventKind.OrderAccepted or RunCamp.EventKind.OrderCompleted)
                .Select(selector: item => item.Kind)
                .ShouldBe(expected: [RunCamp.EventKind.OrderAccepted, RunCamp.EventKind.OrderCompleted]);
        seen.Count(predicate: item => item.Kind == RunCamp.EventKind.Payment).ShouldBe(expected: 1);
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
        Phase07RecruitTests.Place(session: session, id: Phase06MeleeTests.Owner,
                position: Phase07OrderTests.Relative(session: session, x: -75_000));
        _ = Phase07RecruitTests.Fund(session: session, amount: 20);
        FoundationSession.RunPublication before = Root(session: session);
        Task<(RunCamp.Status, bool)> build = Task.Run(function: () => Phase07OrderTests.Build(session: session,
                sequence: 1, site: "left.wall.2", price: 20), cancellationToken: TestContext.Current.CancellationToken);
        var step = Task.Run(action: () => session.Step(elapsedMilliseconds: 1000),
                cancellationToken: TestContext.Current.CancellationToken);
        await Task.WhenAll(step, build);
        (RunCamp.Status status, bool replayed) = await build;
        (RunCamp.EventKind kind, string subject)[] events = Phase07RecruitTests.NewEvents(before: before,
                after: Root(session: session));
        int completed = Array.IndexOf(array: events, value: (RunCamp.EventKind.OrderCompleted, First));
        completed.ShouldBeGreaterThanOrEqualTo(expected: 0);
        Clearing(session: session, id: First).Cleared.ShouldBeTrue();
        int paid = Array.FindIndex(array: events, match: item => item.kind == RunCamp.EventKind.Payment);
        if (status == RunCamp.Status.Accepted)
        {
            paid.ShouldBeGreaterThan(expected: completed);
            Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
            Phase07OrderTests.Structure(session: session, id: "left.wall.2").Order.ShouldNotBeNull();
            return;
        }

        (status, replayed).ShouldBe(expected: (RunCamp.Status.TreesBlock, false));
        paid.ShouldBe(expected: -1);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 20);
        Phase07OrderTests.Structure(session: session, id: "left.wall.2").Order.ShouldBeNull();
    }

    private static void Run(FoundationSession session, int steps, List<RunCamp.Event> seen)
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
                        $"{item.Id}:{item.Cleared}:{(item.Order is { } order ? Phase07OrderTests.Terms(order: order)
                                .ToString() : "none")}")));
    }

    private static void Blocked(FoundationSession session, string site, int price, RunCamp.Status expected,
            long sequence = 1, int money = 40)
    {
        if (Phase07PaymentTests.Carried(session: session) == 0)
        {
            _ = Phase07RecruitTests.Fund(session: session, amount: money);
        }

        long carried = Phase07PaymentTests.Carried(session: session);
        FoundationSession.RunPublication before = Root(session: session);
        Clear(session: session, sequence: sequence, site: site, price: price).ShouldBe(expected: (expected, false),
                customMessage: site + " " + expected);
        Root(session: session).ShouldBeSameAs(expected: before);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }
}

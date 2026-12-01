using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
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

    internal const string First = "left.clearing.1";

    /// <summary>Gets the six DT-09 clearing IDs in ordinal order.</summary>
    internal static ImmutableArray<string> Ids { get; } =
    [
        "left.clearing.1", "left.clearing.2", "left.clearing.3", "right.clearing.1", "right.clearing.2",
        "right.clearing.3",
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

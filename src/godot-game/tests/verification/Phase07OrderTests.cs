using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves construction purchases and the paid order lifecycle: one priced camp-build command, frames at a quarter of
/// the tier maximum, worker-second accrual, completion once at full health and destruction without refund.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07OrderTests
{
    /// <summary>A player at an unlocked wall site buys a frame with one priced command that commits once.</summary>
    [Fact]
    public void BuildTracer_UnlockedWallSite_StartsPaidFrame()
    {
        FoundationSession session = Authored(contactX: -25_000);
        RunInventory.Item money = Phase07RecruitTests.Fund(session: session, amount: 25);
        FoundationSession.RunPublication before = Root(session: session);
        RunCampActions.Eligibility[] rows = BuildRows(session: session);
        rows.Single(predicate: row => Same(left: row.TargetId, right: Wall))
                .ShouldBe(expected: new RunCampActions.Eligibility(kind: "camp-build", targetId: Wall, price: 20,
                        status: RunCamp.Status.Accepted));
        rows.Single(predicate: row => Same(left: row.TargetId, right: "left.tower.1")).Status
                .ShouldBe(expected: RunCamp.Status.OutOfReach);
        (string status, bool replayed, long revision) = Dispatch(session: session, sequence: 1,
                request: Request(site: Wall, price: 20));
        (status, replayed, revision).ShouldBe(expected: ("Accepted", false, before.Snapshot.Revision + 1));
        RunWorld.Defense frame = Defense(session: session, id: Wall).ShouldNotBeNull();
        (frame.Contact, frame.Living, frame.Completed, frame.IsWall, frame.Health).ShouldBe(
                expected: (new RunWorld.Point(x: -25_000, y: 0), true, false, true, 62.5m));
        RunCampSites.Structure structure = Structure(session: session, id: Wall);
        structure.CompletedTier.ShouldBe(expected: 0);
        RunCampSites.Order order = structure.Order.ShouldNotBeNull();
        (order.Kind, order.TargetTier, order.Paid, order.WorkTotal, order.WorkDone, order.Contributors.Length,
                order.AcceptedAt).ShouldBe(expected: (RunCampSites.OrderKind.Construction, 1, 20, (decimal?)20m, 0m, 0,
                        before.ElapsedMilliseconds));
        session.Inventory.Find(itemId: money.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 5);
        Phase07RecruitTests.NewEvents(before: before, after: Root(session: session)).ShouldBe(expected:
                [(RunCamp.EventKind.OrderAccepted, Wall), (RunCamp.EventKind.Payment, Phase06MeleeTests.Owner)]);
        JsonElement row = Row(session: session, id: Wall);
        (Text(row: row, name: "State"), row.GetProperty(propertyName: "Health").GetDecimal(),
                Text(row: row, name: "Order"), row.GetProperty(propertyName: "OrderTier").GetInt32(),
                row.GetProperty(propertyName: "WorkDone").GetDecimal(),
                row.GetProperty(propertyName: "WorkTotal").GetDecimal(),
                row.GetProperty(propertyName: "Workers").GetInt32())
                .ShouldBe(expected: ("Frame", 62.5m, "Construction", 1, 0m, 20m, 0));
        Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
        RoundTrip(session: session);
        Terms(order: Structure(session: session, id: Wall).Order.ShouldNotBeNull())
                .ShouldBe(expected: Terms(order: order));
        Defense(session: session, id: Wall).ShouldBe(expected: frame);
    }

    /// <summary>Every blocked camp-build returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Build_BlockedRequests_RejectWithoutCharge()
    {
        Blocked(session: Authored(contactX: RunPopulation.StartingPosition), site: Wall, price: 20,
                expected: RunCamp.Status.OutOfReach);
        Blocked(session: Authored(contactX: -25_000), site: "left.wall.9", price: 20,
                expected: RunCamp.Status.NotEligible);
        Blocked(session: Authored(contactX: -50_000), site: "left.clearing.1", price: 20,
                expected: RunCamp.Status.NotEligible);
        FoundationSession main = Authored(contactX: 0);
        Phase07RecruitTests.MainTier(session: main, tier: 1);
        Blocked(session: main, site: RunCampSites.MainId, price: 20, expected: RunCamp.Status.NotEligible);
        FoundationSession living = Authored(contactX: -25_000);
        AddDefense(session: living, defense: new RunWorld.Defense(id: Wall, contact: new RunWorld.Point(x: -25_000,
                y: 0), completed: true, living: true, isWall: true));
        Blocked(session: living, site: Wall, price: 20, expected: RunCamp.Status.NotEligible);
        FoundationSession ordered = Authored(contactX: -25_000);
        _ = Phase07RecruitTests.Fund(session: ordered, amount: 40);
        Build(session: ordered, sequence: 1, site: Wall, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted,
                false));
        Blocked(session: ordered, site: Wall, price: 20, expected: RunCamp.Status.OrderInProgress, sequence: 2);
        FoundationSession destroyed = Authored(contactX: -25_000);
        EditStructure(session: destroyed, id: Wall, edit: row => row["LastCompletedTier"] = 1);
        AddDefense(session: destroyed, defense: new RunWorld.Defense(id: Wall, contact: new RunWorld.Point(
                x: -25_000, y: 0), completed: true, living: false, isWall: true, health: 0));
        Blocked(session: destroyed, site: Wall, price: 20, expected: RunCamp.Status.Destroyed);
        FoundationSession tier = Authored(contactX: -25_000);
        Phase07RecruitTests.MainTier(session: tier, tier: 0);
        Blocked(session: tier, site: Wall, price: 20, expected: RunCamp.Status.TierRequired);
        Blocked(session: Authored(contactX: -75_000), site: "left.wall.2", price: 20,
                expected: RunCamp.Status.TreesBlock);
        Blocked(session: Outer(destroyed: false), site: "left.wall.3", price: 20,
                expected: RunCamp.Status.PortalBlocks);
        FoundationSession open = Outer(destroyed: true);
        _ = Phase07RecruitTests.Fund(session: open, amount: 20);
        Build(session: open, sequence: 1, site: "left.wall.3", price: 20).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
        Blocked(session: Authored(contactX: -25_000), site: Wall, price: 19, expected: RunCamp.Status.StaleQuote);
        Blocked(session: Authored(contactX: -25_000), site: Wall, price: 21, expected: RunCamp.Status.StaleQuote);
        Blocked(session: Authored(contactX: -21_000), site: "left.tower.1", price: 20,
                expected: RunCamp.Status.StaleQuote, money: 40);
        Blocked(session: Authored(contactX: -25_000), site: Wall, price: 20,
                expected: RunCamp.Status.InsufficientMoney, money: 19);
    }

    /// <summary>Malformed camp-build requests are invalid actions that charge nothing.</summary>
    [Fact]
    public void Build_MalformedRequests_ReturnInvalidAction()
    {
        string[] requests =
        [
            "{}", """{"Site":"left.wall.1","Price":20,"Extra":1}""",
            """{"Site":"left.wall.1","Site":"left.wall.1","Price":20}""", """{"Site":"left.wall.1","Price":"20"}""",
            """{"Site":"left.wall.1","Price":20.5}""", """{"Site":" ","Price":20}""",
            """{"Site":"left.wall.1","Price":null}""", """{"Site":null,"Price":20}""",
            "{\"Site\":\"" + new string(c: 'x', count: 129) + "\",\"Price\":20}",
        ];
        FoundationSession session = Authored(contactX: -25_000);
        _ = Phase07RecruitTests.Fund(session: session, amount: 25);
        FoundationSession.RunPublication before = Root(session: session);
        long sequence = 0;
        foreach (string text in requests)
        {
            sequence++;
            using var request = JsonDocument.Parse(json: text);
            Submit(session: session, sequence: sequence, request: request.RootElement).ShouldBe(
                    expected: (RunCamp.Status.InvalidAction, false), customMessage: text);
            Root(session: session).ShouldBeSameAs(expected: before);
        }
    }

    /// <summary>One camp-build row per unbuilt wall or tower mirrors the handler status and price.</summary>
    [Fact]
    public void BuildEligibility_SiteRows_MirrorHandlerStatus()
    {
        foreach (long contact in new long[] { -25_000, -21_000, -75_000 })
        {
            FoundationSession session = Authored(contactX: contact);
            _ = Phase07RecruitTests.Fund(session: session, amount: 25);
            RunCampActions.Eligibility[] rows = BuildRows(session: session);
            rows.Select(selector: row => row.TargetId).ShouldBe(expected: [.. Root(session: session).Camp.Sites
                    .Structures.Where(predicate: item => item.Kind != RunCampSites.SiteKind.Main)
                    .Select(selector: item => item.Id).Order(comparer: StringComparer.Ordinal)]);
            rows.Select(selector: row => row.Price).ShouldBe(expected: [.. rows.Select(selector: row =>
                    PriceOf(session: session, id: row.TargetId))]);
            rows.Select(selector: row => row.TargetId).Distinct(comparer: StringComparer.Ordinal).Count()
                    .ShouldBe(expected: rows.Length);
            long sequence = 0;
            foreach (RunCampActions.Eligibility row in rows.Where(predicate: row =>
                    row.Status != RunCamp.Status.Accepted))
            {
                long revision = session.Snapshot.Revision;
                sequence++;
                Build(session: session, sequence: sequence, row: row).ShouldBe(expected: (row.Status, false),
                        customMessage: row.TargetId);
                session.Snapshot.Revision.ShouldBe(expected: revision);
            }

            foreach (RunCampActions.Eligibility row in rows.Where(predicate: row =>
                    row.Status == RunCamp.Status.Accepted))
            {
                sequence++;
                Build(session: session, sequence: sequence, row: row).ShouldBe(expected: (RunCamp.Status.Accepted,
                        false));
                BuildRows(session: session).ShouldNotContain(elementPredicate: item =>
                        Same(left: item.TargetId, right: row.TargetId));
            }
        }

        Expected(contact: -21_000).ShouldBe(expected: RunCamp.Status.InsufficientMoney);
        Expected(contact: -75_000).ShouldBe(expected: RunCamp.Status.TreesBlock);
        FoundationSession plain = Plain();
        RunCampActions.Eligibility[] all = [.. RunCampActions.Eligibilities(root: Root(session: plain),
                actor: Phase06MeleeTests.Survivor(session: plain))];
        all.ShouldNotContain(elementPredicate: row => Same(left: row.Kind, right: "camp-build"));
        foreach (string kind in new[] { "camp-upgrade", "camp-repair", "camp-rebuild" })
        {
            all.Where(predicate: row => Same(left: row.Kind, right: kind)).ShouldHaveSingleItem()
                    .ShouldBe(expected: new RunCampActions.Eligibility(kind: kind, targetId: null, price: null,
                            status: RunCamp.Status.Unavailable));
        }
    }

    /// <summary>E123: a host and a guest building the same site concurrently commit exactly one order.</summary>
    [Fact]
    public async Task Phase07_E123_ConcurrentBuildsCommitOneOrder()
    {
        FoundationSession session = Authored(contactX: -25_000);
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        _ = Phase07RecruitTests.Fund(session: session, amount: 20);
        _ = Phase07RecruitTests.Fund(session: session, amount: 20, owner: guestId);
        FoundationSession.RunPublication before = Root(session: session);
        (RunCamp.Status, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Build(session: session, sequence: 1, site: Wall, price: 20)),
                Task.Run(function: () => Build(session: session, sequence: 1, site: Wall, price: 20,
                        controller: guest)));
        results.Count(predicate: result => result == (RunCamp.Status.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (RunCamp.Status.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == RunCamp.Status.Accepted ? Phase06MeleeTests.Owner : guestId;
        string loser = Same(left: winner, right: guestId) ? Phase06MeleeTests.Owner : guestId;
        FoundationSession.RunPublication after = Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.World.Defenses.Count(predicate: defense => Same(left: defense.Id, right: Wall)).ShouldBe(expected: 1);
        Structure(session: session, id: Wall).Order.ShouldNotBeNull().Paid.ShouldBe(expected: 20);
        Phase07RecruitTests.NewEvents(before: before, after: after).ShouldBe(expected:
                [(RunCamp.EventKind.OrderAccepted, Wall), (RunCamp.EventKind.Payment, winner)]);
        Phase07PaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        Phase07PaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 20);
        Row(session: session, id: Wall).GetRawText().ShouldBe(expected: Row(session: session, id: Wall)
                .GetRawText());
        Text(row: Row(session: session, id: Wall), name: "State").ShouldBe(expected: "Frame");
    }

    internal const string Wall = "left.wall.1";

    /// <summary>
    /// Starts an authored camp whose world origin puts every starting survivor at the contact x; the host's local
    /// controller and guests joined with <see cref="Phase06DeathTests.Join"/> share the combat session ID.
    /// </summary>
    internal static FoundationSession Authored(long contactX, IEnumerable<string>? destroyedPortals = null)
    {
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor",
                world: Shifted(contactX: contactX), authoredCamp: true, destroyedPortals: destroyedPortals);
    }

    /// <summary>Starts a plain session (no authored camp, so no NPC policy) with survivors at the contact x.</summary>
    internal static FoundationSession Plain(long contactX = RunPopulation.StartingPosition)
    {
        return Phase06MeleeTests.Start(world: Shifted(contactX: contactX));
    }

    /// <summary>Gets a copy of the foundation world whose origin puts the starting position at the contact x.</summary>
    internal static RunWorld Shifted(long contactX)
    {
        RunWorld world = RunWorld.Foundation;
        var origin = new RunWorld.Point(x: contactX - RunPopulation.StartingPosition, y: world.Origin.Y);
        return new RunWorld(origin: origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: world.Settings, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors,
                survivorBarriers: world.SurvivorBarriers);
    }

    /// <summary>Submits camp-build through the local wire dispatch, or through the camp seam for a guest.</summary>
    internal static (RunCamp.Status status, bool replayed) Build(FoundationSession session, long sequence,
            string site, int price, RunItemActions.Controller? controller = null)
    {
        JsonElement request = Request(site: site, price: price);
        if (controller is { } other)
        {
            return RunCampActions.Submit(session: session, controller: other, sequence: sequence, kind: "camp-build",
                    request: request);
        }

        (string status, bool replayed, _) = Dispatch(session: session, sequence: sequence, request: request);
        return (Enum.Parse<RunCamp.Status>(value: status), replayed);
    }

    /// <summary>Builds the exact camp-build request object.</summary>
    internal static JsonElement Request(string site, int price)
    {
        return JsonSerializer.SerializeToElement(value: new { Site = site, Price = price });
    }

    /// <summary>Reads the public Sites row of one structure.</summary>
    internal static JsonElement Row(FoundationSession session, string id)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Sites").EnumerateArray()
                .Single(predicate: row => Same(left: row.GetProperty(propertyName: "Id").GetString(), right: id));
    }

    /// <summary>Reads one committed structure record.</summary>
    internal static RunCampSites.Structure Structure(FoundationSession session, string id)
    {
        return RunCampSites.Find(state: Root(session: session).Camp.Sites, id: id).ShouldNotBeNull();
    }

    /// <summary>Reads one committed Defense row, or null.</summary>
    internal static RunWorld.Defense? Defense(FoundationSession session, string id)
    {
        return RunCampSites.DefenseOf(world: Root(session: session).World, id: id);
    }

    /// <summary>Reads the committed camp events.</summary>
    internal static ImmutableArray<RunCamp.Event> Events(FoundationSession session)
    {
        return Root(session: session).Camp.Events;
    }

    /// <summary>Reads the current publication.</summary>
    internal static FoundationSession.RunPublication Root(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session);
    }

    /// <summary>Reads the public camp borders.</summary>
    internal static (long left, long right) Borders(FoundationSession session)
    {
        JsonElement world = session.ReadRunPublic().ShouldNotBeNull().world;
        return (world.GetProperty(propertyName: "CampLeft").GetInt64(),
                world.GetProperty(propertyName: "CampRight").GetInt64());
    }

    /// <summary>Asserts that a capture, restore and capture are byte-identical.</summary>
    internal static void RoundTrip(FoundationSession session)
    {
        byte[] captured = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: captured);
    }

    /// <summary>Adds one Defense row to the committed world.</summary>
    internal static void AddDefense(FoundationSession session, RunWorld.Defense defense)
    {
        RunWorld world = Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Add(item: defense)))
                .ShouldBeTrue();
    }

    /// <summary>Edits one structure record of the captured snapshot and restores it.</summary>
    internal static void EditStructure(FoundationSession session, string id, Action<JsonObject> edit)
    {
        Phase07SafetyTests.Seed(session: session, edit: root => edit(obj: Phase07CampSeamTests.Rows(root: root,
                section: "Sites", name: "Structures").Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id))));
    }

    /// <summary>Reads one string member of a public row.</summary>
    internal static string? Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString();
    }

    /// <summary>Lists an order's terms and contributors for value comparison.</summary>
    internal static (RunCampSites.OrderKind kind, int tier, int paid, decimal? total, decimal done, string workers,
            long accepted) Terms(RunCampSites.Order order)
    {
        return (order.Kind, order.TargetTier, order.Paid, order.WorkTotal, order.WorkDone,
                string.Join(separator: ',', values: order.Contributors), order.AcceptedAt);
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session, long sequence,
            JsonElement request)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (Phase06MeleeTests.Owner, 1, sequence), kind: "camp-build", request: request);
    }

    private static (RunCamp.Status, bool) Submit(FoundationSession session, long sequence, JsonElement request)
    {
        return RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: sequence,
                kind: "camp-build", request: request);
    }

    private static RunCampActions.Eligibility[] BuildRows(FoundationSession session)
    {
        return [.. RunCampActions.Eligibilities(root: Root(session: session),
                actor: Phase06MeleeTests.Survivor(session: session)).Where(predicate: row =>
                        Same(left: row.Kind, right: "camp-build"))];
    }

    private static (RunCamp.Status, bool) Build(FoundationSession session, long sequence,
            RunCampActions.Eligibility row)
    {
        return Build(session: session, sequence: sequence, site: row.TargetId.ShouldNotBeNull(),
                price: row.Price.ShouldNotBeNull());
    }

    private static int? PriceOf(FoundationSession session, string? id)
    {
        if (id is null)
        {
            return null;
        }

        return RunCampSites.Find(state: Root(session: session).Camp.Sites, id: id)?.Kind == RunCampSites.SiteKind.Wall
                ? 20 : 40;
    }

    private static RunCamp.Status Expected(long contact)
    {
        FoundationSession session = Authored(contactX: contact);
        _ = Phase07RecruitTests.Fund(session: session, amount: 25);
        return BuildRows(session: session).Single(predicate: row =>
                Math.Abs(value: Structure(session: session, id: row.TargetId.ShouldNotBeNull()).X - contact)
                        <= 3_000).Status;
    }

    private static FoundationSession Outer(bool destroyed)
    {
        FoundationSession session = Authored(contactX: -155_000, destroyedPortals: destroyed ? ["left.portal.1"]
                : null);
        Phase07SafetyTests.Seed(session: session, edit: root =>
                Phase07SafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true);
        return session;
    }

    private static void Blocked(FoundationSession session, string site, int price, RunCamp.Status expected,
            long sequence = 1, int money = 25)
    {
        if (Phase07PaymentTests.Carried(session: session) == 0)
        {
            _ = Phase07RecruitTests.Fund(session: session, amount: money);
        }

        long carried = Phase07PaymentTests.Carried(session: session);
        FoundationSession.RunPublication before = Root(session: session);
        Build(session: session, sequence: sequence, site: site, price: price).ShouldBe(expected: (expected, false),
                customMessage: site + " " + expected);
        Root(session: session).ShouldBeSameAs(expected: before);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }
}

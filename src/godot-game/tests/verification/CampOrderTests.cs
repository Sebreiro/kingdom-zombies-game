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
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves construction purchases and the paid order lifecycle: one priced camp-build command, frames at a quarter of
/// the tier maximum, worker-second accrual, completion once at full health and destruction without refund.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampOrderTests
{
    /// <summary>A player at an unlocked wall site buys a frame with one priced command that commits once.</summary>
    [Fact]
    public void BuildTracer_UnlockedWallSite_StartsPaidFrame()
    {
        FoundationSession session = Authored(contactX: -25_000);
        InventoryItem money = CampRecruitTests.Fund(session: session, amount: 25);
        RunPublication before = Root(session: session);
        CampActionEligibility[] rows = BuildRows(session: session);
        rows.Single(predicate: row => Same(left: row.TargetId, right: Wall))
                .ShouldBe(expected: new CampActionEligibility(kind: "camp-build", targetId: Wall, price: 20,
                        status: CampActionStatus.Accepted));
        rows.Single(predicate: row => Same(left: row.TargetId, right: "left.tower.1")).Status
                .ShouldBe(expected: CampActionStatus.OutOfReach);
        (string status, bool replayed, long revision) = Dispatch(session: session, sequence: 1,
                request: Request(site: Wall, price: 20));
        (status, replayed, revision).ShouldBe(expected: ("Accepted", false, before.Snapshot.Revision + 1));
        WorldDefense frame = Defense(session: session, id: Wall).ShouldNotBeNull();
        (frame.Contact, frame.Living, frame.Completed, frame.IsWall, frame.Health).ShouldBe(
                expected: (new WorldPoint(x: -25_000, y: 0), true, false, true, 62.5m));
        CampStructure structure = Structure(session: session, id: Wall);
        structure.CompletedTier.ShouldBe(expected: 0);
        SiteOrder order = structure.Order.ShouldNotBeNull();
        (order.Kind, order.TargetTier, order.Paid, order.WorkTotal, order.WorkDone, order.Contributors.Length,
                order.AcceptedAt).ShouldBe(expected: (SiteOrderKind.Construction, 1, 20, (decimal?)20m, 0m, 0,
                        before.ElapsedMilliseconds));
        session.Inventory.Find(itemId: money.Id).ShouldNotBeNull().Quantity.ShouldBe(expected: 5);
        CampRecruitTests.NewEvents(before: before, after: Root(session: session)).ShouldBe(expected:
                [(CampEventKind.OrderAccepted, Wall), (CampEventKind.Payment, SurvivorsMeleeTests.Owner)]);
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
                expected: CampActionStatus.OutOfReach);
        Blocked(session: Authored(contactX: -25_000), site: "left.wall.9", price: 20,
                expected: CampActionStatus.NotEligible);
        Blocked(session: Authored(contactX: -50_000), site: "left.clearing.1", price: 20,
                expected: CampActionStatus.NotEligible);
        FoundationSession main = Authored(contactX: 0);
        CampRecruitTests.MainTier(session: main, tier: 1);
        Blocked(session: main, site: RunCampSites.MainId, price: 20, expected: CampActionStatus.NotEligible);
        FoundationSession living = Authored(contactX: -25_000);
        AddDefense(session: living, defense: new WorldDefense(id: Wall, contact: new WorldPoint(x: -25_000,
                y: 0), completed: true, living: true, isWall: true));
        Blocked(session: living, site: Wall, price: 20, expected: CampActionStatus.NotEligible);
        FoundationSession ordered = Authored(contactX: -25_000);
        _ = CampRecruitTests.Fund(session: ordered, amount: 40);
        Build(session: ordered, sequence: 1, site: Wall, price: 20).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        Blocked(session: ordered, site: Wall, price: 20, expected: CampActionStatus.OrderInProgress, sequence: 2);
        FoundationSession destroyed = Authored(contactX: -25_000);
        EditStructure(session: destroyed, id: Wall, edit: row => row["LastCompletedTier"] = 1);
        AddDefense(session: destroyed, defense: new WorldDefense(id: Wall, contact: new WorldPoint(
                x: -25_000, y: 0), completed: true, living: false, isWall: true, health: 0));
        Blocked(session: destroyed, site: Wall, price: 20, expected: CampActionStatus.Destroyed);
        FoundationSession tier = Authored(contactX: -25_000);
        CampRecruitTests.MainTier(session: tier, tier: 0);
        Blocked(session: tier, site: Wall, price: 20, expected: CampActionStatus.TierRequired);
        Blocked(session: Authored(contactX: -75_000), site: "left.wall.2", price: 20,
                expected: CampActionStatus.TreesBlock);
        Blocked(session: Outer(destroyed: false), site: "left.wall.3", price: 20,
                expected: CampActionStatus.PortalBlocks);
        FoundationSession open = Outer(destroyed: true);
        _ = CampRecruitTests.Fund(session: open, amount: 20);
        Build(session: open, sequence: 1, site: "left.wall.3", price: 20).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Blocked(session: Authored(contactX: -25_000), site: Wall, price: 19, expected: CampActionStatus.StaleQuote);
        Blocked(session: Authored(contactX: -25_000), site: Wall, price: 21, expected: CampActionStatus.StaleQuote);
        Blocked(session: Authored(contactX: -21_000), site: "left.tower.1", price: 20,
                expected: CampActionStatus.StaleQuote, money: 40);
        Blocked(session: Authored(contactX: -25_000), site: Wall, price: 20,
                expected: CampActionStatus.InsufficientMoney, money: 19);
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
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        RunPublication before = Root(session: session);
        long sequence = 0;
        foreach (string text in requests)
        {
            sequence++;
            using var request = JsonDocument.Parse(json: text);
            Submit(session: session, sequence: sequence, request: request.RootElement).ShouldBe(
                    expected: (CampActionStatus.InvalidAction, false), customMessage: text);
            Root(session: session).ShouldBeSameAs(expected: before);
        }
    }

    /// <summary>
    /// One camp-build row per unbuilt wall, tower, barracks, sawmill and workshop mirrors the handler status and price.
    /// </summary>
    [Fact]
    public void BuildEligibility_SiteRows_MirrorHandlerStatus()
    {
        foreach (long contact in new long[] { -25_000, -21_000, -75_000 })
        {
            FoundationSession session = Authored(contactX: contact);
            _ = CampRecruitTests.Fund(session: session, amount: 25);
            CampActionEligibility[] rows = BuildRows(session: session);
            rows.Select(selector: row => row.TargetId).ShouldBe(expected: [.. Root(session: session).Camp.Sites
                    .Structures.Where(predicate: item => item.Kind != SiteKind.Main)
                    .Select(selector: item => item.Id).Order(comparer: StringComparer.Ordinal)]);
            rows.Select(selector: row => row.Price).ShouldBe(expected: [.. rows.Select(selector: row =>
                    PriceOf(session: session, id: row.TargetId))]);
            rows.Select(selector: row => row.TargetId).Distinct(comparer: StringComparer.Ordinal).Count()
                    .ShouldBe(expected: rows.Length);
            long sequence = 0;
            foreach (CampActionEligibility row in rows.Where(predicate: row =>
                    row.Status != CampActionStatus.Accepted))
            {
                long revision = session.Snapshot.Revision;
                sequence++;
                Build(session: session, sequence: sequence, row: row).ShouldBe(expected: (row.Status, false),
                        customMessage: row.TargetId);
                session.Snapshot.Revision.ShouldBe(expected: revision);
            }

            foreach (CampActionEligibility row in rows.Where(predicate: row =>
                    row.Status == CampActionStatus.Accepted))
            {
                sequence++;
                Build(session: session, sequence: sequence, row: row).ShouldBe(expected: (CampActionStatus.Accepted,
                        false));
                BuildRows(session: session).ShouldNotContain(elementPredicate: item =>
                        Same(left: item.TargetId, right: row.TargetId));
            }
        }

        Expected(contact: -21_000).ShouldBe(expected: CampActionStatus.InsufficientMoney);
        Expected(contact: -75_000).ShouldBe(expected: CampActionStatus.TreesBlock);
        FoundationSession plain = Plain();
        CampActionEligibility[] all = [.. RunCampActions.Eligibilities(root: Root(session: plain),
                actor: SurvivorsMeleeTests.Survivor(session: plain))];
        all.ShouldNotContain(elementPredicate: row => Same(left: row.Kind, right: "camp-build"));
    }

    /// <summary>E123: a host and a guest building the same site concurrently commit exactly one order.</summary>
    [Fact]
    public async Task Phase07_E123_ConcurrentBuildsCommitOneOrder()
    {
        FoundationSession session = Authored(contactX: -25_000);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        _ = CampRecruitTests.Fund(session: session, amount: 20, owner: guestId);
        RunPublication before = Root(session: session);
        (CampActionStatus, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Build(session: session, sequence: 1, site: Wall, price: 20)),
                Task.Run(function: () => Build(session: session, sequence: 1, site: Wall, price: 20,
                        controller: guest)));
        results.Count(predicate: result => result == (CampActionStatus.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (CampActionStatus.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == CampActionStatus.Accepted ? SurvivorsMeleeTests.Owner : guestId;
        string loser = Same(left: winner, right: guestId) ? SurvivorsMeleeTests.Owner : guestId;
        RunPublication after = Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.World.Defenses.Count(predicate: defense => Same(left: defense.Id, right: Wall)).ShouldBe(expected: 1);
        Structure(session: session, id: Wall).Order.ShouldNotBeNull().Paid.ShouldBe(expected: 20);
        CampRecruitTests.NewEvents(before: before, after: after).ShouldBe(expected:
                [(CampEventKind.OrderAccepted, Wall), (CampEventKind.Payment, winner)]);
        CampPaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        CampPaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 20);
        string published = Row(session: session, id: Wall).GetRawText();
        RoundTrip(session: session);
        Row(session: session, id: Wall).GetRawText().ShouldBe(expected: published);
        Text(row: Row(session: session, id: Wall), name: "State").ShouldBe(expected: "Frame");
    }

    /// <summary>E117: frames start at a quarter of the tier-1 maximum and complete at exactly the work total.</summary>
    [Fact]
    public void Phase07_E117_FramesStartAtQuarterAndCompleteFull()
    {
        foreach ((long contact, string site, int price, decimal total, decimal health) in new[]
        {
            (-25_000L, Wall, 20, 20m, 62.5m), (-21_000L, "left.tower.1", 40, 30m, 75m),
        })
        {
            Blocked(session: Authored(contactX: contact), site: site, price: price - 1,
                    expected: CampActionStatus.StaleQuote, money: price + 1);
            Blocked(session: Authored(contactX: contact), site: site, price: price + 1,
                    expected: CampActionStatus.StaleQuote, money: price + 1);
            FoundationSession session = Authored(contactX: contact);
            _ = CampRecruitTests.Fund(session: session, amount: price);
            Build(session: session, sequence: 1, site: site, price: price).ShouldBe(
                    expected: (CampActionStatus.Accepted, false));
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
            Terms(order: Structure(session: session, id: site).Order.ShouldNotBeNull()).ShouldBe(expected:
                    (SiteOrderKind.Construction, 1, price, (decimal?)total, 0m, string.Empty, 0L));
            Defense(session: session, id: site).ShouldNotBeNull().Health.ShouldBe(expected: health);
        }

        FoundationSession worked = Plain(contactX: -25_000);
        Seed(session: worked, edit: root =>
        {
            Frame(root: root, id: Wall, x: -25_000, health: 62.5m, maximum: 250, done: 0);
            foreach (string worker in Crew)
            {
                Work(root: root, survivor: worker, position: Relative(session: worked, x: -25_000), target: Wall);
            }
        });
        for (int step = 0; step < 6; step++)
        {
            worked.Step(elapsedMilliseconds: 1000);
        }

        worked.Step(elapsedMilliseconds: 666);
        Structure(session: worked, id: Wall).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 19.998m);
        Defense(session: worked, id: Wall).ShouldNotBeNull().Completed.ShouldBeFalse();
        worked.Step(elapsedMilliseconds: 1);
        WorldDefense done = Defense(session: worked, id: Wall).ShouldNotBeNull();
        (done.Completed, done.Living, done.Health, done.Maximum).ShouldBe(expected: (true, true, 250m, (decimal?)250m));
        CampStructure built = Structure(session: worked, id: Wall);
        (built.CompletedTier, built.LastCompletedTier).ShouldBe(expected: (1, 1));
        built.Order.ShouldBeNull();
        Events(session: worked).Count(predicate: item => item.Kind == CampEventKind.OrderCompleted)
                .ShouldBe(expected: 1);
        FoundationSession zero = Plain();
        Seed(session: zero, edit: root => Frame(root: root, id: RightWall, x: 25_000, health: 22, maximum: 250,
                done: 3));
        Shoot(session: zero, from: 35_000, at: 25_000);
        zero.Step(elapsedMilliseconds: 1000);
        Root(session: zero).Combat.Impacts.Single().Damage.ShouldBe(expected: 22);
        Defense(session: zero, id: RightWall).ShouldBeNull();
        Structure(session: zero, id: RightWall).Order.ShouldBeNull();
        OrderEvents(session: zero).ShouldBe(expected:
                [(CampEventKind.OrderEnded, RightWall)]);
    }

    /// <summary>E118: an unfinished frame grants nothing, takes hostile arrows and lets friendly arrows pass.</summary>
    [Fact]
    public void Phase07_E118_UnfinishedFramesGrantNothing()
    {
        FoundationSession session = Plain(contactX: -25_000);
        Seed(session: session, edit: root =>
        {
            Frame(root: root, id: Wall, x: -25_000, health: 62.5m, maximum: 250, done: 19);
            Frame(root: root, id: "left.tower.1", x: -21_000, health: 75, maximum: 300, done: 2, total: 30,
                    kind: SiteKind.Tower);
            Frame(root: root, id: RightWall, x: 25_000, health: 62.5m, maximum: 250, done: 1);
            Work(root: root, survivor: "survivor-02", position: Relative(session: session, x: -25_000), target: Wall);
        });
        string others = Others(session: session, except: Wall);
        session.Step(elapsedMilliseconds: 500);
        Borders(session: session).ShouldBe(expected: (-12_000L, 12_000L));
        Defense(session: session, id: Wall).ShouldNotBeNull().Completed.ShouldBeFalse();
        session.Step(elapsedMilliseconds: 500);
        Borders(session: session).ShouldBe(expected: (-25_000L, 12_000L));
        Defense(session: session, id: Wall).ShouldNotBeNull().Completed.ShouldBeTrue();
        Others(session: session, except: Wall).ShouldBe(expected: others);
        string unhit = Others(session: session, except: RightWall);
        Shoot(session: session, from: 35_000, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        ProjectileImpact impact = Root(session: session).Combat.Impacts.Single();
        (impact.Kind, impact.TargetId, impact.Damage).ShouldBe(expected: (ProjectileKind.Defense, RightWall,
                22m));
        Defense(session: session, id: RightWall).ShouldNotBeNull().Health.ShouldBe(expected: 40.5m);
        Others(session: session, except: RightWall).ShouldBe(expected: unhit);
        FoundationSession friendly = Plain(contactX: 15_000);
        Seed(session: friendly, edit: root => Frame(root: root, id: RightWall, x: 25_000, health: 62.5m,
                maximum: 250, done: 0));
        SurvivorsMeleeTests.Enemy(session: friendly, id: "behind", x: Relative(session: friendly, x: 30_000));
        _ = SurvivorsMeleeTests.Equip(session: friendly, id: "IT-07", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: friendly, id: "IT-02", slot: "right-hand");
        BowShots.Loose(session: friendly, aim: BowShots.Raised(session: friendly, x: 30_000, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        friendly.Step(elapsedMilliseconds: 1000);
        Root(session: friendly).Combat.Impacts.Single().TargetId.ShouldBe(expected: "behind");
        SurvivorsMeleeTests.Survivor(session: friendly, id: "behind").Health.ShouldBe(expected: 78);
        Defense(session: friendly, id: RightWall).ShouldNotBeNull().Health.ShouldBe(expected: 62.5m);
    }

    /// <summary>
    /// E119: an order without a counted worker keeps its payment, order and progress. Another job, no job, a broken
    /// hammer, a player, danger and one subunit too far each keep a survivor from counting.
    /// </summary>
    [Fact]
    public void Phase07_E119_WorklessOrdersKeepTheirPayment()
    {
        Idle(seed: null).ShouldBe(expected: 4m);
        Idle(seed: (session, root) => Work(root: root, survivor: "survivor-02",
                position: Relative(session: session, x: -25_000 + 3_001), target: Wall)).ShouldBe(expected: 4m);
        Idle(seed: (session, root) =>
        {
            Work(root: root, survivor: "survivor-02", position: Relative(session: session, x: -25_000), target: Wall);
            CampSafetyTests.Survivor(root: root, id: "survivor-02")["Role"] = "gatherer";
        }).ShouldBe(expected: 4m);
        Idle(seed: (session, root) =>
        {
            Work(root: root, survivor: "survivor-02", position: Relative(session: session, x: -25_000), target: Wall);
            CampSafetyTests.Survivor(root: root, id: "survivor-02")["Role"] = "unassigned";
        }).ShouldBe(expected: 4m);
        Idle(seed: (session, root) =>
        {
            Work(root: root, survivor: "survivor-02", position: Relative(session: session, x: -25_000), target: Wall);
            CampCrew.Break(root: root, id: "survivor-02");
        }).ShouldBe(expected: 4m);
        Idle(seed: (session, root) => Work(root: root, survivor: SurvivorsMeleeTests.Owner,
                position: Relative(session: session, x: -25_000), target: Wall)).ShouldBe(expected: 4m);
        Idle(seed: (session, root) => Work(root: root, survivor: "survivor-02",
                position: Relative(session: session, x: -25_000), target: Wall,
                reason: CampInterruption.Danger)).ShouldBe(expected: 4m);
        Idle(seed: (session, root) => Work(root: root, survivor: "survivor-02",
                position: Relative(session: session, x: -25_000), target: Wall), threat: -14_000)
                .ShouldBe(expected: 4m);
        Idle(seed: (session, root) => Work(root: root, survivor: "survivor-02",
                position: Relative(session: session, x: -25_000 + 3_000), target: Wall)).ShouldBe(expected: 7m);
        FoundationSession session = Authored(contactX: -25_000);
        using var empty = JsonDocument.Parse(json: "{}");
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        RunPublication before = Root(session: session);
        Submit(session: session, sequence: 1, request: empty.RootElement).ShouldBe(
                expected: (CampActionStatus.InvalidAction, false));
        Build(session: session, sequence: 2, site: "left.wall.9", price: 20).ShouldBe(
                expected: (CampActionStatus.NotEligible, false));
        Root(session: session).ShouldBeSameAs(expected: before);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 20);
    }

    /// <summary>E120: destruction before completion ends the order without refund; interruptions keep work.</summary>
    [Fact]
    public void Phase07_E120_DestructionBeforeCompletionEndsTheOrder()
    {
        FoundationSession session = Plain();
        Seed(session: session, edit: root =>
        {
            Frame(root: root, id: RightWall, x: 25_000, health: 5, maximum: 250, done: 19.5m);
            Work(root: root, survivor: "survivor-02", position: Relative(session: session, x: 22_500),
                    target: RightWall);
        });
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        Shoot(session: session, from: 35_000, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        OrderEvents(session: session).ShouldBe(expected: [(CampEventKind.OrderEnded, RightWall)]);
        Defense(session: session, id: RightWall).ShouldBeNull();
        CampStructure ended = Structure(session: session, id: RightWall);
        (ended.CompletedTier, ended.LastCompletedTier).ShouldBe(expected: (0, 0));
        ended.Order.ShouldBeNull();
        Text(row: Row(session: session, id: RightWall), name: "State").ShouldBe(expected: "Unbuilt");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 20);
        CampRecruitTests.Place(session: session, id: SurvivorsMeleeTests.Owner,
                position: Relative(session: session, x: 25_000));
        Build(session: session, sequence: 1, site: RightWall, price: 20).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        Interrupted();
    }

    /// <summary>E121: frame health, damage and work stay exact decimals with no tolerance.</summary>
    [Fact]
    public void Phase07_E121_FrameHealthAndWorkStayExact()
    {
        FoundationSession hit = Plain();
        Seed(session: hit, edit: root => Frame(root: root, id: RightWall, x: 25_000, health: 62.5m, maximum: 250,
                done: 0));
        Shoot(session: hit, from: 35_000, at: 25_000);
        hit.Step(elapsedMilliseconds: 1000);
        Defense(session: hit, id: RightWall).ShouldNotBeNull().Health.ShouldBe(expected: 62.5m - 22m);
        Row(session: hit, id: RightWall).GetProperty(propertyName: "Health").GetDecimal().ShouldBe(expected: 40.5m);
        FoundationSession work = Plain(contactX: -25_000);
        Seed(session: work, edit: root =>
        {
            Frame(root: root, id: Wall, x: -25_000, health: 62.5m, maximum: 250, done: 0);
            Work(root: root, survivor: "survivor-02", position: Relative(session: work, x: -25_000), target: Wall);
        });
        for (int step = 0; step < 7; step++)
        {
            work.Step(elapsedMilliseconds: 1000);
        }

        work.Step(elapsedMilliseconds: 333);
        Structure(session: work, id: Wall).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 7.333m);
        RoundTrip(session: work);
        Structure(session: work, id: Wall).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 7.333m);
        Row(session: work, id: Wall).GetProperty(propertyName: "WorkDone").GetDecimal().ShouldBe(expected: 7.333m);
        FoundationSession near = Plain(contactX: -25_000);
        Seed(session: near, edit: root => Frame(root: root, id: Wall, x: -25_000, health: 62.5m, maximum: 250,
                done: 19.999m));
        near.Step(elapsedMilliseconds: 1000);
        Structure(session: near, id: Wall).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 19.999m);
        Defense(session: near, id: Wall).ShouldNotBeNull().Completed.ShouldBeFalse();
    }

    /// <summary>E122: a repeated accepted camp-build replays its receipt and commits nothing more.</summary>
    [Fact]
    public void Phase07_E122_RepeatedBuildsCommitOnce()
    {
        FoundationSession session = Authored(contactX: -25_000);
        _ = CampRecruitTests.Fund(session: session, amount: 40);
        Build(session: session, sequence: 1, site: Wall, price: 20).ShouldBe(expected: (CampActionStatus.Accepted,
                false));
        RunPublication committed = Root(session: session);
        Build(session: session, sequence: 1, site: Wall, price: 20).ShouldBe(expected: (CampActionStatus.Accepted,
                true));
        Root(session: session).ShouldBeSameAs(expected: committed);
        string terms = Terms(order: Structure(session: session, id: Wall).Order.ShouldNotBeNull()).ToString();
        RoundTrip(session: session);
        RunPublication restored = Root(session: session);
        Build(session: session, sequence: 1, site: Wall, price: 20).ShouldBe(expected: (CampActionStatus.Accepted,
                true));
        Build(session: session, sequence: 2, site: Wall, price: 20).ShouldBe(
                expected: (CampActionStatus.OrderInProgress, false));
        Root(session: session).ShouldBeSameAs(expected: restored);
        Terms(order: Structure(session: session, id: Wall).Order.ShouldNotBeNull()).ToString()
                .ShouldBe(expected: terms);
        Defense(session: session, id: Wall).ShouldNotBeNull().Health.ShouldBe(expected: 62.5m);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 20);
        restored.World.Defenses.Count(predicate: defense => Same(left: defense.Id, right: Wall))
                .ShouldBe(expected: 1);
        OrderEvents(session: session).ShouldBe(expected: [(CampEventKind.OrderAccepted, Wall)]);
        Events(session: session).Count(predicate: item => item.Kind == CampEventKind.Payment).ShouldBe(expected: 1);
    }

    internal const string Wall = "left.wall.1";

    internal const string RightWall = "right.wall.1";

    /// <summary>Gets the three survivors that the tick tests make workers.</summary>
    internal static ImmutableArray<string> Crew { get; } = ["survivor-02", "survivor-03", "survivor-04"];

    /// <summary>Edits the captured run snapshot and restores it into the same session.</summary>
    internal static void Seed(FoundationSession session, Action<JsonObject> edit)
    {
        CampSafetyTests.Seed(session: session, edit: edit);
    }

    /// <summary>Converts a world contact x into the survivor position relative to the session's origin.</summary>
    internal static long Relative(FoundationSession session, long x)
    {
        return x - Root(session: session).World.Origin.X;
    }

    /// <summary>Adds one structure record to a captured snapshot.</summary>
    internal static void Place(JsonObject root, string id, SiteKind kind, long x, int tier = 0,
            int last = 0, string? order = null)
    {
        SiteSide side = x switch
        {
            < 0 => SiteSide.Left,
            > 0 => SiteSide.Right,
            _ => SiteSide.Center,
        };
        CampSeamTests.Rows(root: root, section: "Sites", name: "Structures").Add(item: new JsonObject
        {
            ["Id"] = id,
            ["Kind"] = (int)kind,
            ["Side"] = (int)side,
            ["X"] = x,
            ["CompletedTier"] = tier,
            ["LastCompletedTier"] = last,
            ["Order"] = order is null ? null : JsonNode.Parse(json: order),
        });
    }

    /// <summary>Adds one living Defense row with a maximum to a captured snapshot.</summary>
    internal static void Body(JsonObject root, string id, long x, bool completed, bool wall, decimal health,
            decimal maximum)
    {
        root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray().Add(item: new JsonObject
        {
            ["Id"] = id,
            ["Contact"] = new JsonObject
            {
                ["X"] = x,
                ["Y"] = 0,
            },
            ["Completed"] = completed,
            ["Living"] = true,
            ["IsWall"] = wall,
            ["Health"] = health,
            ["Maximum"] = maximum,
        });
    }

    /// <summary>Formats one order row for a captured snapshot.</summary>
    internal static string OrderJson(SiteOrderKind kind, int tier, int paid, decimal? total, decimal done,
            long accepted = 0)
    {
        string work = total is { } value ? value.ToString(provider: CultureInfo.InvariantCulture) : "null";
        return FormattableString.Invariant(formattable: $$"""
                {"Kind":{{(int)kind}},"TargetTier":{{tier}},"Paid":{{paid}},"WorkTotal":{{work}},"WorkDone":{{done}},
                "Contributors":[],"AcceptedAt":{{accepted}}}
                """);
    }

    /// <summary>Seeds an unbuilt wall or tower with a frame and a paid Construction order.</summary>
    internal static void Frame(JsonObject root, string id, long x, decimal health, decimal maximum, decimal done,
            decimal total = 20, SiteKind kind = SiteKind.Wall)
    {
        Place(root: root, id: id, kind: kind, x: x, order: OrderJson(kind: SiteOrderKind.Construction,
                tier: 1, paid: kind == SiteKind.Wall ? 20 : 40, total: total, done: done));
        Body(root: root, id: id, x: x, completed: false, wall: kind == SiteKind.Wall, health: health,
                maximum: maximum);
    }

    /// <summary>
    /// Makes the survivor a worker with a hammer (<see cref="CampCrew.Hire"/>), because nobody else is counted for paid
    /// work, moves it and gives it one activity record of the kind on the target.
    /// </summary>
    internal static void Work(JsonObject root, string survivor, long position, string target,
            CampInterruption? reason = null,
            CampActivityKind kind = CampActivityKind.Building)
    {
        CampCrew.Hire(root: root, ids: survivor);
        CampSafetyTests.Move(root: root, id: survivor, x: position);
        JsonArray activities = CampSafetyTests.Activities(root: root);
        JsonNode? previous = activities.FirstOrDefault(predicate: row => Same(
                left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: survivor));
        if (previous is not null)
        {
            _ = activities.Remove(item: previous);
        }

        JsonNode row = CampSafetyTests.ActivityRow(id: survivor, kind: kind, target: target, cargo: []);
        row["Reason"] = reason is { } value ? (int)value : null;
        activities.Add(item: row);
    }

    /// <summary>Arms a hostile archer at the world x and fires one arrow at the ground point x.</summary>
    internal static void Shoot(FoundationSession session, long from, long at, string id = "archer")
    {
        CampStructureTests.Archer(session: session, position: Relative(session: session, x: from), arrows: 1,
                id: id);
        session.AttackUncontrolled(survivorId: id, sequence: 1, aim: new CombatAim(x: at, y: 0)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// Starts an authored camp whose world origin puts every starting survivor at the contact x; the host's local
    /// controller and guests joined with <see cref="SurvivorsDeathTests.Join"/> share the combat session ID.
    /// </summary>
    internal static FoundationSession Authored(long contactX, IEnumerable<string>? destroyedPortals = null)
    {
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: Shifted(contactX: contactX), authoredCamp: true, destroyedPortals: destroyedPortals);
    }

    /// <summary>Starts a plain session (no authored camp, so no NPC policy) with survivors at the contact x.</summary>
    internal static FoundationSession Plain(long contactX = RunPopulation.StartingPosition)
    {
        return SurvivorsMeleeTests.Start(world: Shifted(contactX: contactX));
    }

    /// <summary>Gets a copy of the foundation world whose origin puts the starting position at the contact x.</summary>
    internal static RunWorld Shifted(long contactX)
    {
        RunWorld world = RunWorld.Foundation;
        var origin = new WorldPoint(x: contactX - RunPopulation.StartingPosition, y: world.Origin.Y);
        return new RunWorld(origin: origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: world.Settings, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors,
                survivorBarriers: world.SurvivorBarriers);
    }

    /// <summary>Submits camp-build through the local wire dispatch, or through the camp seam for a guest.</summary>
    internal static (CampActionStatus status, bool replayed) Build(FoundationSession session, long sequence,
            string site, int price, ItemActionController? controller = null)
    {
        JsonElement request = Request(site: site, price: price);
        if (controller is { } other)
        {
            return RunCampActions.Submit(session: session, controller: other, sequence: sequence, kind: "camp-build",
                    request: request);
        }

        (string status, bool replayed, _) = Dispatch(session: session, sequence: sequence, request: request);
        return (Enum.Parse<CampActionStatus>(value: status), replayed);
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
    internal static CampStructure Structure(FoundationSession session, string id)
    {
        return RunCampSites.Find(state: Root(session: session).Camp.Sites, id: id).ShouldNotBeNull();
    }

    /// <summary>Reads one committed Defense row, or null.</summary>
    internal static WorldDefense? Defense(FoundationSession session, string id)
    {
        return RunCampSites.DefenseOf(world: Root(session: session).World, id: id);
    }

    /// <summary>Reads the committed camp events.</summary>
    internal static ImmutableArray<CampEvent> Events(FoundationSession session)
    {
        return Root(session: session).Camp.Events;
    }

    /// <summary>Lists the committed order events with their subjects.</summary>
    internal static (CampEventKind kind, string subject)[] OrderEvents(FoundationSession session)
    {
        return [.. Events(session: session).Where(predicate: item => item.Kind is CampEventKind.OrderAccepted
                or CampEventKind.OrderCompleted or CampEventKind.OrderEnded)
                .Select(selector: item => (item.Kind, item.Subject))];
    }

    /// <summary>Reads the current publication.</summary>
    internal static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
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
    internal static void AddDefense(FoundationSession session, WorldDefense defense)
    {
        RunWorld world = Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: world.Defenses.Add(item: defense)))
                .ShouldBeTrue();
    }

    /// <summary>Edits one structure record of the captured snapshot and restores it.</summary>
    internal static void EditStructure(FoundationSession session, string id, Action<JsonObject> edit)
    {
        CampSafetyTests.Seed(session: session, edit: root => edit(obj: CampSeamTests.Rows(root: root,
                section: "Sites", name: "Structures").Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(), right: id))));
    }

    /// <summary>Reads one string member of a public row.</summary>
    internal static string? Text(JsonElement row, string name)
    {
        return row.GetProperty(propertyName: name).GetString();
    }

    /// <summary>Lists an order's terms and contributors for value comparison.</summary>
    internal static (SiteOrderKind kind, int tier, int paid, decimal? total, decimal done, string workers,
            long accepted) Terms(SiteOrder order)
    {
        return (order.Kind, order.TargetTier, order.Paid, order.WorkTotal, order.WorkDone,
                string.Join(separator: ',', values: order.Contributors), order.AcceptedAt);
    }

    internal static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>Describes every structure except one: tier, order terms and Defense health and state.</summary>
    internal static string Others(FoundationSession session, string except)
    {
        RunPublication root = Root(session: session);
        return string.Join(separator: ';', values: root.Camp.Sites.Structures.Where(predicate: item =>
                !Same(left: item.Id, right: except)).Select(selector: item => Describe(root: root, structure: item)));
    }

    private static (string status, bool replayed, long revision) Dispatch(FoundationSession session, long sequence,
            JsonElement request)
    {
        return session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"),
                key: (SurvivorsMeleeTests.Owner, 1, sequence), kind: "camp-build", request: request);
    }

    private static (CampActionStatus, bool) Submit(FoundationSession session, long sequence, JsonElement request)
    {
        return RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                kind: "camp-build", request: request);
    }

    private static CampActionEligibility[] BuildRows(FoundationSession session)
    {
        return [.. RunCampActions.Eligibilities(root: Root(session: session),
                actor: SurvivorsMeleeTests.Survivor(session: session)).Where(predicate: row =>
                        Same(left: row.Kind, right: "camp-build"))];
    }

    private static (CampActionStatus, bool) Build(FoundationSession session, long sequence,
            CampActionEligibility row)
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

        return RunCampSites.Find(state: Root(session: session).Camp.Sites, id: id)?.Kind switch
        {
            SiteKind.Wall => 20,
            SiteKind.Tower => 40,
            SiteKind.Barracks => 60,
            SiteKind.Sawmill => 50,
            SiteKind.Workshop => 80,
            _ => null,
        };
    }

    private static CampActionStatus Expected(long contact)
    {
        FoundationSession session = Authored(contactX: contact);
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        return BuildRows(session: session).Single(predicate: row =>
                Math.Abs(value: Structure(session: session, id: row.TargetId.ShouldNotBeNull()).X - contact)
                        <= 3_000).Status;
    }

    /// <summary>
    /// Runs a seeded left.wall.1 frame at 4 of 20 worker-seconds for three 1 000 ms Steps with one seeded worker
    /// variant and returns the final work; the order, payment and frame stay otherwise unchanged.
    /// </summary>
    private static decimal Idle(Action<FoundationSession, JsonObject>? seed, long? threat = null)
    {
        FoundationSession session = Plain(contactX: -25_000);
        Seed(session: session, edit: root =>
        {
            Frame(root: root, id: Wall, x: -25_000, health: 62.5m, maximum: 250, done: 4);
            seed?.Invoke(arg1: session, arg2: root);
        });
        if (threat is { } x)
        {
            CampSafetyTests.Threat(session: session, id: "hostile-1", x: Relative(session: session, x: x));
        }

        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        SiteOrder order = Structure(session: session, id: Wall).Order.ShouldNotBeNull();
        (order.Paid, order.AcceptedAt).ShouldBe(expected: (20, 0L));
        Defense(session: session, id: Wall).ShouldNotBeNull().Health.ShouldBe(expected: 62.5m);
        Row(session: session, id: Wall).GetProperty(propertyName: "Workers").GetInt32()
                .ShouldBe(expected: order.Contributors.Length);
        return order.WorkDone;
    }

    /// <summary>
    /// A bought order passes from worker A, through A's danger interruption with no progress, to worker B, who
    /// completes it without repurchase; the order events are OrderAccepted then OrderCompleted.
    /// </summary>
    private static void Interrupted()
    {
        FoundationSession session = Plain(contactX: 25_000);
        Seed(session: session, edit: root => Place(root: root, id: RightWall, kind: SiteKind.Wall,
                x: 25_000));
        _ = CampRecruitTests.Fund(session: session, amount: 20);
        List<CampEvent> seen = [];
        Build(session: session, sequence: 1, site: RightWall, price: 20).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Collect(session: session, seen: seen);
        long position = Relative(session: session, x: 25_000);
        Seed(session: session, edit: root => Work(root: root, survivor: "survivor-02", position: position,
                target: RightWall));
        Run(session: session, steps: 2, seen: seen);
        Structure(session: session, id: RightWall).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 2);
        Seed(session: session, edit: root => Work(root: root, survivor: "survivor-02", position: position,
                target: RightWall, reason: CampInterruption.Danger,
                kind: CampActivityKind.Fleeing));
        Run(session: session, steps: 1, seen: seen);
        SiteOrder paused = Structure(session: session, id: RightWall).Order.ShouldNotBeNull();
        (paused.WorkDone, paused.Contributors.Length, paused.Paid, paused.AcceptedAt).ShouldBe(expected: (2m, 0, 20,
                0L));
        Seed(session: session, edit: root => Work(root: root, survivor: "survivor-03", position: position,
                target: RightWall));
        Run(session: session, steps: 17, seen: seen);
        Structure(session: session, id: RightWall).Order.ShouldNotBeNull().WorkDone.ShouldBe(expected: 19);
        Run(session: session, steps: 1, seen: seen);
        Structure(session: session, id: RightWall).CompletedTier.ShouldBe(expected: 1);
        seen.Where(predicate: item => item.Kind is CampEventKind.OrderAccepted or CampEventKind.OrderCompleted
                or CampEventKind.OrderEnded).Select(selector: item => item.Kind).ShouldBe(expected:
                        [CampEventKind.OrderAccepted, CampEventKind.OrderCompleted]);
        seen.Count(predicate: item => item.Kind == CampEventKind.Payment).ShouldBe(expected: 1);
    }

    private static void Run(FoundationSession session, int steps, List<CampEvent> seen)
    {
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Collect(session: session, seen: seen);
        }
    }

    private static void Collect(FoundationSession session, List<CampEvent> seen)
    {
        long last = seen.Count == 0 ? 0 : seen[^1].Sequence;
        seen.AddRange(collection: Events(session: session).Where(predicate: item => item.Sequence > last));
    }

    private static string Describe(RunPublication root, CampStructure structure)
    {
        WorldDefense? defense = RunCampSites.DefenseOf(world: root.World, id: structure.Id);
        string work = structure.Order is { } order ? Terms(order: order).ToString() : "none";
        return FormattableString.Invariant(formattable:
                $"{structure.Id}:{structure.CompletedTier}:{work}:{defense?.Health}:{defense?.Completed}");
    }

    private static FoundationSession Outer(bool destroyed)
    {
        FoundationSession session = Authored(contactX: -155_000, destroyedPortals: destroyed ? ["left.portal.1"]
                : null);
        CampSafetyTests.Seed(session: session, edit: root =>
                CampSafetyTests.Clearing(root: root, id: "left.clearing.2")["Cleared"] = true);
        return session;
    }

    private static void Blocked(FoundationSession session, string site, int price, CampActionStatus expected,
            long sequence = 1, int money = 25)
    {
        if (CampPaymentTests.Carried(session: session) == 0)
        {
            _ = CampRecruitTests.Fund(session: session, amount: money);
        }

        long carried = CampPaymentTests.Carried(session: session);
        RunPublication before = Root(session: session);
        Build(session: session, sequence: sequence, site: site, price: price).ShouldBe(expected: (expected, false),
                customMessage: site + " " + expected);
        Root(session: session).ShouldBeSameAs(expected: before);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: carried);
    }
}

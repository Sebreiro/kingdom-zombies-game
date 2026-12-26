using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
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
/// Proves priced rebuilds: one camp-rebuild command restores a destroyed wall or tower at its last completed tier
/// through a quarter-health frame that grants nothing until workers complete it, while inner walls keep the border.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampRebuildTests
{
    /// <summary>Every blocked camp-rebuild returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Rebuild_BlockedRequests_RejectWithoutCharge()
    {
        CampRepairTests.Refused(session: Ruin(tier: 1, contactX: 25_000 - 3_001), kind: Kind, site: RightWall,
                price: 20, expected: CampActionStatus.OutOfReach);
        FoundationSession ordered = Ruin(tier: 1);
        CampRepairTests.Purse(session: ordered, amount: 40);
        Buy(session: ordered, sequence: 1, price: 20).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampRepairTests.Refused(session: ordered, kind: Kind, site: RightWall, price: 20,
                expected: CampActionStatus.OrderInProgress, sequence: 2);
        foreach ((FoundationSession session, string site) in CampRepairTests.Ineligible(unbounded: false))
        {
            CampRepairTests.Refused(session: session, kind: Kind, site: site, price: 20,
                    expected: CampActionStatus.NotEligible);
        }

        FoundationSession living = Ruin(tier: 1);
        CampRepairTests.Completed(session: living, id: RightWall, tier: 1, health: 100);
        CampRepairTests.Refused(session: living, kind: Kind, site: RightWall, price: 20,
                expected: CampActionStatus.NotEligible);
        CampRepairTests.Refused(session: MainRuin(), kind: Kind, site: RunCampSites.MainId, price: 20,
                expected: CampActionStatus.NotEligible);
        CampRepairTests.Refused(session: Ruin(tier: 3), kind: Kind, site: RightWall, price: 220,
                expected: CampActionStatus.TierRequired);
        foreach (bool listed in new[] { false, true })
        {
            FoundationSession trees = CampOrderTests.Plain(contactX: -72_500);
            CampRecruitTests.MainTier(session: trees, tier: 2);
            CampRepairTests.Destroyed(session: trees, id: Outer, lastTier: 1);
            if (listed)
            {
                CampOrderTests.Seed(session: trees, edit: root => Clearing(root: root, cleared: false));
            }

            CampRepairTests.Refused(session: trees, kind: Kind, site: Outer, price: 20,
                    expected: CampActionStatus.TreesBlock);
        }

        foreach (int price in new[] { 19, 21 })
        {
            CampRepairTests.Refused(session: Ruin(tier: 1), kind: Kind, site: RightWall, price: price,
                    expected: CampActionStatus.StaleQuote);
        }

        CampRepairTests.Refused(session: Ruin(tier: 1), kind: Kind, site: RightWall, price: 20,
                expected: CampActionStatus.InsufficientMoney, money: 19);
        FoundationSession malformed = CampOrderTests.Plain(contactX: -25_000);
        CampRepairTests.Destroyed(session: malformed, id: CampRepairTests.Wall, lastTier: 1);
        CampRepairTests.Malformed(session: malformed, kind: Kind, price: 20);
    }

    /// <summary>One camp-rebuild row per ruin of a wall, tower or building mirrors the handler.</summary>
    [Fact]
    public void RebuildEligibility_DestroyedStructures_MirrorHandlerStatus()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: -23_000);
        CampRecruitTests.MainTier(session: session, tier: 2);
        CampRepairTests.Destroyed(session: session, id: CampRepairTests.Wall, lastTier: 1);
        CampRepairTests.Destroyed(session: session, id: "left.tower.1", lastTier: 2);
        CampRepairTests.Destroyed(session: session, id: "left.barracks.1", lastTier: 1);
        CampRepairTests.Destroyed(session: session, id: RightWall, lastTier: 1);
        CampRepairTests.Completed(session: session, id: "right.tower.1", tier: 1, health: 100);
        CampRepairTests.Seat(session: session, id: Outer, tier: 0, last: 0, order: null, body: null);
        CampRepairTests.Purse(session: session, amount: 25);
        CampActionEligibility[] rows = CampRepairTests.Rows(session: session, kind: Kind);
        rows.Select(selector: row => (row.TargetId, row.Price, row.Status)).ShouldBe(expected:
        [
            ("left.barracks.1", (int?)60, CampActionStatus.OutOfReach),
            ("left.tower.1", 130, CampActionStatus.InsufficientMoney),
            (CampRepairTests.Wall, 20, CampActionStatus.Accepted), (RightWall, 20, CampActionStatus.OutOfReach),
        ]);
        CampRepairTests.Mirror(session: session, kind: Kind, rows: rows);
        WorldDefense frame = CampOrderTests.Defense(session: session, id: CampRepairTests.Wall)
                .ShouldNotBeNull();
        (frame.Living, frame.Completed, frame.Health).ShouldBe(expected: (true, false, 62.5m));
        CampActionEligibility[] all = [.. RunCampActions.Eligibilities(root: CampOrderTests.Root(
                session: session), actor: SurvivorsMeleeTests.Survivor(session: session))];
        all.Where(predicate: row => CampOrderTests.Same(left: row.TargetId, right: CampRepairTests.Wall))
                .Select(selector: row => row.Kind).ShouldBeEmpty();
        CampRepairTests.Rows(session: session, kind: Kind).Select(selector: row => row.TargetId)
                .ShouldBe(expected: ["left.barracks.1", "left.tower.1", RightWall]);
        CampRepairTests.Rows(session: MainRuin(), kind: Kind).ShouldBeEmpty();
    }

    /// <summary>A destroyed row reports its last completed tier; a frame reads tier 0 with the order tier.</summary>
    [Fact]
    public void DestroyedRow_PublicTier_ReportsLastCompletedTier()
    {
        FoundationSession session = Ruin(tier: 2);
        CampRepairTests.Line(session: session, id: RightWall).ShouldBe(expected: ("Destroyed", 2, 0m,
                (decimal?)900m, null, (int?)null, (decimal?)null, 0));
        CampRepairTests.Purse(session: session, amount: 80);
        Buy(session: session, sequence: 1, price: 80).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampRepairTests.Line(session: session, id: RightWall).ShouldBe(expected: ("Frame", 0, 225m,
                (decimal?)900m, "Rebuild", (int?)2, (decimal?)35m, 0));
        Near(session: session, done: 34.5m);
        session.Step(elapsedMilliseconds: 1000);
        CampRepairTests.Line(session: session, id: RightWall).ShouldBe(expected: ("Completed", 2, 900m,
                (decimal?)900m, null, (int?)null, (decimal?)null, 0));
    }

    /// <summary>
    /// E132: rebuilds charge exactly the last tier's rebuild price, start the quarter frame with that tier's work,
    /// refuse off-by-one prices, money and main tiers without charge, and complete at exactly the work total.
    /// </summary>
    [Fact]
    public void Phase07_E132_RebuildBoundariesUseTheLastTier()
    {
        foreach ((string id, int tier, int price, decimal work, decimal maximum) in Cases)
        {
            foreach (int stale in new[] { price - 1, price + 1 })
            {
                CampRepairTests.Refused(session: Ruin(tier: tier, id: id, main: 3), kind: Kind, site: id,
                        price: stale, expected: CampActionStatus.StaleQuote, money: 100);
            }

            CampRepairTests.Refused(session: Ruin(tier: tier, id: id, main: 3), kind: Kind, site: id,
                    price: price, expected: CampActionStatus.InsufficientMoney, money: price - 1);
            FoundationSession session = Rebuilt(id: id, tier: tier, price: price);
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 0, customMessage: id);
            CampOrderTests.Terms(order: CampOrderTests.Structure(session: session, id: id).Order
                    .ShouldNotBeNull())
                    .ShouldBe(expected: (SiteOrderKind.Rebuild, tier, price, (decimal?)work, 0m, string.Empty,
                            CampOrderTests.Root(session: session).ElapsedMilliseconds), customMessage: id);
            WorldDefense frame = CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull();
            (frame.Living, frame.Completed, frame.Health, frame.Maximum).ShouldBe(expected: (true, false,
                    maximum / 4, (decimal?)maximum), customMessage: id);
            Near(session: session, done: work - 0.002m, id: id);
            session.Step(elapsedMilliseconds: 1);
            CampOrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull().WorkDone
                    .ShouldBe(expected: work - 0.001m, customMessage: id);
            session.Step(elapsedMilliseconds: 1);
            CampStructure done = CampOrderTests.Structure(session: session, id: id);
            (done.CompletedTier, done.LastCompletedTier, done.Order).ShouldBe(expected: (tier, tier, null),
                    customMessage: id);
            WorldDefense body = CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull();
            (body.Completed, body.Health, body.Maximum).ShouldBe(expected: (true, maximum, (decimal?)maximum),
                    customMessage: id);
        }

        CampRepairTests.Refused(session: Ruin(tier: 3, main: 2), kind: Kind, site: RightWall, price: 220,
                expected: CampActionStatus.TierRequired);
    }

    /// <summary>
    /// E133: destroying the outer wall moves the border to the inner wall, which stays unchanged; the rebuild frame
    /// keeps the inner border until its completing publication restores the outer one.
    /// </summary>
    [Fact]
    public void Phase07_E133_InnerWallsRemainDuringRebuild()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: -72_500);
        CampRecruitTests.MainTier(session: session, tier: 2);
        CampOrderTests.Seed(session: session, edit: root => Clearing(root: root, cleared: true));
        CampRepairTests.Completed(session: session, id: CampRepairTests.Wall, tier: 1);
        CampRepairTests.Completed(session: session, id: "left.tower.1", tier: 1);
        CampRepairTests.Completed(session: session, id: Outer, tier: 1);
        CampOrderTests.Borders(session: session).left.ShouldBe(expected: -75_000);
        string inner = CampOrderTests.Others(session: session, except: Outer);
        Kill(session: session, id: Outer);
        session.Step(elapsedMilliseconds: 1000);
        CampStructure ruin = CampOrderTests.Structure(session: session, id: Outer);
        (ruin.CompletedTier, ruin.LastCompletedTier).ShouldBe(expected: (0, 1));
        CampOrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        CampOrderTests.Others(session: session, except: Outer).ShouldBe(expected: inner);
        CampRepairTests.Purse(session: session, amount: 20);
        CampRepairTests.Buy(session: session, sequence: 1, kind: Kind, site: Outer, price: 20).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        CampOrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        Near(session: session, done: 19.5m, id: Outer, x: -72_500);
        CampOrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Structure(session: session, id: Outer).CompletedTier.ShouldBe(expected: 1);
        CampOrderTests.Borders(session: session).left.ShouldBe(expected: -75_000);
        CampOrderTests.Others(session: session, except: Outer).ShouldBe(expected: inner);
    }

    /// <summary>
    /// E134: rebuild targets only destroyed walls, towers and buildings; unbuilt sites, living structures, the
    /// destroyed main, clearings, unknown sites and malformed requests are refused, and a workless rebuild waits.
    /// </summary>
    [Fact]
    public void Phase07_E134_RebuildRejectsWithoutTargets()
    {
        FoundationSession unbuilt = CampOrderTests.Authored(contactX: -25_000);
        CampRepairTests.Refused(session: unbuilt, kind: Kind, site: CampRepairTests.Wall, price: 20,
                expected: CampActionStatus.NotEligible);
        CampRepairTests.Rows(session: unbuilt, kind: "camp-build").ShouldContain(elementPredicate: row =>
                CampOrderTests.Same(left: row.TargetId, right: CampRepairTests.Wall));
        FoundationSession living = Ruin(tier: 1);
        CampRepairTests.Completed(session: living, id: RightWall, tier: 1);
        CampRepairTests.Refused(session: living, kind: Kind, site: RightWall, price: 20,
                expected: CampActionStatus.NotEligible);
        FoundationSession main = MainRuin();
        CampRepairTests.Refused(session: main, kind: Kind, site: RunCampSites.MainId, price: 20,
                expected: CampActionStatus.NotEligible);
        foreach (string site in new[] { "left.clearing.1", "right.wall.9" })
        {
            CampRepairTests.Refused(session: Ruin(tier: 1), kind: Kind, site: site, price: 20,
                    expected: CampActionStatus.NotEligible);
        }

        FoundationSession session = Ruin(tier: 1);
        CampRepairTests.Purse(session: session, amount: 40);
        RunPublication before = CampOrderTests.Root(session: session);
        foreach (string text in new[] { "{}", "{\"Site\":\"right.wall.1\",\"Price\":20,\"Extra\":1}" })
        {
            using var request = JsonDocument.Parse(json: text);
            RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: text.Length,
                    kind: Kind, request: request.RootElement)
                    .ShouldBe(expected: (CampActionStatus.InvalidAction, false));
        }

        CampOrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        Buy(session: session, sequence: 100, price: 20).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampRepairTests.Refused(session: session, kind: Kind, site: RightWall, price: 20,
                expected: CampActionStatus.OrderInProgress, sequence: 101);
        string terms = CampOrderTests.Terms(order: CampOrderTests.Structure(session: session, id: RightWall)
                .Order.ShouldNotBeNull()).ToString();
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        CampOrderTests.Terms(order: CampOrderTests.Structure(session: session, id: RightWall).Order
                .ShouldNotBeNull()).ToString().ShouldBe(expected: terms);
        CampRepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 62.5m);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 20);
    }

    /// <summary>
    /// E135: a rebuild frame destroyed in the step that would complete it ends without refund and is offered again
    /// at full price; a wall destroyed while upgrading is offered a rebuild at its old tier only.
    /// </summary>
    [Fact]
    public void Phase07_E135_DestructionBeatsRebuildCompletion()
    {
        FoundationSession session = Ruin(tier: 1);
        CampRepairTests.Purse(session: session, amount: 20);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Wound(session: session, health: 22);
        Near(session: session, done: 19.5m);
        CampRepairTests.Archer(session: session, id: "archer", x: 35_000);
        CampRepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.OrderEvents(session: session).ShouldBe(expected:
                [(CampEventKind.OrderAccepted, RightWall), (CampEventKind.OrderEnded, RightWall)]);
        CampStructure ended = CampOrderTests.Structure(session: session, id: RightWall);
        (ended.CompletedTier, ended.LastCompletedTier, ended.Order).ShouldBe(expected: (0, 1, null));
        CampRepairTests.Line(session: session, id: RightWall).state.ShouldBe(expected: "Destroyed");
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        CampRepairTests.Rows(session: session, kind: Kind).ShouldHaveSingleItem().Price.ShouldBe(expected: 20);
        FoundationSession upgrading = CampOrderTests.Plain(contactX: 22_500);
        CampRecruitTests.MainTier(session: upgrading, tier: 2);
        CampRepairTests.Completed(session: upgrading, id: RightWall, tier: 1, health: 22);
        CampRepairTests.Purse(session: upgrading, amount: 80);
        List<CampEvent> seen = [];
        CampRepairTests.Buy(session: upgrading, sequence: 1, kind: "camp-upgrade", site: RightWall, price: 60)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampRepairTests.Archer(session: upgrading, id: "archer", x: 35_000);
        CampRepairTests.Fire(session: upgrading, id: "archer", sequence: 1, at: 25_000);
        CampRepairTests.Run(session: upgrading, steps: 1, seen: seen);
        CampRepairTests.Rows(session: upgrading, kind: Kind).ShouldHaveSingleItem().ShouldBe(
                expected: new CampActionEligibility(kind: Kind, targetId: RightWall, price: 20,
                        status: CampActionStatus.Accepted));
        CampRepairTests.Refused(session: upgrading, kind: Kind, site: RightWall, price: 80,
                expected: CampActionStatus.StaleQuote, sequence: 2);
        Buy(session: upgrading, sequence: 3, price: 20).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampOrderTests.Defense(session: upgrading, id: RightWall).ShouldNotBeNull().Maximum
                .ShouldBe(expected: 250m);
        Near(session: upgrading, done: 19.5m);
        CampRepairTests.Run(session: upgrading, steps: 1, seen: seen);
        CampOrderTests.Structure(session: upgrading, id: RightWall).CompletedTier.ShouldBe(expected: 1);
        CampOrderTests.OrderEvents(session: upgrading).ShouldBe(expected:
        [
            (CampEventKind.OrderAccepted, RightWall), (CampEventKind.OrderEnded, RightWall),
            (CampEventKind.OrderAccepted, RightWall), (CampEventKind.OrderCompleted, RightWall),
        ]);
    }

    /// <summary>
    /// E136: rebuild frames start at exact quarter health, take exact damage, keep exact worker-seconds through a
    /// round trip and complete at the exact integer maximum.
    /// </summary>
    [Fact]
    public void Phase07_E136_RebuildFramesStayExact()
    {
        foreach ((string id, int tier, int price, decimal _, decimal maximum) in Cases)
        {
            CampRepairTests.Health(session: Rebuilt(id: id, tier: tier, price: price), id: id)
                    .ShouldBe(expected: maximum * 0.25m, customMessage: id);
        }

        FoundationSession hit = Rebuilt(id: RightWall, tier: 1, price: 20);
        CampRepairTests.Archer(session: hit, id: "archer", x: 35_000);
        CampRepairTests.Fire(session: hit, id: "archer", sequence: 1, at: 25_000);
        hit.Step(elapsedMilliseconds: 1000);
        CampRepairTests.Health(session: hit, id: RightWall).ShouldBe(expected: 40.5m);
        FoundationSession session = Rebuilt(id: RightWall, tier: 2, price: 80);
        Near(session: session, done: 34.998m);
        session.Step(elapsedMilliseconds: 1);
        CampOrderTests.Structure(session: session, id: RightWall).Order.ShouldNotBeNull().WorkDone
                .ShouldBe(expected: 34.999m);
        CampOrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull().Completed.ShouldBeFalse();
        FoundationSession worked = Rebuilt(id: RightWall, tier: 2, price: 80);
        CampRepairTests.Worker(session: worked, survivorId: "survivor-02",
                kind: CampActivityKind.Building, targetId: RightWall, x: 22_500);
        for (int step = 0; step < 7; step++)
        {
            worked.Step(elapsedMilliseconds: 1000);
        }

        worked.Step(elapsedMilliseconds: 333);
        CampOrderTests.RoundTrip(session: worked);
        CampOrderTests.Structure(session: worked, id: RightWall).Order.ShouldNotBeNull().WorkDone
                .ShouldBe(expected: 7.333m);
        session.Step(elapsedMilliseconds: 1);
        CampRepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 900m);
    }

    /// <summary>
    /// E137: a repeated accepted rebuild replays once, also after a restore; a new sequence is OrderInProgress; a
    /// mid-rebuild round trip is byte-identical and keeps the frame, order and tier; completion commits once.
    /// </summary>
    [Fact]
    public void Phase07_E137_RebuildsCommitOnce()
    {
        FoundationSession session = Ruin(tier: 1);
        CampRepairTests.Purse(session: session, amount: 40);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication committed = CampOrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (CampActionStatus.Accepted, true));
        CampOrderTests.Root(session: session).ShouldBeSameAs(expected: committed);
        string terms = CampOrderTests.Terms(order: CampOrderTests.Structure(session: session, id: RightWall)
                .Order.ShouldNotBeNull()).ToString();
        CampOrderTests.RoundTrip(session: session);
        RunPublication restored = CampOrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (CampActionStatus.Accepted, true));
        Buy(session: session, sequence: 2, price: 20).ShouldBe(expected: (CampActionStatus.OrderInProgress, false));
        CampOrderTests.Root(session: session).ShouldBeSameAs(expected: restored);
        CampStructure kept = CampOrderTests.Structure(session: session, id: RightWall);
        (CampOrderTests.Terms(order: kept.Order.ShouldNotBeNull()).ToString(), kept.LastCompletedTier)
                .ShouldBe(expected: (terms, 1));
        CampRepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 62.5m);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 20);
        restored.World.Defenses.Count(predicate: defense => CampOrderTests.Same(left: defense.Id,
                right: RightWall)).ShouldBe(expected: 1);
        Near(session: session, done: 19.5m);
        List<CampEvent> seen = [.. CampOrderTests.Events(session: session)];
        CampRepairTests.Run(session: session, steps: 3, seen: seen);
        CampOrderTests.Structure(session: session, id: RightWall).CompletedTier.ShouldBe(expected: 1);
        CampRepairTests.Count(seen: seen, kind: CampEventKind.OrderCompleted, subject: RightWall)
                .ShouldBe(expected: 1);
        seen.Count(predicate: item => item.Kind == CampEventKind.Payment).ShouldBe(expected: 1);
    }

    /// <summary>E138: a host and a guest rebuilding one wall concurrently commit one frame, order and charge.</summary>
    [Fact]
    public async Task Phase07_E138_ConcurrentRebuildsCommitOneOrder()
    {
        FoundationSession session = Ruin(tier: 1);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampRepairTests.Purse(session: session, amount: 20);
        CampRepairTests.Purse(session: session, amount: 20, owner: guestId);
        RunPublication before = CampOrderTests.Root(session: session);
        (CampActionStatus, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 20)),
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 20, controller: guest)));
        results.Count(predicate: result => result == (CampActionStatus.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (CampActionStatus.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == CampActionStatus.Accepted ? SurvivorsMeleeTests.Owner : guestId;
        string loser = CampOrderTests.Same(left: winner, right: guestId) ? SurvivorsMeleeTests.Owner : guestId;
        RunPublication after = CampOrderTests.Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.World.Defenses.Count(predicate: defense => CampOrderTests.Same(left: defense.Id, right: RightWall))
                .ShouldBe(expected: 1);
        CampRecruitTests.NewEvents(before: before, after: after).ShouldBe(
                expected: [(CampEventKind.OrderAccepted, RightWall), (CampEventKind.Payment, winner)]);
        CampPaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        CampPaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 20);
        string published = CampOrderTests.Row(session: session, id: RightWall).GetRawText();
        CampOrderTests.RoundTrip(session: session);
        CampOrderTests.Row(session: session, id: RightWall).GetRawText().ShouldBe(expected: published);
        CampRepairTests.Line(session: session, id: RightWall).state.ShouldBe(expected: "Frame");
    }

    private const string Kind = "camp-rebuild";

    private const string RightWall = CampOrderTests.RightWall;

    private const string Outer = "left.wall.2";

    /// <summary>Gets each rebuild level with its price, work (worker-seconds) and maximum.</summary>
    private static (string id, int tier, int price, decimal work, decimal maximum)[] Cases { get; } =
    [
        (RightWall, 1, 20, 20m, 250m), (RightWall, 2, 80, 35m, 900m), (RightWall, 3, 220, 50m, 2200m),
        ("right.tower.1", 1, 40, 30m, 300m), ("right.tower.1", 2, 130, 45m, 800m),
        ("right.tower.1", 3, 310, 60m, 1600m), ("left.barracks.1", 1, 60, 40m, 300m),
        ("left.barracks.1", 2, 120, 60m, 450m), ("left.barracks.1", 3, 200, 80m, 600m),
        ("right.sawmill.1", 1, 50, 40m, 250m), ("right.sawmill.1", 2, 100, 60m, 375m),
        ("right.sawmill.1", 3, 160, 80m, 500m), ("right.workshop.1", 1, 80, 50m, 300m),
    ];

    /// <summary>Starts a plain session 2.5 u left of a destroyed structure with the completed main at a tier.</summary>
    private static FoundationSession Ruin(int tier, long? contactX = null, string id = RightWall, int main = 2)
    {
        long x = CampRepairTests.Locate(session: CampOrderTests.Plain(), id: id).x;
        FoundationSession session = CampOrderTests.Plain(contactX: contactX ?? x - 2_500);
        CampRecruitTests.MainTier(session: session, tier: main);
        CampRepairTests.Destroyed(session: session, id: id, lastTier: tier);
        return session;
    }

    /// <summary>Buys the rebuild of a destroyed structure at the tier with the completed main at tier 3.</summary>
    private static FoundationSession Rebuilt(string id, int tier, int price)
    {
        FoundationSession session = Ruin(tier: tier, id: id, main: 3);
        CampRepairTests.Purse(session: session, amount: price);
        CampRepairTests.Buy(session: session, sequence: 1, kind: Kind, site: id, price: price).ShouldBe(
                expected: (CampActionStatus.Accepted, false), customMessage: id);
        return session;
    }

    /// <summary>Starts a plain session at the main building with a destroyed main structure.</summary>
    private static FoundationSession MainRuin()
    {
        FoundationSession session = CampOrderTests.Plain(contactX: 0);
        CampRepairTests.Destroyed(session: session, id: RunCampSites.MainId, lastTier: 2);
        return session;
    }

    private static (CampActionStatus status, bool replayed) Buy(FoundationSession session, long sequence, int price,
            ItemActionController? controller = null)
    {
        return CampRepairTests.Buy(session: session, sequence: sequence, kind: Kind, site: RightWall, price: price,
                controller: controller);
    }

    /// <summary>Sets the rebuild's work done and gives it one Building worker at the world x.</summary>
    private static void Near(FoundationSession session, decimal done, string id = RightWall, long? x = null)
    {
        long at = x ?? (CampRepairTests.Locate(session: session, id: id).x - 2_500);
        CampOrderTests.EditStructure(session: session, id: id, edit: row =>
                row["Order"].ShouldNotBeNull()["WorkDone"] = done);
        CampRepairTests.Worker(session: session, survivorId: "survivor-02",
                kind: CampActivityKind.Building, targetId: id, x: at);
    }

    /// <summary>Replaces a structure's Defense row by a dead copy, as a committed hostile hit would.</summary>
    private static void Kill(FoundationSession session, string id)
    {
        RunWorld world = CampOrderTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                CampOrderTests.Same(left: row.Id, right: id) ? row with { Living = false, Health = 0 } : row)]))
                .ShouldBeTrue();
    }

    /// <summary>Sets the living health of a structure's Defense row.</summary>
    private static void Wound(FoundationSession session, decimal health)
    {
        RunWorld world = CampOrderTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                CampOrderTests.Same(left: row.Id, right: RightWall) ? row with { Health = health } : row)]))
                .ShouldBeTrue();
    }

    /// <summary>Adds left.clearing.1 to the captured territory, cleared or not.</summary>
    private static void Clearing(JsonObject root, bool cleared)
    {
        CampSeamTests.Rows(root: root, section: "Territory", name: "Clearings").Add(item: new JsonObject
        {
            ["Id"] = "left.clearing.1",
            ["Side"] = (int)SiteSide.Left,
            ["X"] = -50_000,
            ["Cleared"] = cleared,
            ["Order"] = null,
        });
    }
}

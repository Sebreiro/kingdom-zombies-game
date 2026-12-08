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

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves priced rebuilds: one camp-rebuild command restores a destroyed wall or tower at its last completed tier
/// through a quarter-health frame that grants nothing until workers complete it, while inner walls keep the border.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07RebuildTests
{
    /// <summary>Every blocked camp-rebuild returns its reason, keeps the publication and charges nothing.</summary>
    [Fact]
    public void Rebuild_BlockedRequests_RejectWithoutCharge()
    {
        Phase07RepairTests.Refused(session: Ruin(tier: 1, contactX: 25_000 - 3_001), kind: Kind, site: RightWall,
                price: 20, expected: RunCamp.Status.OutOfReach);
        FoundationSession ordered = Ruin(tier: 1);
        Phase07RepairTests.Purse(session: ordered, amount: 40);
        Buy(session: ordered, sequence: 1, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RepairTests.Refused(session: ordered, kind: Kind, site: RightWall, price: 20,
                expected: RunCamp.Status.OrderInProgress, sequence: 2);
        foreach ((FoundationSession session, string site) in Phase07RepairTests.Ineligible(unbounded: false))
        {
            Phase07RepairTests.Refused(session: session, kind: Kind, site: site, price: 20,
                    expected: RunCamp.Status.NotEligible);
        }

        FoundationSession living = Ruin(tier: 1);
        Phase07RepairTests.Completed(session: living, id: RightWall, tier: 1, health: 100);
        Phase07RepairTests.Refused(session: living, kind: Kind, site: RightWall, price: 20,
                expected: RunCamp.Status.NotEligible);
        Phase07RepairTests.Refused(session: MainRuin(), kind: Kind, site: RunCampSites.MainId, price: 20,
                expected: RunCamp.Status.NotEligible);
        Phase07RepairTests.Refused(session: Ruin(tier: 3), kind: Kind, site: RightWall, price: 220,
                expected: RunCamp.Status.TierRequired);
        foreach (bool listed in new[] { false, true })
        {
            FoundationSession trees = Phase07OrderTests.Plain(contactX: -72_500);
            Phase07RecruitTests.MainTier(session: trees, tier: 2);
            Phase07RepairTests.Destroyed(session: trees, id: Outer, lastTier: 1);
            if (listed)
            {
                Phase07OrderTests.Seed(session: trees, edit: root => Clearing(root: root, cleared: false));
            }

            Phase07RepairTests.Refused(session: trees, kind: Kind, site: Outer, price: 20,
                    expected: RunCamp.Status.TreesBlock);
        }

        foreach (int price in new[] { 19, 21 })
        {
            Phase07RepairTests.Refused(session: Ruin(tier: 1), kind: Kind, site: RightWall, price: price,
                    expected: RunCamp.Status.StaleQuote);
        }

        Phase07RepairTests.Refused(session: Ruin(tier: 1), kind: Kind, site: RightWall, price: 20,
                expected: RunCamp.Status.InsufficientMoney, money: 19);
        FoundationSession malformed = Phase07OrderTests.Plain(contactX: -25_000);
        Phase07RepairTests.Destroyed(session: malformed, id: Phase07RepairTests.Wall, lastTier: 1);
        Phase07RepairTests.Malformed(session: malformed, kind: Kind, price: 20);
    }

    /// <summary>One camp-rebuild row per destroyed wall or tower mirrors the handler status and price.</summary>
    [Fact]
    public void RebuildEligibility_DestroyedStructures_MirrorHandlerStatus()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -23_000);
        Phase07RecruitTests.MainTier(session: session, tier: 2);
        Phase07RepairTests.Destroyed(session: session, id: Phase07RepairTests.Wall, lastTier: 1);
        Phase07RepairTests.Destroyed(session: session, id: "left.tower.1", lastTier: 2);
        Phase07RepairTests.Destroyed(session: session, id: RightWall, lastTier: 1);
        Phase07RepairTests.Completed(session: session, id: "right.tower.1", tier: 1, health: 100);
        Phase07RepairTests.Seat(session: session, id: Outer, tier: 0, last: 0, order: null, body: null);
        Phase07RepairTests.Purse(session: session, amount: 25);
        RunCampActions.Eligibility[] rows = Phase07RepairTests.Rows(session: session, kind: Kind);
        rows.Select(selector: row => (row.TargetId, row.Price, row.Status)).ShouldBe(expected:
        [
            ("left.tower.1", (int?)130, RunCamp.Status.InsufficientMoney),
            (Phase07RepairTests.Wall, 20, RunCamp.Status.Accepted), (RightWall, 20, RunCamp.Status.OutOfReach),
        ]);
        Phase07RepairTests.Mirror(session: session, kind: Kind, rows: rows);
        RunWorld.Defense frame = Phase07OrderTests.Defense(session: session, id: Phase07RepairTests.Wall)
                .ShouldNotBeNull();
        (frame.Living, frame.Completed, frame.Health).ShouldBe(expected: (true, false, 62.5m));
        RunCampActions.Eligibility[] all = [.. RunCampActions.Eligibilities(root: Phase07OrderTests.Root(
                session: session), actor: Phase06MeleeTests.Survivor(session: session))];
        all.Where(predicate: row => Phase07OrderTests.Same(left: row.TargetId, right: Phase07RepairTests.Wall))
                .Select(selector: row => row.Kind).ShouldBeEmpty();
        Phase07RepairTests.Rows(session: session, kind: Kind).Select(selector: row => row.TargetId)
                .ShouldBe(expected: ["left.tower.1", RightWall]);
        Phase07RepairTests.Rows(session: MainRuin(), kind: Kind).ShouldBeEmpty();
    }

    /// <summary>A destroyed row reports its last completed tier; a frame reads tier 0 with the order tier.</summary>
    [Fact]
    public void DestroyedRow_PublicTier_ReportsLastCompletedTier()
    {
        FoundationSession session = Ruin(tier: 2);
        Phase07RepairTests.Line(session: session, id: RightWall).ShouldBe(expected: ("Destroyed", 2, 0m,
                (decimal?)900m, null, (int?)null, (decimal?)null, 0));
        Phase07RepairTests.Purse(session: session, amount: 80);
        Buy(session: session, sequence: 1, price: 80).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RepairTests.Line(session: session, id: RightWall).ShouldBe(expected: ("Frame", 0, 225m,
                (decimal?)900m, "Rebuild", (int?)2, (decimal?)35m, 0));
        Near(session: session, done: 34.5m);
        session.Step(elapsedMilliseconds: 1000);
        Phase07RepairTests.Line(session: session, id: RightWall).ShouldBe(expected: ("Completed", 2, 900m,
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
                Phase07RepairTests.Refused(session: Ruin(tier: tier, id: id, main: 3), kind: Kind, site: id,
                        price: stale, expected: RunCamp.Status.StaleQuote, money: 100);
            }

            Phase07RepairTests.Refused(session: Ruin(tier: tier, id: id, main: 3), kind: Kind, site: id,
                    price: price, expected: RunCamp.Status.InsufficientMoney, money: price - 1);
            FoundationSession session = Rebuilt(id: id, tier: tier, price: price);
            Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0, customMessage: id);
            Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: id).Order
                    .ShouldNotBeNull())
                    .ShouldBe(expected: (RunCampSites.OrderKind.Rebuild, tier, price, (decimal?)work, 0m, string.Empty,
                            Phase07OrderTests.Root(session: session).ElapsedMilliseconds), customMessage: id);
            RunWorld.Defense frame = Phase07OrderTests.Defense(session: session, id: id).ShouldNotBeNull();
            (frame.Living, frame.Completed, frame.Health, frame.Maximum).ShouldBe(expected: (true, false,
                    maximum / 4, (decimal?)maximum), customMessage: id);
            Near(session: session, done: work - 0.002m, id: id);
            session.Step(elapsedMilliseconds: 1);
            Phase07OrderTests.Structure(session: session, id: id).Order.ShouldNotBeNull().WorkDone
                    .ShouldBe(expected: work - 0.001m, customMessage: id);
            session.Step(elapsedMilliseconds: 1);
            RunCampSites.Structure done = Phase07OrderTests.Structure(session: session, id: id);
            (done.CompletedTier, done.LastCompletedTier, done.Order).ShouldBe(expected: (tier, tier, null),
                    customMessage: id);
            RunWorld.Defense body = Phase07OrderTests.Defense(session: session, id: id).ShouldNotBeNull();
            (body.Completed, body.Health, body.Maximum).ShouldBe(expected: (true, maximum, (decimal?)maximum),
                    customMessage: id);
        }

        Phase07RepairTests.Refused(session: Ruin(tier: 3, main: 2), kind: Kind, site: RightWall, price: 220,
                expected: RunCamp.Status.TierRequired);
    }

    /// <summary>
    /// E133: destroying the outer wall moves the border to the inner wall, which stays unchanged; the rebuild frame
    /// keeps the inner border until its completing publication restores the outer one.
    /// </summary>
    [Fact]
    public void Phase07_E133_InnerWallsRemainDuringRebuild()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: -72_500);
        Phase07RecruitTests.MainTier(session: session, tier: 2);
        Phase07OrderTests.Seed(session: session, edit: root => Clearing(root: root, cleared: true));
        Phase07RepairTests.Completed(session: session, id: Phase07RepairTests.Wall, tier: 1);
        Phase07RepairTests.Completed(session: session, id: "left.tower.1", tier: 1);
        Phase07RepairTests.Completed(session: session, id: Outer, tier: 1);
        Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -75_000);
        string inner = Phase07OrderTests.Others(session: session, except: Outer);
        Kill(session: session, id: Outer);
        session.Step(elapsedMilliseconds: 1000);
        RunCampSites.Structure ruin = Phase07OrderTests.Structure(session: session, id: Outer);
        (ruin.CompletedTier, ruin.LastCompletedTier).ShouldBe(expected: (0, 1));
        Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        Phase07OrderTests.Others(session: session, except: Outer).ShouldBe(expected: inner);
        Phase07RepairTests.Purse(session: session, amount: 20);
        Phase07RepairTests.Buy(session: session, sequence: 1, kind: Kind, site: Outer, price: 20).ShouldBe(
                expected: (RunCamp.Status.Accepted, false));
        Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        Near(session: session, done: 19.5m, id: Outer, x: -72_500);
        Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -25_000);
        session.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.Structure(session: session, id: Outer).CompletedTier.ShouldBe(expected: 1);
        Phase07OrderTests.Borders(session: session).left.ShouldBe(expected: -75_000);
        Phase07OrderTests.Others(session: session, except: Outer).ShouldBe(expected: inner);
    }

    /// <summary>
    /// E134: rebuild targets only destroyed walls and towers; unbuilt sites, living structures, the destroyed main,
    /// clearings, unknown sites and malformed requests are refused, and a workless rebuild keeps its frame and pay.
    /// </summary>
    [Fact]
    public void Phase07_E134_RebuildRejectsWithoutTargets()
    {
        FoundationSession unbuilt = Phase07OrderTests.Authored(contactX: -25_000);
        Phase07RepairTests.Refused(session: unbuilt, kind: Kind, site: Phase07RepairTests.Wall, price: 20,
                expected: RunCamp.Status.NotEligible);
        Phase07RepairTests.Rows(session: unbuilt, kind: "camp-build").ShouldContain(elementPredicate: row =>
                Phase07OrderTests.Same(left: row.TargetId, right: Phase07RepairTests.Wall));
        FoundationSession living = Ruin(tier: 1);
        Phase07RepairTests.Completed(session: living, id: RightWall, tier: 1);
        Phase07RepairTests.Refused(session: living, kind: Kind, site: RightWall, price: 20,
                expected: RunCamp.Status.NotEligible);
        FoundationSession main = MainRuin();
        Phase07RepairTests.Refused(session: main, kind: Kind, site: RunCampSites.MainId, price: 20,
                expected: RunCamp.Status.NotEligible);
        foreach (string site in new[] { "left.clearing.1", "right.wall.9" })
        {
            Phase07RepairTests.Refused(session: Ruin(tier: 1), kind: Kind, site: site, price: 20,
                    expected: RunCamp.Status.NotEligible);
        }

        FoundationSession session = Ruin(tier: 1);
        Phase07RepairTests.Purse(session: session, amount: 40);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        foreach (string text in new[] { "{}", "{\"Site\":\"right.wall.1\",\"Price\":20,\"Extra\":1}" })
        {
            using var request = JsonDocument.Parse(json: text);
            RunCampActions.Submit(session: session, controller: Phase06MeleeTests.Control(), sequence: text.Length,
                    kind: Kind, request: request.RootElement).ShouldBe(expected: (RunCamp.Status.InvalidAction, false));
        }

        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: before);
        Buy(session: session, sequence: 100, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RepairTests.Refused(session: session, kind: Kind, site: RightWall, price: 20,
                expected: RunCamp.Status.OrderInProgress, sequence: 101);
        string terms = Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall)
                .Order.ShouldNotBeNull()).ToString();
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall).Order
                .ShouldNotBeNull()).ToString().ShouldBe(expected: terms);
        Phase07RepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 62.5m);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 20);
    }

    /// <summary>
    /// E135: a rebuild frame destroyed in the step that would complete it ends without refund and is offered again
    /// at full price; a wall destroyed while upgrading is offered a rebuild at its old tier only.
    /// </summary>
    [Fact]
    public void Phase07_E135_DestructionBeatsRebuildCompletion()
    {
        FoundationSession session = Ruin(tier: 1);
        Phase07RepairTests.Purse(session: session, amount: 20);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Wound(session: session, health: 22);
        Near(session: session, done: 19.5m);
        Phase07RepairTests.Archer(session: session, id: "archer", x: 35_000);
        Phase07RepairTests.Fire(session: session, id: "archer", sequence: 1, at: 25_000);
        session.Step(elapsedMilliseconds: 1000);
        Phase07OrderTests.OrderEvents(session: session).ShouldBe(expected:
                [(RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.OrderEnded, RightWall)]);
        RunCampSites.Structure ended = Phase07OrderTests.Structure(session: session, id: RightWall);
        (ended.CompletedTier, ended.LastCompletedTier, ended.Order).ShouldBe(expected: (0, 1, null));
        Phase07RepairTests.Line(session: session, id: RightWall).state.ShouldBe(expected: "Destroyed");
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 0);
        Phase07RepairTests.Rows(session: session, kind: Kind).ShouldHaveSingleItem().Price.ShouldBe(expected: 20);
        FoundationSession upgrading = Phase07OrderTests.Plain(contactX: 22_500);
        Phase07RecruitTests.MainTier(session: upgrading, tier: 2);
        Phase07RepairTests.Completed(session: upgrading, id: RightWall, tier: 1, health: 22);
        Phase07RepairTests.Purse(session: upgrading, amount: 80);
        List<RunCamp.Event> seen = [];
        Phase07RepairTests.Buy(session: upgrading, sequence: 1, kind: "camp-upgrade", site: RightWall, price: 60)
                .ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07RepairTests.Archer(session: upgrading, id: "archer", x: 35_000);
        Phase07RepairTests.Fire(session: upgrading, id: "archer", sequence: 1, at: 25_000);
        Phase07RepairTests.Run(session: upgrading, steps: 1, seen: seen);
        Phase07RepairTests.Rows(session: upgrading, kind: Kind).ShouldHaveSingleItem().ShouldBe(
                expected: new RunCampActions.Eligibility(kind: Kind, targetId: RightWall, price: 20,
                        status: RunCamp.Status.Accepted));
        Phase07RepairTests.Refused(session: upgrading, kind: Kind, site: RightWall, price: 80,
                expected: RunCamp.Status.StaleQuote, sequence: 2);
        Buy(session: upgrading, sequence: 3, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        Phase07OrderTests.Defense(session: upgrading, id: RightWall).ShouldNotBeNull().Maximum
                .ShouldBe(expected: 250m);
        Near(session: upgrading, done: 19.5m);
        Phase07RepairTests.Run(session: upgrading, steps: 1, seen: seen);
        Phase07OrderTests.Structure(session: upgrading, id: RightWall).CompletedTier.ShouldBe(expected: 1);
        Phase07OrderTests.OrderEvents(session: upgrading).ShouldBe(expected:
        [
            (RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.OrderEnded, RightWall),
            (RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.OrderCompleted, RightWall),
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
            Phase07RepairTests.Health(session: Rebuilt(id: id, tier: tier, price: price), id: id)
                    .ShouldBe(expected: maximum * 0.25m, customMessage: id);
        }

        FoundationSession hit = Rebuilt(id: RightWall, tier: 1, price: 20);
        Phase07RepairTests.Archer(session: hit, id: "archer", x: 35_000);
        Phase07RepairTests.Fire(session: hit, id: "archer", sequence: 1, at: 25_000);
        hit.Step(elapsedMilliseconds: 1000);
        Phase07RepairTests.Health(session: hit, id: RightWall).ShouldBe(expected: 40.5m);
        FoundationSession session = Rebuilt(id: RightWall, tier: 2, price: 80);
        Near(session: session, done: 34.998m);
        session.Step(elapsedMilliseconds: 1);
        Phase07OrderTests.Structure(session: session, id: RightWall).Order.ShouldNotBeNull().WorkDone
                .ShouldBe(expected: 34.999m);
        Phase07OrderTests.Defense(session: session, id: RightWall).ShouldNotBeNull().Completed.ShouldBeFalse();
        FoundationSession worked = Rebuilt(id: RightWall, tier: 2, price: 80);
        Phase07RepairTests.Worker(session: worked, survivorId: "survivor-02",
                kind: RunCampPeople.ActivityKind.Building, targetId: RightWall, x: 22_500);
        for (int step = 0; step < 7; step++)
        {
            worked.Step(elapsedMilliseconds: 1000);
        }

        worked.Step(elapsedMilliseconds: 333);
        Phase07OrderTests.RoundTrip(session: worked);
        Phase07OrderTests.Structure(session: worked, id: RightWall).Order.ShouldNotBeNull().WorkDone
                .ShouldBe(expected: 7.333m);
        session.Step(elapsedMilliseconds: 1);
        Phase07RepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 900m);
    }

    /// <summary>
    /// E137: a repeated accepted rebuild replays once, also after a restore; a new sequence is OrderInProgress; a
    /// mid-rebuild round trip is byte-identical and keeps the frame, order and tier; completion commits once.
    /// </summary>
    [Fact]
    public void Phase07_E137_RebuildsCommitOnce()
    {
        FoundationSession session = Ruin(tier: 1);
        Phase07RepairTests.Purse(session: session, amount: 40);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted, false));
        FoundationSession.RunPublication committed = Phase07OrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: committed);
        string terms = Phase07OrderTests.Terms(order: Phase07OrderTests.Structure(session: session, id: RightWall)
                .Order.ShouldNotBeNull()).ToString();
        Phase07OrderTests.RoundTrip(session: session);
        FoundationSession.RunPublication restored = Phase07OrderTests.Root(session: session);
        Buy(session: session, sequence: 1, price: 20).ShouldBe(expected: (RunCamp.Status.Accepted, true));
        Buy(session: session, sequence: 2, price: 20).ShouldBe(expected: (RunCamp.Status.OrderInProgress, false));
        Phase07OrderTests.Root(session: session).ShouldBeSameAs(expected: restored);
        RunCampSites.Structure kept = Phase07OrderTests.Structure(session: session, id: RightWall);
        (Phase07OrderTests.Terms(order: kept.Order.ShouldNotBeNull()).ToString(), kept.LastCompletedTier)
                .ShouldBe(expected: (terms, 1));
        Phase07RepairTests.Health(session: session, id: RightWall).ShouldBe(expected: 62.5m);
        Phase07PaymentTests.Carried(session: session).ShouldBe(expected: 20);
        restored.World.Defenses.Count(predicate: defense => Phase07OrderTests.Same(left: defense.Id,
                right: RightWall)).ShouldBe(expected: 1);
        Near(session: session, done: 19.5m);
        List<RunCamp.Event> seen = [.. Phase07OrderTests.Events(session: session)];
        Phase07RepairTests.Run(session: session, steps: 3, seen: seen);
        Phase07OrderTests.Structure(session: session, id: RightWall).CompletedTier.ShouldBe(expected: 1);
        Phase07RepairTests.Count(seen: seen, kind: RunCamp.EventKind.OrderCompleted, subject: RightWall)
                .ShouldBe(expected: 1);
        seen.Count(predicate: item => item.Kind == RunCamp.EventKind.Payment).ShouldBe(expected: 1);
    }

    /// <summary>E138: a host and a guest rebuilding one wall concurrently commit one frame, order and charge.</summary>
    [Fact]
    public async Task Phase07_E138_ConcurrentRebuildsCommitOneOrder()
    {
        FoundationSession session = Ruin(tier: 1);
        RunItemActions.Controller guest = Phase06DeathTests.Join(session: session);
        string guestId = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        Phase07RepairTests.Purse(session: session, amount: 20);
        Phase07RepairTests.Purse(session: session, amount: 20, owner: guestId);
        FoundationSession.RunPublication before = Phase07OrderTests.Root(session: session);
        (RunCamp.Status, bool)[] results = await Task.WhenAll(
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 20)),
                Task.Run(function: () => Buy(session: session, sequence: 1, price: 20, controller: guest)));
        results.Count(predicate: result => result == (RunCamp.Status.Accepted, false)).ShouldBe(expected: 1);
        results.Count(predicate: result => result == (RunCamp.Status.OrderInProgress, false)).ShouldBe(expected: 1);
        string winner = results[0].Item1 == RunCamp.Status.Accepted ? Phase06MeleeTests.Owner : guestId;
        string loser = Phase07OrderTests.Same(left: winner, right: guestId) ? Phase06MeleeTests.Owner : guestId;
        FoundationSession.RunPublication after = Phase07OrderTests.Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.World.Defenses.Count(predicate: defense => Phase07OrderTests.Same(left: defense.Id, right: RightWall))
                .ShouldBe(expected: 1);
        Phase07RecruitTests.NewEvents(before: before, after: after).ShouldBe(
                expected: [(RunCamp.EventKind.OrderAccepted, RightWall), (RunCamp.EventKind.Payment, winner)]);
        Phase07PaymentTests.Carried(session: session, survivorId: winner).ShouldBe(expected: 0);
        Phase07PaymentTests.Carried(session: session, survivorId: loser).ShouldBe(expected: 20);
        string published = Phase07OrderTests.Row(session: session, id: RightWall).GetRawText();
        Phase07OrderTests.RoundTrip(session: session);
        Phase07OrderTests.Row(session: session, id: RightWall).GetRawText().ShouldBe(expected: published);
        Phase07RepairTests.Line(session: session, id: RightWall).state.ShouldBe(expected: "Frame");
    }

    private const string Kind = "camp-rebuild";

    private const string RightWall = Phase07OrderTests.RightWall;

    private const string Outer = "left.wall.2";

    /// <summary>Gets each wall and tower rebuild tier with its price, work (worker-seconds) and maximum.</summary>
    private static (string id, int tier, int price, decimal work, decimal maximum)[] Cases { get; } =
    [
        (RightWall, 1, 20, 20m, 250m), (RightWall, 2, 80, 35m, 900m), (RightWall, 3, 220, 50m, 2200m),
        ("right.tower.1", 1, 40, 30m, 300m), ("right.tower.1", 2, 130, 45m, 800m),
        ("right.tower.1", 3, 310, 60m, 1600m),
    ];

    /// <summary>Starts a plain session 2.5 u left of a destroyed structure with the completed main at a tier.</summary>
    private static FoundationSession Ruin(int tier, long? contactX = null, string id = RightWall, int main = 2)
    {
        long x = Phase07RepairTests.Locate(session: Phase07OrderTests.Plain(), id: id).x;
        FoundationSession session = Phase07OrderTests.Plain(contactX: contactX ?? x - 2_500);
        Phase07RecruitTests.MainTier(session: session, tier: main);
        Phase07RepairTests.Destroyed(session: session, id: id, lastTier: tier);
        return session;
    }

    /// <summary>Buys the rebuild of a destroyed structure at the tier with the completed main at tier 3.</summary>
    private static FoundationSession Rebuilt(string id, int tier, int price)
    {
        FoundationSession session = Ruin(tier: tier, id: id, main: 3);
        Phase07RepairTests.Purse(session: session, amount: price);
        Phase07RepairTests.Buy(session: session, sequence: 1, kind: Kind, site: id, price: price).ShouldBe(
                expected: (RunCamp.Status.Accepted, false), customMessage: id);
        return session;
    }

    /// <summary>Starts a plain session at the main building with a destroyed main structure.</summary>
    private static FoundationSession MainRuin()
    {
        FoundationSession session = Phase07OrderTests.Plain(contactX: 0);
        Phase07RepairTests.Destroyed(session: session, id: RunCampSites.MainId, lastTier: 2);
        return session;
    }

    private static (RunCamp.Status status, bool replayed) Buy(FoundationSession session, long sequence, int price,
            RunItemActions.Controller? controller = null)
    {
        return Phase07RepairTests.Buy(session: session, sequence: sequence, kind: Kind, site: RightWall, price: price,
                controller: controller);
    }

    /// <summary>Sets the rebuild's work done and gives it one Building worker at the world x.</summary>
    private static void Near(FoundationSession session, decimal done, string id = RightWall, long? x = null)
    {
        long at = x ?? (Phase07RepairTests.Locate(session: session, id: id).x - 2_500);
        Phase07OrderTests.EditStructure(session: session, id: id, edit: row =>
                row["Order"].ShouldNotBeNull()["WorkDone"] = done);
        Phase07RepairTests.Worker(session: session, survivorId: "survivor-02",
                kind: RunCampPeople.ActivityKind.Building, targetId: id, x: at);
    }

    /// <summary>Replaces a structure's Defense row by a dead copy, as a committed hostile hit would.</summary>
    private static void Kill(FoundationSession session, string id)
    {
        RunWorld world = Phase07OrderTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                Phase07OrderTests.Same(left: row.Id, right: id) ? row with { Living = false, Health = 0 } : row)]))
                .ShouldBeTrue();
    }

    /// <summary>Sets the living health of a structure's Defense row.</summary>
    private static void Wound(FoundationSession session, decimal health)
    {
        RunWorld world = Phase07OrderTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                Phase07OrderTests.Same(left: row.Id, right: RightWall) ? row with { Health = health } : row)]))
                .ShouldBeTrue();
    }

    /// <summary>Adds left.clearing.1 to the captured territory, cleared or not.</summary>
    private static void Clearing(JsonObject root, bool cleared)
    {
        Phase07CampSeamTests.Rows(root: root, section: "Territory", name: "Clearings").Add(item: new JsonObject
        {
            ["Id"] = "left.clearing.1",
            ["Side"] = (int)RunCampSites.Side.Left,
            ["X"] = -50_000,
            ["Cleared"] = cleared,
            ["Order"] = null,
        });
    }
}

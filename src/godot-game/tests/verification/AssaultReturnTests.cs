using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the way home of a squad (ARMY-03): a free recall or a destroyed target turns it back once, it walks home, and
/// its side can send again when the last living member is back. The camp of these tests has its main building at 0, and
/// positions are world positions in subunits. Without a wall the border is at -12,000 and the left rally at -9,000.
/// </summary>
[Trait("Tier", "1")]
public sealed class AssaultReturnTests
{
    /// <summary>
    /// A player calls a squad back through the entry that a LAN message uses. The members turn around in the next step
    /// and walk home. While one of them is out, the offer counts them and a send is refused. Then the order is gone,
    /// all are stationed, and the next squad gets the next number.
    /// </summary>
    [Fact]
    public void RecallTracer_FreeRecall_BringsTheSquadHome()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -40_000));
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        AssaultOrder sent = Order(session: session).ShouldNotBeNull();
        RallyOffer offer = RallyOrderTests.Offer(session: session);
        (offer.State, offer.Out, offer.OnTheWay, offer.Target, offer.Status).ShouldBe(expected:
                (RallyState.Out, 8, 0, "left.portal.1", CampActionStatus.SquadOut));
        Rows(session: session).ShouldBe(expected:
                [("camp-assault", 25, CampActionStatus.SquadOut), ("camp-recall", 0, CampActionStatus.Accepted)]);
        long revision = Root(session: session).Snapshot.Revision;
        session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"), key: (Player, 1, 2),
                kind: "camp-recall", request: JsonSerializer.SerializeToElement(value: new
                {
                    Rally = "left.rally",
                    Order = "assault.left.1",
                })).ShouldBe(expected: ("Accepted", false, revision + 1));
        RallyOrderTests.Fact(order: Order(session: session).ShouldNotBeNull()).ShouldBe(expected: Returned(
                order: sent));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 25);
        session.Step(elapsedMilliseconds: 1);
        sent.Members.ToList().ForEach(action: member => WalksHome(session: session, id: member));
        for (int step = 0; step < 15 && Order(session: session) is not null; step++)
        {
            offer = RallyOrderTests.Offer(session: session);
            (offer.State, offer.Out, offer.OnTheWay, offer.Target, offer.Status).ShouldBe(expected:
                    (RallyState.Returning, 0, 8, "left.portal.1", CampActionStatus.SquadReturning));
            Rows(session: session).ShouldBe(expected: [("camp-assault", 25, CampActionStatus.SquadReturning),
                ("camp-recall", 0, CampActionStatus.SquadReturning)]);
            session.Step(elapsedMilliseconds: 1000);
        }

        offer = RallyOrderTests.Offer(session: session);
        (offer.State, offer.Out, offer.OnTheWay, offer.Target, offer.Stationed).ShouldBe(expected:
                (RallyState.None, 0, 0, null, 8));
        Outermost(session: session, ids: sent.Members).ShouldBeGreaterThanOrEqualTo(expected: -12_000);
        Kinds(session: session, ids: sent.Members).ShouldBe(expected: [CampActivityKind.Idle]);
        RallyOrderTests.Send(session: session, sequence: 3).ShouldBe(expected: (CampActionStatus.Accepted, false));
        Order(session: session).ShouldNotBeNull().Id.ShouldBe(expected: "assault.left.2");
    }

    /// <summary>
    /// A returning squad beside a living portal does not strike or shoot it. The same squad without a recall does.
    /// </summary>
    [Fact]
    public void Return_AtThePortal_StrikesNoMore()
    {
        foreach (bool recalled in new[] { false, true })
        {
            FoundationSession session = RallyOrderTests.Marching(fighters: [.. RallyOrderTests.Mixed(first: 2,
                    melee: 4, archers: 0, x: -99_000), .. RallyOrderTests.Mixed(first: 6, melee: 0, archers: 4,
                            x: -90_000)]);
            if (recalled)
            {
                Call(session: session);
            }

            session.Step(elapsedMilliseconds: 50);
            Root(session: session).Combat.Arrows.IsEmpty.ShouldBe(expected: recalled);
            session.Step(elapsedMilliseconds: 500);
            (PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.1").Health == 2500).ShouldBe(
                    expected: recalled);
        }
    }

    /// <summary>
    /// Any player at the rally calls the squad back, also the one of another player. A player at the other rally
    /// cannot, with either rally in the request.
    /// </summary>
    [Fact]
    public void Recall_AnotherPlayer_NeedsTheRightRally()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -40_000, first: 3));
        ItemActionController guest = Guest(session: session, x: 9000);
        RunPublication before = Root(session: session);
        RallyOrderTests.Recall(session: session, sequence: 1, controller: guest).ShouldBe(expected:
                (CampActionStatus.OutOfReach, false));
        RallyOrderTests.Recall(session: session, sequence: 2, rally: "right.rally", controller: guest).ShouldBe(
                expected: (CampActionStatus.SquadReturning, false));
        Root(session: session).ShouldBeSameAs(expected: before);
        CampRecruitTests.Place(session: session, id: "survivor-02", position: -9000);
        RallyOrderTests.Recall(session: session, sequence: 3, controller: guest).ShouldBe(expected:
                (CampActionStatus.Accepted, false));
        AssaultOrder order = Order(session: session).ShouldNotBeNull();
        (order.Phase, order.Payer).ShouldBe(expected: (AssaultPhase.Returning, Player));
    }

    /// <summary>
    /// Each of the four causes turns the squad back once and in its own publication: a recall, the blow of the squad, a
    /// blow of the player between two steps, and an arrow of a warrior on no order while the squad is on its way. No
    /// other fact of the order changes, and nobody is moved.
    /// </summary>
    [Theory]
    [InlineData("recall")]
    [InlineData("success")]
    [InlineData("strike")]
    [InlineData("arrow")]
    public void Return_EachCause_StartsOnce(string cause)
    {
        long x = CampOrderTests.Same(left: cause, right: "success") ? -99_000 : -50_000;
        FoundationSession session = RallyOrderTests.Marching(fighters: [.. Squad(x: x),
            .. RallyOrderTests.Mixed(first: 10, melee: 0, archers: 1, x: x)]);
        AssaultOrder sent = Order(session: session).ShouldNotBeNull();
        sent.Members.ShouldBe(expected: RallyOrderTests.Ids(first: 2, count: 8));
        PortalBarrierTests.Hurt(session: session, portalId: "left.portal.1", health: 5);
        session.Step(elapsedMilliseconds: 0);
        RunPublication before = Root(session: session);
        Order(session: session).ShouldNotBeNull().Phase.ShouldBe(expected: AssaultPhase.Outbound);
        Cause(session: session, cause: cause);
        (PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.1").DestroyedAt is null).ShouldBe(
                expected: CampOrderTests.Same(left: cause, right: "recall"));
        RallyOrderTests.Fact(order: Order(session: session).ShouldNotBeNull()).ShouldBe(expected: Returned(
                order: sent));
        foreach (string member in sent.Members)
        {
            Math.Abs(value: CampSafetyTests.Position(session: session, id: member) - CampSafetyTests.Find(
                    root: before, id: member).PositionSubunitsExact).ShouldBeLessThanOrEqualTo(expected: 3 * (Root(
                            session: session).ElapsedMilliseconds - before.ElapsedMilliseconds));
        }

        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 250);
            RallyOrderTests.Fact(order: Order(session: session).ShouldNotBeNull()).ShouldBe(expected: Returned(
                    order: sent));
            sent.Members.ToList().ForEach(action: member => WalksHome(session: session, id: member));
        }

        Root(session: session).Campaign.LastOrder.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Two squads are out and the portal of the right one falls. Only the right squad turns back.
    /// </summary>
    [Fact]
    public void Return_PortalOfTheOtherSquad_ChangesNothing()
    {
        FoundationSession session = RallyOrderTests.Muster(fighters: [.. Squad(x: -50_000),
            .. RallyOrderTests.Mixed(first: 10, melee: 4, archers: 4, x: 50_000, side: SiteSide.Right),
            .. RallyOrderTests.Mixed(first: 18, melee: 1, archers: 0, x: 50_000, side: SiteSide.Right)]);
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        RallyOrderTests.Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        CampRecruitTests.Place(session: session, id: Player, position: 9000);
        RallyOrderTests.Send(session: session, sequence: 2, rally: "right.rally", target: "right.portal.1").status
                .ShouldBe(expected: CampActionStatus.Accepted);
        ImmutableArray<AssaultOrder> sent = Root(session: session).Campaign.Orders;
        CampVictoryTests.Destroy(session: session, portal: "right.portal.1", id: "survivor-18");
        Root(session: session).Campaign.Orders.Select(selector: RallyOrderTests.Fact).ShouldBe(expected:
                [RallyOrderTests.Fact(order: sent[0]), Returned(order: sent[1])]);
    }

    /// <summary>
    /// E113: a second recall answers SquadReturning and changes nothing, and the first one replays Accepted. With no
    /// squad, and with a newer one on its way, the old order ID answers SquadReturning and the new squad goes on.
    /// </summary>
    [Fact]
    public void Phase08_E113_LateRecall_NeverHitsANewerSquad()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -40_000));
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        Call(session: session);
        RunPublication called = Root(session: session);
        RallyOrderTests.Recall(session: session, sequence: 3).ShouldBe(expected:
                (CampActionStatus.SquadReturning, false));
        RallyOrderTests.Recall(session: session, sequence: 3).ShouldBe(expected:
                (CampActionStatus.SquadReturning, true));
        Root(session: session).ShouldBeSameAs(expected: called);
        Put(session: session, x: -11_000, ids: RallyOrderTests.Ids(first: 2, count: 8));
        session.Step(elapsedMilliseconds: 1);
        Order(session: session).ShouldBeNull();
        RunPublication free = Root(session: session);
        RallyOrderTests.Recall(session: session, sequence: 4).ShouldBe(expected:
                (CampActionStatus.SquadReturning, false));
        Root(session: session).ShouldBeSameAs(expected: free);
        RallyOrderTests.Send(session: session, sequence: 5).status.ShouldBe(expected: CampActionStatus.Accepted);
        RunPublication newer = Root(session: session);
        RallyOrderTests.Recall(session: session, sequence: 6).ShouldBe(expected:
                (CampActionStatus.SquadReturning, false));
        Root(session: session).ShouldBeSameAs(expected: newer);
        AssaultOrder order = Order(session: session).ShouldNotBeNull();
        (order.Id, order.Phase).ShouldBe(expected: ("assault.left.2", AssaultPhase.Outbound));
    }

    /// <summary>E113: the same recall sent again replays Accepted, and nothing changes a second time.</summary>
    [Fact]
    public void RepeatedSequence_ReplaysAccepted()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -40_000));
        Call(session: session);
        RunPublication called = Root(session: session);
        RallyOrderTests.Recall(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, true));
        Root(session: session).ShouldBeSameAs(expected: called);
        FoundationSession restored = PortalDefenseTests.Restored(session: session);
        RallyOrderTests.Recall(session: restored, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, true));
        RallyOrderTests.Fact(order: Order(session: restored).ShouldNotBeNull()).ShouldBe(expected:
                RallyOrderTests.Fact(order: Order(session: session).ShouldNotBeNull()));
    }

    /// <summary>
    /// E114: the recall and the end of the portal give one return of one order, whichever is first, and also when one
    /// moment holds both.
    /// </summary>
    [Fact]
    public void Phase08_E114_RecallAndDestruction_GiveOneReturn()
    {
        foreach (bool recallFirst in new[] { true, false })
        {
            FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -50_000));
            string expected = Returned(order: Order(session: session).ShouldNotBeNull());
            PortalBarrierTests.Hurt(session: session, portalId: "left.portal.1", health: 5);
            if (recallFirst)
            {
                Call(session: session);
                Strike(session: session);
            }
            else
            {
                Strike(session: session);
                CampRecruitTests.Place(session: session, id: Player, position: -9000);
                RallyOrderTests.Recall(session: session, sequence: 2).ShouldBe(expected:
                        (CampActionStatus.SquadReturning, false));
            }

            RallyOrderTests.Fact(order: Order(session: session).ShouldNotBeNull()).ShouldBe(expected: expected);
            Root(session: session).Campaign.LastOrder.ShouldBe(expected: 1);
        }

        RunPublication root = Root(session: RallyOrderTests.Marching(fighters: Squad(x: -50_000)));
        CampBundle candidate = RunCampPolicy.Of(root: root);
        RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 1, candidate: Struck(
                bundle: candidate, world: candidate.World), campaign: AssaultProgress.Return(campaign: root.Campaign,
                        orderId: "assault.left.1"))).Campaign.Orders.Select(selector: RallyOrderTests.Fact).ShouldBe(
                                expected: [Returned(order: root.Campaign.Orders.Single())]);
    }

    /// <summary>E114: two players recall at the same time. One starts the return and the other one is late.</summary>
    [Fact]
    public async Task TwoRecalls_GiveOneReturn()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -40_000, first: 3));
        ItemActionController guest = Guest(session: session, x: -9000);
        string expected = Returned(order: Order(session: session).ShouldNotBeNull());
        long revision = Root(session: session).Snapshot.Revision;
        (CampActionStatus status, bool)[] results = await Task.WhenAll(tasks:
        [
            Task.Run(function: () => RallyOrderTests.Recall(session: session, sequence: 2)),
            Task.Run(function: () => RallyOrderTests.Recall(session: session, sequence: 1, controller: guest)),
        ]);
        results.Select(selector: result => result.status).Order().ShouldBe(expected:
                [CampActionStatus.Accepted, CampActionStatus.SquadReturning]);
        Root(session: session).Snapshot.Revision.ShouldBe(expected: revision + 1);
        RallyOrderTests.Fact(order: Order(session: session).ShouldNotBeNull()).ShouldBe(expected: expected);
    }

    /// <summary>
    /// After its success the squad goes home and not on. The next portal is known and keeps its health, and no order
    /// names it, also after the squad is back.
    /// </summary>
    [Fact]
    public void Return_AfterSuccess_KeepsTheNextPortalAlone()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -99_000));
        CampOrderTests.Seed(session: session, edit: root => CampaignRootTests.Section(root: root)["Explored"] =
                JsonNode.Parse(json: """[{"From":-220000,"To":120000}]"""));
        PortalBarrierTests.Hurt(session: session, portalId: "left.portal.1", health: 5);
        decimal health = PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.2").Health;
        for (int step = 0; step < 4; step++)
        {
            session.Step(elapsedMilliseconds: 250);
            AssaultOrder order = Order(session: session).ShouldNotBeNull();
            (order.PortalId, order.Phase).ShouldBe(expected: ("left.portal.1", AssaultPhase.Returning));
        }

        RallyOrderTests.Offer(session: session).Next.ShouldBe(expected: "left.portal.2");
        Put(session: session, x: -11_000, ids: RallyOrderTests.Ids(first: 2, count: 8));
        session.Step(elapsedMilliseconds: 1);
        session.Step(elapsedMilliseconds: 250);
        Root(session: session).Campaign.Orders.ShouldBeEmpty();
        Root(session: session).Campaign.LastOrder.ShouldBe(expected: 1);
        PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.2").Health.ShouldBe(expected: health);
    }

    /// <summary>The send costs 25 carried money. The recall and the end of the order take and give nothing.</summary>
    [Fact]
    public void Return_CostsAndRefundsNothing()
    {
        FoundationSession session = RallyOrderTests.Muster(fighters: Squad(x: -9000, first: 3));
        _ = Guest(session: session, x: -9000);
        _ = CampRecruitTests.Fund(session: session, amount: 60);
        _ = CampRecruitTests.Fund(session: session, amount: 40, owner: "survivor-02");
        _ = CampCoherenceTests.Store(session: session, definitionId: "IT-01", quantity: 100);
        (long host, long guest, long stash) before = Money(session: session);
        (before.host, before.guest).ShouldBe(expected: (60, 40));
        RallyOrderTests.Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        (long, long, long) paid = (35, 40, before.stash);
        Money(session: session).ShouldBe(expected: paid);
        Put(session: session, x: -14_000, ids: RallyOrderTests.Ids(first: 3, count: 8));
        Call(session: session);
        Money(session: session).ShouldBe(expected: paid);
        for (int step = 0; step < 6 && Order(session: session) is not null; step++)
        {
            session.Step(elapsedMilliseconds: 250);
            Money(session: session).ShouldBe(expected: paid);
        }

        Order(session: session).ShouldBeNull();
    }

    /// <summary>
    /// A moment that destroys the portal and the main building is a defeat. The order stays as it is, because after the
    /// end of the run nobody gets a new goal.
    /// </summary>
    [Fact]
    public void Defeat_InTheSameMoment_LeavesTheOrder()
    {
        RunPublication root = Root(session: RallyOrderTests.Marching(fighters: Squad(x: -50_000)));
        CampBundle candidate = RunCampPolicy.Of(root: root);
        RunCampaign ended = RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 1,
                candidate: Struck(bundle: candidate, world: CampDefeatTests.WithMain(world: root.World, health: 0))))
                .Campaign;
        ended.Ended.ShouldBeTrue();
        ended.Portals.Count(predicate: portal => portal.DestroyedAt is not null).ShouldBe(expected: 1);
        ended.Orders.ShouldHaveSingleItem().ShouldBeSameAs(expected: root.Campaign.Orders.Single());
    }

    /// <summary>
    /// E108: seven members are back and wait at their post, and one is outside. In each root until its return the side
    /// is busy: a send with eight other ready warriors is refused for free. In the root in which it is back the order
    /// is gone, and the same send is accepted.
    /// </summary>
    [Fact]
    public void Phase08_E108_LastMember_FreesTheSlot()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: [.. Squad(x: -40_000),
            .. Squad(x: -40_000, first: 10)]);
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        Order(session: session).ShouldNotBeNull().Members.ShouldBe(expected: RallyOrderTests.Ids(first: 2, count: 8));
        Call(session: session);
        Put(session: session, x: -9000, ids: RallyOrderTests.Ids(first: 10, count: 8));
        string[] early = RallyOrderTests.Ids(first: 3, count: 7);
        Put(session: session, x: -11_000, ids: early);
        Put(session: session, x: -12_500, ids: "survivor-02");
        long sequence = 3;
        int waited = 0;
        for (int step = 0; step < 10 && (step == 0 || Order(session: session) is not null); step++)
        {
            session.Step(elapsedMilliseconds: 50);
            bool outside = CampSafetyTests.Position(session: session, id: "survivor-02") < -12_000;
            (Order(session: session) is not null).ShouldBe(expected: outside);
            if (!outside)
            {
                break;
            }

            waited++;
            RallyOffer offer = RallyOrderTests.Offer(session: session);
            (offer.Stationed, offer.Ready, offer.OnTheWay).ShouldBe(expected: (15, 8, 1));
            Kinds(session: session, ids: early).ShouldBe(expected: [CampActivityKind.AssaultReturning]);
            early.Select(selector: id => CampSafetyTests.Position(session: session, id: id)).Distinct().ShouldBe(
                    expected: [-11_000m]);
            RunPublication before = Root(session: session);
            RallyOrderTests.Send(session: session, sequence: sequence++).status.ShouldBe(expected:
                    CampActionStatus.SquadReturning);
            Root(session: session).ShouldBeSameAs(expected: before);
        }

        waited.ShouldBeGreaterThan(expected: 0);
        RallyOrderTests.Offer(session: session).Stationed.ShouldBe(expected: 16);
        RallyOrderTests.Send(session: session, sequence: sequence).status.ShouldBe(expected:
                CampActionStatus.Accepted);
        Order(session: session).ShouldNotBeNull().Id.ShouldBe(expected: "assault.left.2");
    }

    /// <summary>
    /// The members come home one after another. In every step the ones at home and the ones away are the whole side, on
    /// the way out and on the way back: a member inside the border counts as stationed at once. He is not ready before
    /// the order is over, so the ready ones are always those who stayed at home.
    /// </summary>
    [Fact]
    public void Return_EachStep_CountsTheWholeSide()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: [.. Squad(x: -40_000),
            .. Squad(x: -40_000, first: 10)]);
        Put(session: session, x: -9000, ids: RallyOrderTests.Ids(first: 10, count: 8));
        string[] squad = RallyOrderTests.Ids(first: 2, count: 8);
        for (int index = 0; index < squad.Length; index++)
        {
            Put(session: session, x: -12_500 - (index * 1500), ids: squad[index]);
        }

        Whole(session: session).ShouldBe(expected: (8, 8, 8, 0));
        Call(session: session);
        List<int> away = [];
        for (int step = 0; step < 80 && Order(session: session) is not null; step++)
        {
            int outside = squad.Count(predicate: id => CampSafetyTests.Position(session: session, id: id) < -12_000);
            int free = Free(session: session);
            Whole(session: session).ShouldBe(expected: (free + 8 - outside, free, 0, outside));
            away.Add(item: outside);
            session.Step(elapsedMilliseconds: 100);
        }

        away.Distinct().ShouldBe(expected: [8, 7, 6, 5, 4, 3, 2, 1]);
        int home = Free(session: session);
        Whole(session: session).ShouldBe(expected: (home, home, 0, 0));
    }

    /// <summary>
    /// E109: the present border counts. The outer wall falls while the squad walks, so its old place is not home any
    /// more and the squad walks to the next wall. A new outer wall around the squad brings it home at once.
    /// </summary>
    [Fact]
    public void Phase08_E109_CurrentBorder_CountsAsBack()
    {
        WorldDefense inner = CampRolesTests.Wall(id: "left.wall.1", x: -25_000);
        WorldDefense outer = CampRolesTests.Wall(id: "left.wall.2", x: -75_000);
        WorldDefense fallen = CampRolesTests.Wall(id: "left.wall.2", x: -75_000, living: false);
        string[] squad = RallyOrderTests.Ids(first: 2, count: 8);
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -76_000));
        CampRolesTests.Walls(session: session, defenses: [inner, outer]);
        CampRecruitTests.Place(session: session, id: Player, position: -70_000);
        Call(session: session);
        session.Step(elapsedMilliseconds: 1);
        CampRolesTests.Activity(session: session, id: "survivor-02").TargetId.ShouldBe(expected: "left.wall.2");
        CampRolesTests.Walls(session: session, defenses: [inner, fallen]);
        session.Step(elapsedMilliseconds: 750);
        Outermost(session: session, ids: squad).ShouldBeGreaterThan(expected: -75_000);
        CampRolesTests.Activity(session: session, id: "survivor-02").TargetId.ShouldBe(expected: "left.wall.1");
        Order(session: session).ShouldNotBeNull();
        CampRolesTests.Walls(session: session, defenses: [inner, outer]);
        Order(session: session).ShouldBeNull();

        FoundationSession walk = RallyOrderTests.Marching(fighters: Squad(x: -25_200));
        CampRolesTests.Walls(session: walk, defenses: [inner, fallen]);
        CampRecruitTests.Place(session: walk, id: Player, position: -20_000);
        Call(session: walk);
        for (int step = 0; step < 6; step++)
        {
            (Order(session: walk) is null).ShouldBe(expected: Outermost(session: walk, ids: squad) >= -25_000);
            walk.Step(elapsedMilliseconds: 50);
        }

        Order(session: walk).ShouldBeNull();
    }

    /// <summary>
    /// E109: a stand-in inside the border draws the members in. They are inside but in a fight, so the order stays. It
    /// ends in the step in which the fight is over.
    /// </summary>
    [Fact]
    public void FightInsideTheBorder_IsNotBack()
    {
        string[] squad = RallyOrderTests.Ids(first: 2, count: 8);
        FoundationSession session = RallyOrderTests.Marching(fighters: RallyOrderTests.Mixed(first: 2, melee: 8,
                archers: 0, x: -12_500));
        Call(session: session);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: 1000);
        for (int step = 0; step < 4; step++)
        {
            session.Step(elapsedMilliseconds: 250);
            Kinds(session: session, ids: squad).ShouldBe(expected: [CampActivityKind.Defending]);
            Order(session: session).ShouldNotBeNull().Phase.ShouldBe(expected: AssaultPhase.Returning);
            RallyOffer offer = RallyOrderTests.Offer(session: session);
            (offer.Stationed, offer.OnTheWay).ShouldBe(expected: (0, 8));
        }

        Outermost(session: session, ids: squad).ShouldBeGreaterThan(expected: -12_000);
        RallyOrderTests.Vanish(session: session);
        session.Step(elapsedMilliseconds: 1);
        Order(session: session).ShouldBeNull();
        Kinds(session: session, ids: squad).ShouldBe(expected: [CampActivityKind.Idle]);
    }

    /// <summary>
    /// E110: when the last member dies, on the way out or on the way back, the order is gone in the root of its death.
    /// No money comes back, and the side sends its other eight warriors at once.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Phase08_E110_NobodyLeft_ClosesWithoutRefund(bool returning)
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: [.. Squad(x: -40_000),
            .. Squad(x: -40_000, first: 10)]);
        Put(session: session, x: -9000, ids: RallyOrderTests.Ids(first: 10, count: 8));
        if (returning)
        {
            Call(session: session);
        }

        CampDefeatTests.Slay(session: session, victims: RallyOrderTests.Ids(first: 2, count: 7));
        Order(session: session).ShouldNotBeNull().Members.ShouldBe(expected: ["survivor-09"]);
        CampDefeatTests.Slay(session: session, victims: "survivor-09");
        Root(session: session).Campaign.Orders.ShouldBeEmpty();
        RallyOrderTests.Offer(session: session).State.ShouldBe(expected: RallyState.None);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        RallyOrderTests.Send(session: session, sequence: 3).status.ShouldBe(expected: CampActionStatus.Accepted);
        Order(session: session).ShouldNotBeNull().Members.ShouldBe(expected: RallyOrderTests.Ids(first: 10,
                count: 8));
    }

    /// <summary>
    /// E110: a dead player gets the last member. The order ends in the root of this respawn, on the way out and on the
    /// way back.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LastMemberTakenOver_ClosesAtOnce(bool returning)
    {
        FoundationSession session = RallyOrderTests.Fallen(last: true);
        if (returning)
        {
            Call(session: session);
        }

        Order(session: session).ShouldNotBeNull().Members.Length.ShouldBe(expected: 1);
        long revision = Root(session: session).Snapshot.Revision;
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "guest",
                deathGeneration: session.ReadSuccession(bindingId: "guest").ShouldNotBeNull().DeathGeneration
                        .ShouldNotBeNull(), sequence: 1)]).Single().Status.ShouldBe(expected:
                                SuccessionStatus.Assigned);
        Root(session: session).Snapshot.Revision.ShouldBe(expected: revision + 1);
        Root(session: session).Campaign.Orders.ShouldBeEmpty();
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
    }

    /// <summary>
    /// E111: one member dies, one gets a player and the others arrive, in four orders. Each leaves the list once and
    /// nobody joins it. The last part ends the order at once. In the end every run has the same people, sides and order
    /// number, and the members that came home keep their items and their place.
    /// </summary>
    [Fact]
    public void Phase08_E111_EachMember_LeavesOnce()
    {
        List<string> ends = [];
        foreach (string plan in new[]
        {
            "death takeover arrival", "takeover death arrival", "arrival takeover death", "arrival death takeover",
        })
        {
            FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -40_000));
            Call(session: session);
            RunPublication before = Root(session: session);
            string[] members = [.. Order(session: session).ShouldNotBeNull().Members];
            foreach (string part in plan.Split(separator: ' '))
            {
                Happen(session: session, part: part);
                string[] now = [.. Order(session: session)?.Members ?? []];
                now.ShouldBe(expected: members.Where(predicate: id => now.Contains(value: id,
                        comparer: StringComparer.Ordinal)));
                members = now;
            }

            Order(session: session).ShouldBeNull(customMessage: plan);
            session.Step(elapsedMilliseconds: 1);
            RunPublication after = Root(session: session);
            foreach (string id in _arriving)
            {
                CampSafetyTests.Find(root: after, id: id).PositionSubunitsExact.ShouldBe(expected: -11_000);
                after.Inventory.CarriedBy(survivorId: id).Select(selector: item => item.Id).ShouldBe(
                        expected: before.Inventory.CarriedBy(survivorId: id).Select(selector: item => item.Id));
                CampRolesTests.Activity(session: session, id: id).Kind.ShouldBeOneOf(expected:
                        [CampActivityKind.Idle, CampActivityKind.Guarding]);
            }

            ends.Add(item: string.Join(separator: ' ', values: after.Campaign.Warriors.Select(selector: row =>
                    row.SurvivorId + row.Side)) + after.Campaign.LastOrder.ToString(
                            provider: CultureInfo.InvariantCulture) + string.Join(separator: ' ',
                                    values: CampDefeatTests.People(session: session)));
        }

        ends.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 1);
        ends[0].ShouldNotContain(expected: "survivor-05", customMessage: ends[0]);
    }

    /// <summary>
    /// E112: the border is home, for both sides: with the last member exactly on it the order ends in the root of the
    /// recall, and one subunit outside it does not.
    /// </summary>
    [Theory]
    [InlineData(-12_000, true)]
    [InlineData(-12_001, false)]
    [InlineData(12_000, true)]
    [InlineData(12_001, false)]
    public void Phase08_E112_Border_IsInclusive(long x, bool back)
    {
        int side = Math.Sign(value: x);
        string name = side < 0 ? "left" : "right";
        FoundationSession session = RallyOrderTests.Muster(fighters: RallyOrderTests.Mixed(first: 2, melee: 4,
                archers: 4, x: side * 9000, side: side < 0 ? SiteSide.Left : SiteSide.Right));
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        CampRecruitTests.Place(session: session, id: Player, position: side * 9000);
        RallyOrderTests.Send(session: session, sequence: 1, rally: name + ".rally", target: name + ".portal.1")
                .status.ShouldBe(expected: CampActionStatus.Accepted);
        Put(session: session, x: side * 11_000, ids: RallyOrderTests.Ids(first: 3, count: 7));
        Put(session: session, x: x, ids: "survivor-02");
        RallyOrderTests.Recall(session: session, sequence: 2, rally: name + ".rally", order: "assault." + name + ".1")
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Root(session: session).Campaign.Orders.IsEmpty.ShouldBe(expected: back);
    }

    /// <summary>
    /// E112: a player 3,000 subunits from the rally can recall, and one at 3,001 gets OutOfReach on both sides of it.
    /// </summary>
    [Theory]
    [InlineData(-12_000, true)]
    [InlineData(-12_001, false)]
    [InlineData(-6000, true)]
    [InlineData(-5999, false)]
    public void Reach_IsInclusive(long x, bool reaches)
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -40_000));
        CampRecruitTests.Place(session: session, id: Player, position: x);
        RallyOrderTests.Recall(session: session, sequence: 2).status.ShouldBe(expected: reaches
                ? CampActionStatus.Accepted : CampActionStatus.OutOfReach);
        Order(session: session).ShouldNotBeNull().Phase.ShouldBe(expected: reaches ? AssaultPhase.Returning
                : AssaultPhase.Outbound);
    }

    /// <summary>
    /// By day and by night a returning member fights first and walks on in the decision that ends the fight. A hungry
    /// one and an archer without arrows make no trip to the full stash, and one with a meal eats it on the way. The
    /// trips start when the order is over.
    /// </summary>
    [Theory]
    [InlineData(1000)]
    [InlineData(601_000)]
    public void Return_AfterDefendingOrEating_WalksOn(long start)
    {
        string[] squad = RallyOrderTests.Ids(first: 2, count: 8);
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -20_000), bare: ["survivor-09"],
                start: start, prepare: camp =>
                {
                    _ = SurvivorsMeleeTests.Equip(session: camp, id: "IT-07", slot: "left-hand", owner: "survivor-09");
                    _ = CampReservesTests.Wear(session: camp, survivorId: "survivor-09", slot: "backpack",
                            definitionId: "IT-23");
                    _ = CampCoherenceTests.Store(session: camp, definitionId: "IT-08", quantity: 10);
                    _ = CampCoherenceTests.Store(session: camp, definitionId: "IT-02", quantity: 30);
                    _ = CampSaleTests.Carry(session: camp, definitionId: "IT-08", quantity: 1, owner: "survivor-03");
                });
        Call(session: session);
        foreach (string hungry in new[] { "survivor-02", "survivor-03", "survivor-09" })
        {
            session.TryUpdateVitals(survivorId: hungry, health: 100, stamina: 1).ShouldBeTrue();
        }

        CampSafetyTests.Threat(session: session, id: "hostile-1", x: -34_000);
        session.Step(elapsedMilliseconds: 1);
        Kinds(session: session, ids: squad).ShouldBe(expected: [CampActivityKind.Defending]);
        RallyOrderTests.Vanish(session: session);
        session.Step(elapsedMilliseconds: 1);
        squad.Where(predicate: id => !CampOrderTests.Same(left: id, right: "survivor-03")).ToList().ForEach(
                action: id => WalksHome(session: session, id: id));
        CampSafetyTests.Find(root: Root(session: session), id: "survivor-03").Stamina.ShouldBeGreaterThan(
                expected: 1);
        session.Step(elapsedMilliseconds: 1);
        for (int step = 0; step < 20 && Order(session: session) is not null; step++)
        {
            Kinds(session: session, ids: squad).ShouldBe(expected: [CampActivityKind.AssaultReturning]);
            session.TryUpdateVitals(survivorId: "survivor-02", health: 100, stamina: 1).ShouldBeTrue();
            session.Step(elapsedMilliseconds: 250);
        }

        Order(session: session).ShouldBeNull();
        session.Step(elapsedMilliseconds: 1);
        Kinds(session: session, ids: ["survivor-02", "survivor-09"]).ShouldBe(expected:
                [CampActivityKind.RestockingFood, CampActivityKind.RestockingArrows]);
    }

    /// <summary>
    /// A zombie on the way that is out of reach does not stop a returning member. Other camp work would stop there.
    /// </summary>
    [Fact]
    public void Return_FarHostileOnTheWay_WalksOn()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: RallyOrderTests.Mixed(first: 2, melee: 8,
                archers: 0, x: -40_000));
        Call(session: session);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: -24_999);
        session.Step(elapsedMilliseconds: 0);
        RallyOrderTests.Ids(first: 2, count: 8).ToList().ForEach(action: id => WalksHome(session: session, id: id));
    }

    /// <summary>
    /// A run that is saved on the way home goes on in the restored session with the same bytes, and the order ends in
    /// the same step.
    /// </summary>
    [Fact]
    public void Return_CapturedOnTheWay_ContinuesTheSame()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -16_000));
        Call(session: session);
        session.Step(elapsedMilliseconds: 250);
        FoundationSession restored = PortalDefenseTests.Restored(session: session);
        Order(session: restored).ShouldNotBeNull().Phase.ShouldBe(expected: AssaultPhase.Returning);
        CampCoherenceTests.LockStep(first: session, second: restored, steps: [250, 250, 500, 1000, 500]);
        Order(session: restored).ShouldBeNull();
    }

    /// <summary>Until the order ends, no step moves a member away from the camp or faster than it walks.</summary>
    [Fact]
    public void Return_WalkSpeed_IsNeverExceeded()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: Squad(x: -16_000));
        Call(session: session);
        for (int step = 0; step < 12 && Order(session: session) is not null; step++)
        {
            RunPublication before = Root(session: session);
            session.Step(elapsedMilliseconds: 250);
            foreach (string member in RallyOrderTests.Ids(first: 2, count: 8))
            {
                decimal speed = before.Definitions.Locomotion.WalkSpeed * RunLocomotion.Load(
                        inventory: before.Inventory, definitions: before.Definitions, survivorId: member).Speed;
                (CampSafetyTests.Position(session: session, id: member) - CampSafetyTests.Find(root: before,
                        id: member).PositionSubunitsExact).ShouldBeInRange(from: 0, to: speed * 250);
            }
        }

        Order(session: session).ShouldBeNull();
    }

    private const string Player = SurvivorsMeleeTests.Owner;

    /// <summary>
    /// The members that come home in E111. Of the others, survivor-02 gets a player and survivor-05 dies.
    /// </summary>
    private static readonly ImmutableArray<string> _arriving =
    [
        "survivor-03", "survivor-04", "survivor-06", "survivor-07", "survivor-08", "survivor-09",
    ];

    /// <summary>Lists four melee warriors and four archers of the left side at one place.</summary>
    private static (string id, bool archer, SiteSide side, long x)[] Squad(long x, int first = 2)
    {
        return RallyOrderTests.Mixed(first: first, melee: 4, archers: 4, x: x);
    }

    /// <summary>Calls the first left squad back as the player at the rally, with its second action.</summary>
    private static void Call(FoundationSession session)
    {
        RallyOrderTests.Recall(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
    }

    /// <summary>Adds a player who controls the second survivor and stands at a place.</summary>
    private static ItemActionController Guest(FoundationSession session, long x)
    {
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.Population.Leased(survivorId: "survivor-02").ShouldBeTrue();
        CampRecruitTests.Place(session: session, id: "survivor-02", position: x);
        return guest;
    }

    /// <summary>Moves survivors in the saved run. The next publication sees their new place.</summary>
    private static void Put(FoundationSession session, long x, params string[] ids)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (string id in ids)
            {
                CampSafetyTests.Move(root: root, id: id, x: x);
            }
        });
    }

    /// <summary>Makes one cause of a return happen. The present root is then the first one with the cause.</summary>
    private static void Cause(FoundationSession session, string cause)
    {
        switch (cause)
        {
            case "recall":
                Call(session: session);
                break;
            case "success":
                session.Step(elapsedMilliseconds: 50);
                break;
            case "strike":
                Strike(session: session);
                break;
            default:
                Shoot(session: session);
                break;
        }
    }

    /// <summary>Lets the player destroy the first left portal, which has 5 health, with its fists.</summary>
    private static void Strike(FoundationSession session)
    {
        CampRecruitTests.Place(session: session, id: Player, position: -98_500);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: -100_000, y: 1000))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// Lets an archer on no order shoot at the first left portal, which has 5 health. Until the arrow is there, the
    /// squad stays on its way out.
    /// </summary>
    private static void Shoot(FoundationSession session)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: "survivor-10", x: -92_000);
            CampSafetyTests.Survivor(root: root, id: "survivor-10")["Facing"] = -1;
        });
        session.AttackUncontrolled(survivorId: "survivor-10", sequence: Root(session: session).Snapshot.Revision + 1,
                aim: new CombatAim(x: -100_000, y: 1600)).Status.ShouldBe(expected: CombatStatus.Accepted);
        for (int step = 0; step < 20 && PortalDefenseTests.Portal(root: Root(session: session),
                id: "left.portal.1").DestroyedAt is null; step++)
        {
            Order(session: session).ShouldNotBeNull().Phase.ShouldBe(expected: AssaultPhase.Outbound);
            session.Step(elapsedMilliseconds: 50);
        }
    }

    /// <summary>
    /// Makes one part of E111 happen: a real death, a new player who gets the first free survivor, or the way home of
    /// everybody else.
    /// </summary>
    private static void Happen(FoundationSession session, string part)
    {
        switch (part)
        {
            case "death":
                CampDefeatTests.Slay(session: session, victims: "survivor-05");
                break;
            case "takeover":
                _ = SurvivorsDeathTests.Join(session: session);
                session.Population.Leased(survivorId: "survivor-02").ShouldBeTrue();
                break;
            default:
                Put(session: session, x: -11_000, ids: [.. _arriving]);
                session.Step(elapsedMilliseconds: 1);
                break;
        }
    }

    /// <summary>Adds a hit to a moment that destroys the first left portal.</summary>
    private static CampBundle Struck(CampBundle bundle, RunWorld world)
    {
        return new CampBundle(camp: bundle.Camp, population: bundle.Population, inventory: bundle.Inventory,
                world: world, combat: bundle.Combat.WithPortalHit(hit: PortalDefenseTests.Hit(portal: "left.portal.1",
                        damage: 9000)));
    }

    /// <summary>Gives every fact of an order as text, as it is after the start of its return.</summary>
    private static string Returned(AssaultOrder order)
    {
        return RallyOrderTests.Fact(order: order with { Phase = AssaultPhase.Returning });
    }

    /// <summary>Checks that a survivor walks to the refuge for its order.</summary>
    private static void WalksHome(FoundationSession session, string id)
    {
        CampActivity activity = CampRolesTests.Activity(session: session, id: id);
        (activity.Kind, activity.TargetId, CampSafetyTests.Intent(session: session, id: id)).ShouldBe(expected:
                (CampActivityKind.AssaultReturning, null, 1), customMessage: id);
    }

    /// <summary>Gets the different activities of some survivors.</summary>
    private static CampActivityKind[] Kinds(FoundationSession session, IEnumerable<string> ids)
    {
        return [.. ids.Select(selector: id => CampRolesTests.Activity(session: session, id: id).Kind).Distinct()];
    }

    /// <summary>Gets the place of the survivor that is farthest to the left.</summary>
    private static decimal Outermost(FoundationSession session, IEnumerable<string> ids)
    {
        return ids.Min(selector: id => CampSafetyTests.Position(session: session, id: id));
    }

    /// <summary>Gets the rally rows of the player.</summary>
    private static (string kind, int? price, CampActionStatus status)[] Rows(FoundationSession session)
    {
        return [.. RallyActions.Eligibility(root: Root(session: session), actor: SurvivorsMeleeTests.Survivor(
                session: session)).Select(selector: row => (row.Kind, row.Price, row.Status))];
    }

    /// <summary>Gets the carried money of both players and the money in the stash.</summary>
    private static (long host, long guest, long stash) Money(FoundationSession session)
    {
        return (CampPaymentTests.Carried(session: session), CampPaymentTests.Carried(session: session,
                survivorId: "survivor-02"), RunStash.StashQuantity(inventory: session.Inventory,
                        definitionId: "IT-01"));
    }

    /// <summary>Gets the four numbers of the offer that count warriors.</summary>
    private static (int stationed, int ready, int away, int onTheWay) Whole(FoundationSession session)
    {
        RallyOffer offer = RallyOrderTests.Offer(session: session);
        return (offer.Stationed, offer.Ready, offer.Out, offer.OnTheWay);
    }

    /// <summary>Gets how many warriors of the left side are on no order.</summary>
    private static int Free(FoundationSession session)
    {
        string[] members = [.. Order(session: session)?.Members ?? []];
        return Root(session: session).Campaign.Warriors.Count(predicate: row => row.Side == SiteSide.Left
                && !members.Contains(value: row.SurvivorId, comparer: StringComparer.Ordinal));
    }

    /// <summary>Gets the order of the left side, or null.</summary>
    private static AssaultOrder? Order(FoundationSession session)
    {
        return Root(session: session).Campaign.Orders.SingleOrDefault(predicate: order => order.Side == SiteSide.Left);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }
}

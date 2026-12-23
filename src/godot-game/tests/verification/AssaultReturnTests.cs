using System;
using System.Collections.Generic;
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
    public void Phase08_E113_RepeatedSequence_ReplaysAccepted()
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
    public async Task Phase08_E114_TwoRecalls_GiveOneReturn()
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

    private const string Player = SurvivorsMeleeTests.Owner;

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

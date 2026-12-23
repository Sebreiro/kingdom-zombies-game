using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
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

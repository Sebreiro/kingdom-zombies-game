using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the paid squads (ARMY-02): a player at a rally pays 25 carried money and sends eight warriors of that side to
/// its next known portal. The camp of these tests has its main building at 0, and positions are world positions in
/// subunits. The player stands at -8,000, so it reaches the left rally at -9,000.
/// </summary>
[Trait("Tier", "1")]
public sealed class RallyOrderTests
{
    /// <summary>
    /// A new camp shares its 16 warriors out, one of them sees the first left portal, and the player sends the squad
    /// of the left side through the entry that a LAN message uses. One publication takes the money, creates the order
    /// and gives each member its target.
    /// </summary>
    [Fact]
    public void RallyTracer_PaidSend_StartsAnOrder()
    {
        FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 8, archers: 8, x: 0), settled: false);
        CampRecruitTests.Place(session: session, id: "survivor-02", position: -76_000);
        session.Step(elapsedMilliseconds: 1);
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        RunPublication before = Root(session: session);
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Rally = "left.rally",
            Price = 25,
            Target = "left.portal.1",
        });
        (string status, bool replayed, long revision) = session.DispatchRunAction(
                identity: (session.Snapshot.SessionId, "local", "host"), key: (Player, 1, 1), kind: "camp-assault",
                request: request);
        (status, replayed).ShouldBe(expected: ("Accepted", false));
        RunPublication sent = Root(session: session);
        revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        sent.Snapshot.Revision.ShouldBe(expected: revision);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        AssaultOrder order = sent.Campaign.Orders.ShouldHaveSingleItem();
        (order.Id, order.Side, order.PortalId, order.Phase, order.Payer, order.StartedAt).ShouldBe(expected:
                ("assault.left.1", SiteSide.Left, "left.portal.1", AssaultPhase.Outbound, Player,
                        before.ElapsedMilliseconds));
        sent.Campaign.LastOrder.ShouldBe(expected: 1);
        order.Members.ShouldBe(expected: before.Campaign.Warriors.Where(predicate: row => row.Side == SiteSide.Left)
                .Select(selector: row => row.SurvivorId));
        order.Members.Length.ShouldBe(expected: 8);
        foreach (string member in order.Members)
        {
            CampActivity activity = CampRolesTests.Activity(session: session, id: member);
            (activity.Kind, activity.TargetId).ShouldBe(expected: (CampActivityKind.Assaulting, "left.portal.1"));
            sent.Camp.People.ReservedBy(survivorId: member).ShouldBeEmpty();
        }

        sent.Camp.People.Activities.Count(predicate: row => row.Kind == CampActivityKind.Assaulting).ShouldBe(
                expected: 8);
    }

    /// <summary>
    /// A member that was hauling drops its walk and its reservation for another item, and keeps the items it carries.
    /// </summary>
    [Fact]
    public void Send_HaulingMember_KeepsItsCargoOnly()
    {
        FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -9000));
        InventoryItem carried = CampSaleTests.Carry(session: session, definitionId: "IT-08", quantity: 1,
                owner: "survivor-02");
        long reserved = CampSafetyTests.StashItem(session: session);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Activities(root: root).Add(item: CampSafetyTests.ActivityRow(id: "survivor-02",
                    kind: CampActivityKind.Hauling, target: null, cargo: [carried.Id]));
            CampSafetyTests.People(root: root, name: "Reservations").Add(item: CampSafetyTests.ReservationRow(
                    item: reserved, id: "survivor-02"));
            CampSafetyTests.People(root: root, name: "Intents").Add(item: JsonNode.Parse(json: """
                    {"SurvivorId":"survivor-02","Direction":1}
                    """));
        });
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        Root(session: session).Camp.People.ReservedBy(survivorId: "survivor-02").Length.ShouldBe(expected: 1);
        Send(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPeopleState people = Root(session: session).Camp.People;
        CampActivity activity = people.ActivityOf(survivorId: "survivor-02").ShouldNotBeNull();
        activity.Kind.ShouldBe(expected: CampActivityKind.Assaulting);
        activity.Cargo.ShouldBe(expected: [carried.Id]);
        people.Reservations.ShouldBeEmpty();
        CampSafetyTests.Intent(session: session, id: "survivor-02").ShouldBe(expected: 0);
    }

    /// <summary>
    /// A member on the walk that only makes room leaves the list of that walk behind: it names own things and no goods,
    /// so the member may use them at once. A member that brings goods to the stash keeps them on its list.
    /// </summary>
    [Theory]
    [InlineData(1, true)]
    [InlineData(RoomWalk.Stage, false)]
    public void Send_MemberOnTheWayToTheStash_KeepsOnlyGoods(int stage, bool goods)
    {
        FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -9000));
        InventoryItem carried = CampSaleTests.Carry(session: session, definitionId: "IT-08", quantity: 1,
                owner: "survivor-02");
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonNode walk = CampSafetyTests.ActivityRow(id: "survivor-02", kind: CampActivityKind.Hauling,
                    target: RunWorld.StashId, cargo: [carried.Id]);
            walk["Stage"] = stage;
            CampSafetyTests.Activities(root: root).Add(item: walk);
        });
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        CampActivity before = Root(session: session).Camp.People.ActivityOf(survivorId: "survivor-02")
                .ShouldNotBeNull();
        (before.Stage, before.Cargo.Length, RoomWalk.Is(activity: before)).ShouldBe(expected: (stage, 1, !goods));
        Send(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampActivity sent = Root(session: session).Camp.People.ActivityOf(survivorId: "survivor-02")
                .ShouldNotBeNull();
        (sent.Kind, sent.Stage).ShouldBe(expected: (CampActivityKind.Assaulting, 0));
        long[] kept = goods ? [carried.Id] : [];
        sent.Cargo.ToArray().ShouldBe(expected: kept);
    }

    /// <summary>
    /// A recall needs the rally that the player stands at and the ID of its order: OutOfReach at the other rally,
    /// InvalidAction for a name that is no rally, and SquadReturning for another order. Nothing changes.
    /// </summary>
    [Fact]
    public void Recall_WrongRallyOrOrder_ChangesNothing()
    {
        FoundationSession session = Ready();
        Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        RunPublication sent = Root(session: session);
        Recall(session: session, sequence: 2, rally: "left.rally", order: "assault.left.2").ShouldBe(expected:
                (CampActionStatus.SquadReturning, false));
        Recall(session: session, sequence: 3, rally: "right.rally").ShouldBe(expected:
                (CampActionStatus.OutOfReach, false));
        Recall(session: session, sequence: 4, rally: "main").ShouldBe(expected:
                (CampActionStatus.InvalidAction, false));
        Root(session: session).ShouldBeSameAs(expected: sent);
    }

    /// <summary>
    /// E101: seven warriors that can fight are too few and eight are enough, also when the eighth has 1 health and
    /// only its fists. Without an explored next portal, or with none left, the offer names no target and the send
    /// answers NoTarget. A guessed portal gets the same answer as any wrong target, so it tells nothing.
    /// </summary>
    [Fact]
    public void Phase08_E101_SevenOrEight_DecidesTheSend()
    {
        FoundationSession seven = Muster(fighters: Mixed(first: 2, melee: 4, archers: 3, x: -9000));
        _ = CampRecruitTests.Fund(session: seven, amount: 25);
        Offer(session: seven).Ready.ShouldBe(expected: 7);
        Refuse(session: seven, sequence: 1, expected: CampActionStatus.NotEnoughReady);
        FoundationSession eight = Muster(fighters: Mixed(first: 2, melee: 5, archers: 3, x: -9000),
                bare: ["survivor-06"]);
        eight.TryUpdateVitals(survivorId: "survivor-06", health: 1, stamina: 100).ShouldBeTrue();
        _ = CampRecruitTests.Fund(session: eight, amount: 50);
        Send(session: eight, sequence: 1).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampPaymentTests.Carried(session: eight).ShouldBe(expected: 25);
        Members(session: eight).ShouldBe(expected: Ids(first: 2, count: 8));

        FoundationSession unknown = Ready(known: false);
        Offer(session: unknown).Next.ShouldBeNull();
        Refuse(session: unknown, sequence: 1, expected: CampActionStatus.NoTarget, target: null);
        Refuse(session: unknown, sequence: 2, expected: CampActionStatus.StaleQuote);
        Refuse(session: unknown, sequence: 3, expected: CampActionStatus.StaleQuote, target: "left.portal.9");
        FoundationSession none = Ready();
        Destroy(session: none, portals: ["left.portal.1", "left.portal.2", "left.portal.3"]);
        Offer(session: none).Next.ShouldBeNull();
        Refuse(session: none, sequence: 1, expected: CampActionStatus.NoTarget, target: null);
        Refuse(session: none, sequence: 2, expected: CampActionStatus.StaleQuote);
        FoundationSession second = Ready();
        Destroy(session: second, portals: ["left.portal.1"]);
        Refuse(session: second, sequence: 1, expected: CampActionStatus.NoTarget, target: null);
        CampOrderTests.Seed(session: second, edit: root => CampaignRootTests.Section(root: root)["Explored"] =
                JsonNode.Parse(json: """[{"From":-220000,"To":0}]"""));
        Send(session: second, sequence: 2, target: "left.portal.2").status.ShouldBe(expected:
                CampActionStatus.Accepted);
        Root(session: second).Campaign.Orders.Single().PortalId.ShouldBe(expected: "left.portal.2");
    }

    /// <summary>
    /// E102: the rally in the request decides the side, and the player must stand at it: 3,000 subunits away is in
    /// reach and 3,001 is not. An order on the left leaves the right side free, and each squad has only warriors of its
    /// own side and a portal of that side.
    /// </summary>
    [Fact]
    public void Phase08_E102_RallyInTheRequest_IsCheckedForReach()
    {
        foreach ((long x, bool reaches) in new[] { (-12_000L, true), (-12_001L, false), (-6000L, true),
            (-5999L, false) })
        {
            FoundationSession edge = Ready();
            CampRecruitTests.Place(session: edge, id: Player, position: x);
            RallyActions.Eligibility(root: Root(session: edge), actor: SurvivorsMeleeTests.Survivor(session: edge))
                    .Length.ShouldBe(expected: reaches ? 2 : 0);
            Send(session: edge, sequence: 1).status.ShouldBe(expected: reaches ? CampActionStatus.Accepted
                    : CampActionStatus.OutOfReach, customMessage: FormattableString.Invariant(formattable: $"{x}"));
        }

        FoundationSession session = Muster(fighters: [.. Mixed(first: 2, melee: 4, archers: 4, x: 0),
            .. Mixed(first: 10, melee: 4, archers: 4, x: 0, side: SiteSide.Right)]);
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        Refuse(session: session, sequence: 1, expected: CampActionStatus.OutOfReach, rally: "right.rally",
                target: "right.portal.1");
        Send(session: session, sequence: 2).status.ShouldBe(expected: CampActionStatus.Accepted);
        CampRecruitTests.Place(session: session, id: Player, position: 9000);
        Refuse(session: session, sequence: 3, expected: CampActionStatus.OutOfReach);
        Send(session: session, sequence: 4, rally: "right.rally", target: "right.portal.1").status.ShouldBe(
                expected: CampActionStatus.Accepted);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
        Root(session: session).Campaign.Orders.Select(selector: order => (order.Id, order.PortalId)).ShouldBe(
                expected: [("assault.left.1", "left.portal.1"), ("assault.right.2", "right.portal.1")]);
        Members(session: session).ShouldBe(expected: Ids(first: 2, count: 8));
        Members(session: session, side: SiteSide.Right).ShouldBe(expected: Ids(first: 10, count: 8));
    }

    /// <summary>E103: no known target, no warriors and no money each give their own reason, for free.</summary>
    [Fact]
    public void Phase08_E103_NothingToSend_NamesTheReason()
    {
        Refuse(session: Ready(known: false), sequence: 1, expected: CampActionStatus.NoTarget, target: null);
        FoundationSession nobody = Muster(fighters: []);
        _ = CampRecruitTests.Fund(session: nobody, amount: 25);
        RallyOffer empty = Offer(session: nobody);
        (empty.Stationed, empty.Ready, empty.Melee, empty.Archers, empty.Unarmed, empty.Squad.Length).ShouldBe(
                expected: (0, 0, 0, 0, 0, 0));
        Refuse(session: nobody, sequence: 1, expected: CampActionStatus.NotEnoughReady);
        FoundationSession poor = Muster(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -9000));
        CampPaymentTests.Carried(session: poor).ShouldBe(expected: 0);
        Refuse(session: poor, sequence: 1, expected: CampActionStatus.InsufficientMoney);
    }

    /// <summary>
    /// E104: the player reads an accepted offer, then one fact changes, and the send with the old terms is refused for
    /// free: a lost coin, a fallen warrior, a fallen wall that moves the rally away, a destroyed target, and an order
    /// that somebody else sent first.
    /// </summary>
    [Theory]
    [InlineData("coin", "InsufficientMoney")]
    [InlineData("warrior", "NotEnoughReady")]
    [InlineData("wall", "OutOfReach")]
    [InlineData("target", "StaleQuote")]
    [InlineData("order", "SquadOut")]
    public void Phase08_E104_ChangedFacts_AreCheckedAgain(string fact, string expected)
    {
        FoundationSession session = Muster(fighters: Mixed(first: 3, melee: 4, archers: 4, x: -9000));
        InventoryItem money = CampRecruitTests.Fund(session: session, amount: 25);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        long place = -9000;
        if (CampOrderTests.Same(left: fact, right: "wall"))
        {
            CampRolesTests.Walls(session: session, defenses: [CampRolesTests.Wall(id: "left.wall.1", x: -25_000)]);
            place = -20_000;
        }

        CampRecruitTests.Place(session: session, id: Player, position: place);
        CampRecruitTests.Place(session: session, id: "survivor-02", position: place);
        RallyActions.Eligibility(root: Root(session: session), actor: SurvivorsMeleeTests.Survivor(session: session))
                .Select(selector: row => (row.Kind, row.TargetId, row.Price, row.Status)).First().ShouldBe(
                        expected: ("camp-assault", "left.rally", 25, CampActionStatus.Accepted));
        switch (fact)
        {
            case "coin":
                session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items
                        .Select(selector: item => item.Id == money.Id ? item with { Quantity = 24 } : item)]))
                        .ShouldBeTrue();
                break;
            case "warrior":
                CampRecruitTests.KillAlone(session: session, victim: "survivor-05");
                break;
            case "wall":
                CampRolesTests.Walls(session: session, defenses: [CampRolesTests.Wall(id: "left.wall.1", x: -25_000,
                        living: false)]);
                break;
            case "target":
                PortalBarrierTests.Hurt(session: session, portalId: "left.portal.1", health: 1);
                PortalDefenseTests.Blow(session: session, portal: "left.portal.1", id: "survivor-05");
                break;
            default:
                _ = CampRecruitTests.Fund(session: session, amount: 25, owner: "survivor-02");
                Send(session: session, sequence: 1, controller: guest).status.ShouldBe(expected:
                        CampActionStatus.Accepted);
                break;
        }

        Refuse(session: session, sequence: 1, expected: Enum.Parse<CampActionStatus>(value: expected));
    }

    /// <summary>
    /// E105: exactly 25 carried money is enough, in one stack or in two, and leaves 0. With 24 the send is refused,
    /// also with 1,000 money in the shared stash. No send takes anything from the stash.
    /// </summary>
    [Fact]
    public void Phase08_E105_ExactMoney_IsEnough()
    {
        foreach (int[] stacks in new[] { new[] { 25 }, [10, 15], [24] })
        {
            FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -9000));
            for (int index = 0; index < stacks.Length; index++)
            {
                _ = CampRecruitTests.Fund(session: session, amount: stacks[index], x: index);
            }

            _ = CampCoherenceTests.Store(session: session, definitionId: "IT-01", quantity: 500);
            _ = CampCoherenceTests.Store(session: session, definitionId: "IT-01", quantity: 500);
            long stash = Stashed(session: session);
            stash.ShouldBeGreaterThanOrEqualTo(expected: 1000);
            if (stacks.Sum() < 25)
            {
                Refuse(session: session, sequence: 1, expected: CampActionStatus.InsufficientMoney);
            }
            else
            {
                Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
                CampPaymentTests.Carried(session: session).ShouldBe(expected: 0);
            }

            Stashed(session: session).ShouldBe(expected: stash);
        }
    }

    /// <summary>
    /// E106: the same sequence sent again gives the first answer as a replay, with one order, one payment and the same
    /// members. This also holds for the restored run, and for a refusal that would be accepted now.
    /// </summary>
    [Fact]
    public void Phase08_E106_RepeatedSequence_ChargesOnce()
    {
        FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 5, archers: 5, x: -9000));
        Refuse(session: session, sequence: 1, expected: CampActionStatus.InsufficientMoney);
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        Send(session: session, sequence: 1).ShouldBe(expected: (CampActionStatus.InsufficientMoney, true));
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 100);
        Send(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, false));
        RunPublication sent = Root(session: session);
        Send(session: session, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, true));
        Root(session: session).ShouldBeSameAs(expected: sent);
        FoundationSession restored = PortalDefenseTests.Restored(session: session);
        Send(session: restored, sequence: 2).ShouldBe(expected: (CampActionStatus.Accepted, true));
        CampPaymentTests.Carried(session: restored).ShouldBe(expected: 75);
        Members(session: restored).ShouldBe(expected: Members(session: session));
        Root(session: restored).Campaign.LastOrder.ShouldBe(expected: 1);
    }

    /// <summary>
    /// E107: two players send for the same side without a step between. The first one pays and the second one gets
    /// SquadOut for free, whoever is first, and also when both send at the same time. For two sides both pay.
    /// </summary>
    [Fact]
    public async Task Phase08_E107_TwoPlayers_FirstWins()
    {
        foreach (bool hostFirst in new[] { true, false })
        {
            (FoundationSession session, ItemActionController guest) = Pair(guestX: -9000);
            ItemActionController host = SurvivorsMeleeTests.Control();
            Send(session: session, sequence: 1, controller: hostFirst ? host : guest).status.ShouldBe(
                    expected: CampActionStatus.Accepted);
            Refuse(session: session, sequence: 1, expected: CampActionStatus.SquadOut,
                    controller: hostFirst ? guest : host);
            Purses(session: session).ShouldBe(expected: hostFirst ? (0, 25) : (25, 0));
            Root(session: session).Campaign.Orders.Single().Payer.ShouldBe(expected: hostFirst ? Player
                    : "survivor-02");
        }

        (FoundationSession race, ItemActionController other) = Pair(guestX: -9000);
        (CampActionStatus status, bool)[] results = await Task.WhenAll(tasks:
        [
            Task.Run(function: () => Send(session: race, sequence: 1)),
            Task.Run(function: () => Send(session: race, sequence: 1, controller: other)),
        ]);
        results.Select(selector: result => result.status).Order().ShouldBe(expected:
                [CampActionStatus.Accepted, CampActionStatus.SquadOut]);
        (long left, long right) = Purses(session: race);
        (left + right).ShouldBe(expected: 25);
        Root(session: race).Campaign.Orders.Length.ShouldBe(expected: 1);
        (FoundationSession sides, ItemActionController far) = Pair(guestX: 9000);
        Send(session: sides, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        Send(session: sides, sequence: 1, rally: "right.rally", target: "right.portal.1", controller: far).status
                .ShouldBe(expected: CampActionStatus.Accepted);
        Purses(session: sides).ShouldBe(expected: (0, 0));
        Root(session: sides).Campaign.Orders.Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// Each reason answers while every later reason in the fixed order is true too, so the test also proves the order.
    /// A dead player and an old control have no access. The publication stays the same instance, so no refusal costs
    /// money, starts an order or changes a person.
    /// </summary>
    [Theory]
    [InlineData("AccessLost", 0)]
    [InlineData("OutOfReach", 1)]
    [InlineData("SquadReturning", 2)]
    [InlineData("SquadOut", 3)]
    [InlineData("StaleQuote", 4)]
    [InlineData("NoTarget", 5)]
    [InlineData("NotEnoughReady", 6)]
    [InlineData("InsufficientMoney", 7)]
    public void Refusal_EveryReason_CostsNothing(string reason, int rank)
    {
        CampActionStatus expected = Enum.Parse<CampActionStatus>(value: reason);
        FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 4, archers: rank < 7 ? 3 : 4, x: -9000));
        _ = CampRecruitTests.Fund(session: session, amount: 24);
        CampRecruitTests.Place(session: session, id: Player, position: rank < 2 ? 0 : -9000);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject campaign = CampaignRootTests.Section(root: root);
            if (rank < 6)
            {
                campaign["Explored"] = new JsonArray();
            }

            if (rank < 4)
            {
                campaign["LastOrder"] = 1;
                campaign["Orders"] = new JsonArray(items: [Row(member: "survivor-02",
                        phase: rank < 3 ? AssaultPhase.Returning : AssaultPhase.Outbound)]);
            }
        });
        int price = rank < 5 ? 24 : 25;
        string? target = rank < 6 ? null : "left.portal.1";
        if (rank == 0)
        {
            Refuse(session: session, sequence: 1, expected: expected, price: price, target: target,
                    controller: new ItemActionController(sessionId: "combat", bindingId: "local", generation: 2));
            CampRecruitTests.Kill(session: session);
        }

        Refuse(session: session, sequence: 1, expected: expected, price: price, target: target);
    }

    /// <summary>
    /// A request of a wrong form is an InvalidAction for free, and a price that no offer has is a StaleQuote. A run
    /// without a camp has no rally.
    /// </summary>
    [Fact]
    public void Request_WrongForm_IsInvalid()
    {
        FoundationSession session = Ready();
        RunPublication before = Root(session: session);
        string[] forms =
        [
            """{"Rally":"left.rally","Price":"25","Target":"left.portal.1"}""",
            """{"Rally":"left.rally","Price":25.5,"Target":"left.portal.1"}""",
            """{"Rally":"left.rally","Price":25,"Target":7}""",
            """{"Rally":"left.rally","Price":25,"Target":"left.portal.1","Free":true}""",
            """{"Rally":"left.rally","Price":25}""", """{"Rally":null,"Price":25,"Target":"left.portal.1"}""",
            """{"Rally":"","Price":25,"Target":"left.portal.1"}""",
            """{"Rally":"left.rally","Price":25,"Target":""}""",
            """{"Rally":"left.portal.1","Price":25,"Target":"left.portal.1"}""",
            "{\"Rally\":\"left.rally\",\"Price\":25,\"Target\":\"" + new string(c: 'x', count: 129) + "\"}",
        ];
        long sequence = 0;
        foreach (string form in forms)
        {
            sequence++;
            using var request = JsonDocument.Parse(json: form);
            RunCampActions.Submit(session: session, controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                    kind: "camp-assault", request: request.RootElement).ShouldBe(expected:
                            (CampActionStatus.InvalidAction, false), customMessage: form);
        }

        Send(session: session, sequence: sequence + 1, price: -25).status.ShouldBe(expected:
                CampActionStatus.StaleQuote);
        Send(session: session, sequence: sequence + 2, price: 0).status.ShouldBe(expected:
                CampActionStatus.StaleQuote);
        Root(session: session).ShouldBeSameAs(expected: before);
        FoundationSession plain = SurvivorsMeleeTests.Start();
        RallyOffer.For(root: Root(session: plain), side: SiteSide.Left).ShouldBeNull();
        RallyActions.Eligibility(root: Root(session: plain), actor: SurvivorsMeleeTests.Survivor(session: plain))
                .ShouldBeEmpty();
        Refuse(session: plain, sequence: 1, expected: CampActionStatus.NotEligible);
    }

    /// <summary>
    /// The squad has four melee warriors and four archers when there are enough, the nearest to the rally first. When
    /// one kind is short, the other one fills the gap. The same distance gives the lower ID.
    /// </summary>
    [Fact]
    public void Offer_Squad_PrefersArmedMix()
    {
        Chosen(fighters: [.. Mixed(first: 2, melee: 5, archers: 0, x: -9000), .. Mixed(first: 7, melee: 0, archers: 5,
                x: -40_000)]).ShouldBe(expected: (string.Join(separator: ',', values: [.. Ids(first: 2, count: 4),
                    .. Ids(first: 7, count: 4)]), 4, 4, 0));
        Chosen(fighters: Mixed(first: 2, melee: 6, archers: 2, x: 0)).ShouldBe(expected:
                (string.Join(separator: ',', value: Ids(first: 2, count: 8)), 6, 2, 0));
        Chosen(fighters: Mixed(first: 2, melee: 0, archers: 9, x: 0)).ShouldBe(expected:
                (string.Join(separator: ',', value: Ids(first: 2, count: 8)), 0, 8, 0));
        Chosen(fighters: [.. Mixed(first: 2, melee: 1, archers: 0, x: 3000), .. Mixed(first: 3, melee: 8, archers: 0,
                x: -20_000)]).ShouldBe(expected: (string.Join(separator: ',', value: Ids(first: 3, count: 8)), 8, 0,
                    0));
    }

    /// <summary>
    /// An injured or unarmed warrior stays at home while eight healthy armed ones are ready, also when it stands
    /// nearer and one kind is short. With seven of them it goes. The nearer one goes first, and an injured one with its
    /// weapon counts as armed.
    /// </summary>
    [Fact]
    public void Offer_InjuredOrUnarmed_FillVacanciesOnly()
    {
        foreach ((int healthy, long injured, int melee, int unarmed) in new[] { (8, -9000L, 4, 0), (7, -9000L, 4, 0),
            (7, 5000L, 3, 1), (6, -9000L, 3, 1) })
        {
            FoundationSession session = Muster(fighters:
            [
                .. Mixed(first: 2, melee: healthy - 4, archers: 4, x: -20_000),
                .. Mixed(first: 20, melee: 1, archers: 0, x: injured),
                .. Mixed(first: 21, melee: 1, archers: 0, x: -5000),
            ], bare: ["survivor-21"]);
            session.TryUpdateVitals(survivorId: "survivor-20", health: 99, stamina: 100).ShouldBeTrue();
            RallyOffer offer = Offer(session: session);
            (offer.Ready, offer.Melee, offer.Archers, offer.Unarmed).ShouldBe(expected: (healthy + 2, melee, 4,
                    unarmed));
            offer.Squad.Contains(value: "survivor-20", comparer: StringComparer.Ordinal).ShouldBe(
                    expected: healthy == 6 || (healthy == 7 && injured < 0));
            offer.Squad.Contains(value: "survivor-21", comparer: StringComparer.Ordinal).ShouldBe(
                    expected: unarmed == 1);
        }

        FoundationSession uneven = Muster(fighters: [.. Mixed(first: 2, melee: 6, archers: 2, x: -20_000),
            .. Mixed(first: 20, melee: 1, archers: 0, x: -9000)]);
        uneven.TryUpdateVitals(survivorId: "survivor-20", health: 99, stamina: 100).ShouldBeTrue();
        Offer(session: uneven).Squad.ShouldBe(expected: Ids(first: 2, count: 8));
    }

    /// <summary>
    /// A warrior with a player, in a fight or with an open job change is stationed but not ready, and one of the other
    /// side counts for nothing here. The same is true for a survivor that answered the bell and then got a guard job:
    /// it defends the camp until the alarm ends.
    /// </summary>
    [Fact]
    public void Offer_BusyWarrior_IsNotReady()
    {
        FoundationSession session = Muster(fighters: [.. Mixed(first: 2, melee: 4, archers: 4, x: -9000),
            .. Mixed(first: 10, melee: 1, archers: 0, x: -9000, side: SiteSide.Right)]);
        Counts(session: session).ShouldBe(expected: (8, 8));
        _ = SurvivorsDeathTests.Join(session: session);
        session.Population.Leased(survivorId: "survivor-02").ShouldBeTrue();
        Counts(session: session).ShouldBe(expected: (8, 7));
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Activities(root: root).Add(item: CampSafetyTests.ActivityRow(id: "survivor-03",
                    kind: CampActivityKind.Defending, target: null, cargo: []));
            CampSafetyTests.People(root: root, name: "JobChanges").Add(value: "survivor-04");
        });
        Counts(session: session).ShouldBe(expected: (8, 5));
        Offer(session: session).Squad.ShouldBe(expected: Ids(first: 5, count: 5));
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Activities(root: root).Add(
                item: CampSafetyTests.ActivityRow(id: "survivor-05", kind: CampActivityKind.Mustering, target: null,
                        cargo: [])));
        Counts(session: session).ShouldBe(expected: (8, 4));
        Offer(session: session).Squad.ShouldBe(expected: Ids(first: 6, count: 4));
    }

    /// <summary>
    /// The rally is 5 u inside the outermost completed living wall of its side, and 9 u from the main building without
    /// one. It moves in the publication in which the wall falls.
    /// </summary>
    [Fact]
    public void Offer_Place_FollowsTheOuterWall()
    {
        FoundationSession session = Ready();
        Places(session: session).ShouldBe(expected: (-9000, 9000));
        CampRolesTests.Walls(session: session, defenses:
        [
            CampRolesTests.Wall(id: "left.wall.1", x: -25_000), CampRolesTests.Wall(id: "left.wall.2", x: -75_000),
            CampRolesTests.Wall(id: "right.wall.1", x: 25_000),
            CampRolesTests.Wall(id: "right.wall.2", x: 75_000, completed: false),
        ]);
        Places(session: session).ShouldBe(expected: (-70_000, 20_000));
        CampRolesTests.Walls(session: session, defenses:
        [
            CampRolesTests.Wall(id: "left.wall.1", x: -25_000),
            CampRolesTests.Wall(id: "left.wall.2", x: -75_000, living: false),
        ]);
        Places(session: session).ShouldBe(expected: (-20_000, 9000));
    }

    /// <summary>
    /// The squad walks to its portal and no faster than a survivor walks. The melee members stop at the near face, and
    /// the archers stop as soon as it is in firing range.
    /// </summary>
    [Fact]
    public void March_ToThePortal_UsesWalkSpeed()
    {
        FoundationSession session = Marching(fighters: [.. Mixed(first: 2, melee: 4, archers: 0, x: -94_500),
            .. Mixed(first: 6, melee: 0, archers: 4, x: -78_000)]);
        for (int step = 0; step < 4; step++)
        {
            RunPublication before = Root(session: session);
            session.Step(elapsedMilliseconds: 750);
            foreach (string member in Ids(first: 2, count: 8))
            {
                decimal speed = before.Definitions.Locomotion.WalkSpeed * RunLocomotion.Load(
                        inventory: before.Inventory, definitions: before.Definitions, survivorId: member).Speed;
                (CampSafetyTests.Find(root: before, id: member).PositionSubunitsExact - CampSafetyTests.Position(
                        session: session, id: member)).ShouldBeInRange(from: 0, to: speed * 750);
            }

            Kinds(session: session).ShouldBe(expected: [CampActivityKind.Assaulting]);
        }

        Ids(first: 2, count: 4).Select(selector: member => CampSafetyTests.Position(session: session, id: member))
                .Distinct().ShouldBe(expected: [-99_000m]);
        foreach (string archer in Ids(first: 6, count: 4))
        {
            CampSafetyTests.Position(session: session, id: archer).ShouldBeInRange(from: -86_000, to: -83_000);
            CampSafetyTests.Intent(session: session, id: archer).ShouldBe(expected: 0);
        }
    }

    /// <summary>
    /// A zombie at 15,000 subunits stops a member and one at 15,001 does not. When it is gone, the member walks on with
    /// the next decision.
    /// </summary>
    [Fact]
    public void March_HostileOnTheWay_ComesFirst()
    {
        FoundationSession session = Marching(fighters: Mixed(first: 2, melee: 8, archers: 0, x: -50_000));
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: -65_001);
        session.Step(elapsedMilliseconds: 1);
        Kinds(session: session).ShouldBe(expected: [CampActivityKind.Assaulting]);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: "survivor-02", x: -50_001);
            CampSafetyTests.Move(root: root, id: "hostile-1", x: -65_001);
            foreach (string other in Ids(first: 3, count: 7))
            {
                CampSafetyTests.Move(root: root, id: other, x: -40_000);
            }
        });
        session.Step(elapsedMilliseconds: 1);
        CampRolesTests.Activity(session: session, id: "survivor-02").Kind.ShouldBe(expected:
                CampActivityKind.Defending);
        CampRolesTests.Activity(session: session, id: "survivor-03").Kind.ShouldBe(expected:
                CampActivityKind.Assaulting);
        Members(session: session).Length.ShouldBe(expected: 8);
        Vanish(session: session);
        session.Step(elapsedMilliseconds: 1);
        Marches(session: session, id: "survivor-02");
    }

    /// <summary>Night does not stop a squad: activity, target and walk stay the same over the boundary.</summary>
    [Fact]
    public void March_Nightfall_GoesOn()
    {
        FoundationSession session = Marching(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -50_000),
                start: 599_000);
        session.Step(elapsedMilliseconds: 500);
        Ids(first: 2, count: 8).ToList().ForEach(action: member => Marches(session: session, id: member));
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: 600_500);
        Ids(first: 2, count: 8).ToList().ForEach(action: member => Marches(session: session, id: member));
        session.Step(elapsedMilliseconds: 1000);
        Ids(first: 2, count: 8).Max(selector: member => CampSafetyTests.Position(session: session, id: member))
                .ShouldBeLessThan(expected: -52_000);
    }

    /// <summary>
    /// Four clubs take 18 each in the first step, and four arrows take 22 each when they arrive. A step of 0 ms takes
    /// nothing.
    /// </summary>
    [Fact]
    public void Siege_MeleeAndArchers_DamageThePortal()
    {
        FoundationSession session = Marching(fighters: [.. Mixed(first: 2, melee: 4, archers: 0, x: -99_000),
            .. Mixed(first: 6, melee: 0, archers: 4, x: -90_000)]);
        session.Step(elapsedMilliseconds: 0);
        PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.1").Health.ShouldBe(expected: 2500);
        Root(session: session).Combat.Arrows.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 50);
        PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.1").Health.ShouldBe(
                expected: 2500 - (4 * 18));
        Root(session: session).Combat.Arrows.Length.ShouldBe(expected: 4);
        session.Step(elapsedMilliseconds: 400);
        Root(session: session).Combat.Arrows.ShouldBeEmpty();
        PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.1").Health.ShouldBe(
                expected: 2500 - (4 * 18) - (4 * 22));
    }

    /// <summary>
    /// An archer exactly 16,000 subunits from the near face stands and hits the portal from there. One subunit farther
    /// away it does not shoot and walks on.
    /// </summary>
    [Fact]
    public void Siege_ArcherAtFiringRange_HitsThePortal()
    {
        FoundationSession session = Marching(fighters: [.. Mixed(first: 2, melee: 0, archers: 1, x: -83_000),
            .. Mixed(first: 3, melee: 0, archers: 1, x: -82_999), .. Mixed(first: 4, melee: 6, archers: 0,
                    x: -50_000)]);
        session.Step(elapsedMilliseconds: 1);
        Root(session: session).Combat.Arrows.ShouldHaveSingleItem().SourceId.ShouldBe(expected: "survivor-02");
        CampSafetyTests.Intent(session: session, id: "survivor-02").ShouldBe(expected: 0);
        CampSafetyTests.Intent(session: session, id: "survivor-03").ShouldBe(expected: -1);
        CampRecruitTests.Place(session: session, id: "survivor-03", position: -50_000);
        for (int step = 0; step < 20 && !Root(session: session).Combat.Arrows.IsEmpty; step++)
        {
            session.Step(elapsedMilliseconds: 50);
        }

        PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.1").Health.ShouldBe(
                expected: 2500 - 22);
    }

    /// <summary>
    /// An archer without arrows takes its carried club, walks to the portal and strikes. With nothing in the pack it
    /// strikes with its fists. No zombie is near, so only the order makes them change their weapon.
    /// </summary>
    [Fact]
    public void Siege_ArcherWithoutArrows_FightsOn()
    {
        string[] archers = Ids(first: 2, count: 2);
        FoundationSession session = Marching(fighters: [.. Mixed(first: 2, melee: 0, archers: 2, x: -96_000),
            .. Mixed(first: 4, melee: 6, archers: 0, x: -50_000)], bare: archers, prepare: camp =>
            {
                foreach (string archer in archers)
                {
                    _ = SurvivorsMeleeTests.Equip(session: camp, id: "IT-07", slot: "left-hand", owner: archer);
                }

                _ = CampReservesTests.Wear(session: camp, survivorId: "survivor-02", slot: "backpack",
                        definitionId: "IT-23");
                _ = CampSaleTests.Carry(session: camp, definitionId: "IT-04", quantity: 1, owner: "survivor-02",
                        slot: "backpack");
            });
        for (int step = 0; step < 4; step++)
        {
            session.Step(elapsedMilliseconds: 500);
            Root(session: session).Population.Survivors.ShouldAllBe(elementPredicate: row => !row.Hostile);
        }

        Kinds(session: session).ShouldBe(expected: [CampActivityKind.Assaulting]);
        CampSafetyTests.Position(session: session, id: "survivor-02").ShouldBe(expected: -99_000);
        CampSafetyTests.Position(session: session, id: "survivor-03").ShouldBe(expected: -99_000);
        archers.SelectMany(selector: archer => _hands.Select(selector: slot =>
                session.Inventory.Equipped(survivorId: archer, slot: slot)?.DefinitionId)).OfType<string>().ShouldBe(
                        expected: ["IT-04"]);
        PortalDefenseTests.Portal(root: Root(session: session), id: "left.portal.1").Health.ShouldBe(
                expected: 2500 - 18 - 8);
    }

    /// <summary>
    /// After a fight a member goes on at once, by day and by night: hungry without food, or an archer without arrows,
    /// although the stash has both. It never makes a trip for supplies.
    /// </summary>
    [Theory]
    [InlineData(1000)]
    [InlineData(601_000)]
    public void Member_AfterDefending_WalksOnAtOnce(long start)
    {
        FoundationSession session = Marching(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -50_000),
                bare: ["survivor-09"], start: start, prepare: camp =>
                {
                    _ = SurvivorsMeleeTests.Equip(session: camp, id: "IT-07", slot: "left-hand", owner: "survivor-09");
                    _ = CampCoherenceTests.Store(session: camp, definitionId: "IT-08", quantity: 10);
                    _ = CampCoherenceTests.Store(session: camp, definitionId: "IT-02", quantity: 30);
                });
        foreach (string member in new[] { "survivor-02", "survivor-09" })
        {
            session.TryUpdateVitals(survivorId: member, health: 100, stamina: 10).ShouldBeTrue();
        }

        CampSafetyTests.Threat(session: session, id: "hostile-1", x: -64_000);
        session.Step(elapsedMilliseconds: 1);
        Kinds(session: session).ShouldBe(expected: [CampActivityKind.Defending]);
        Members(session: session).Length.ShouldBe(expected: 8);
        Vanish(session: session);
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Ids(first: 2, count: 8).ToList().ForEach(action: member => Marches(session: session, id: member));
        }
    }

    /// <summary>
    /// A hungry member eats the one meal that it carries. It is still hungry then and the camp has food, but it walks
    /// on with the next decision. Only the root of the bite can show it idle.
    /// </summary>
    [Fact]
    public void Member_AfterEating_WalksOnAtOnce()
    {
        FoundationSession session = Marching(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -50_000),
                prepare: camp =>
                {
                    _ = CampCoherenceTests.Store(session: camp, definitionId: "IT-08", quantity: 10);
                    _ = CampSaleTests.Carry(session: camp, definitionId: "IT-08", quantity: 1, owner: "survivor-02");
                });
        session.TryUpdateVitals(survivorId: "survivor-02", health: 100, stamina: 1).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        CampRolesTests.Activity(session: session, id: "survivor-02").Kind.ShouldBeOneOf(expected:
                [CampActivityKind.Eating, CampActivityKind.Idle]);
        RunSurvivor fed = CampSafetyTests.Find(root: Root(session: session), id: "survivor-02");
        fed.Stamina.ShouldBeGreaterThan(expected: 1);
        RunCampSupplies.Hungry(survivor: fed, definitions: session.Definitions).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        Marches(session: session, id: "survivor-02");
        CampRolesTests.Moved(session: session, id: "survivor-02", milliseconds: 500);
    }

    /// <summary>
    /// A member that dies or gets a player leaves the order with the same publication, also between two steps. Nobody
    /// takes its place, although the camp has more ready warriors.
    /// </summary>
    [Fact]
    public void Member_DeadOrControlled_LeavesWithoutReplacement()
    {
        FoundationSession session = Marching(fighters: [.. Mixed(first: 2, melee: 4, archers: 4, x: -40_000),
            .. Mixed(first: 10, melee: 2, archers: 2, x: -100_000 + 180_000)]);
        Members(session: session).ShouldBe(expected: Ids(first: 2, count: 8));
        CampRecruitTests.KillAlone(session: session, victim: "survivor-05");
        Members(session: session).ShouldBe(expected: Ids(first: 2, count: 8).Where(predicate: id =>
                !CampOrderTests.Same(left: id, right: "survivor-05")));
        _ = SurvivorsDeathTests.Join(session: session);
        session.Population.Leased(survivorId: "survivor-02").ShouldBeTrue();
        string[] left = ["survivor-03", "survivor-04", "survivor-06", "survivor-07", "survivor-08", "survivor-09"];
        Members(session: session).ShouldBe(expected: left);
        Vanish(session: session, id: "enemy");
        for (int step = 0; step < 3; step++)
        {
            session.Step(elapsedMilliseconds: 500);
            Members(session: session).ShouldBe(expected: left);
        }

        Root(session: session).Campaign.Warriors.Length.ShouldBeGreaterThanOrEqualTo(expected: 10);
    }

    /// <summary>
    /// A member that still stands at the stash gets another job. It leaves the order with the same publication, and it
    /// is a civilian without an order from then on.
    /// </summary>
    [Fact]
    public void Member_WithANewJob_LeavesTheOrder()
    {
        FoundationSession session = Marching(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -9000));
        CampRecruitTests.AtCamp(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        CampRolesTests.Change(session: session, survivor: "survivor-02", role: "gatherer", price: 8, sequence: 2)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        for (int step = 0; step < 3; step++)
        {
            Members(session: session).ShouldBe(expected: Ids(first: 3, count: 7));
            Root(session: session).Camp.People.ActivityOf(survivorId: "survivor-02").ShouldNotBeNull().Kind
                    .ShouldNotBe(expected: CampActivityKind.Assaulting);
            session.Step(elapsedMilliseconds: 500);
        }
    }

    /// <summary>
    /// Every free survivor is a member, and a dead player gets one of them. The one new publication has the new lease
    /// and the order without this member and with nothing else changed. The next step makes the survivor idle, and it
    /// works again when the player leaves. When the last member goes, the order ends.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Member_TakenOverByRespawn_LeavesInOnePublication(bool last, bool byStep)
    {
        FoundationSession session = Fallen(last: last);
        AssaultOrder order = Root(session: session).Campaign.Orders.Single();
        order.Members.Length.ShouldBe(expected: last ? 1 : 8);
        long epoch = session.ReadSuccession(bindingId: "guest").ShouldNotBeNull().DeathGeneration.ShouldNotBeNull();
        if (byStep)
        {
            Wait(session: session, epoch: epoch);
        }

        RunPublication before = Root(session: session);
        if (byStep)
        {
            session.Step(elapsedMilliseconds: 1);
        }
        else
        {
            session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "guest",
                    deathGeneration: epoch, sequence: 1)]).Single().Status.ShouldBe(expected:
                            SuccessionStatus.Assigned);
        }

        RunPublication taken = Root(session: session);
        taken.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        string survivor = taken.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        order.Members.Contains(value: survivor, comparer: StringComparer.Ordinal).ShouldBeTrue();
        AssaultOrder[] rest = last ? [] : [order with { Members = [.. order.Members.Where(
                predicate: id => !CampOrderTests.Same(left: id, right: survivor))] }];
        taken.Campaign.Orders.Select(selector: Fact).ShouldBe(expected: rest.Select(selector: Fact));
        session.Step(elapsedMilliseconds: 1);
        CampRolesTests.Activity(session: session, id: survivor).Kind.ShouldBe(expected: CampActivityKind.Idle);
        CampSafetyTests.Intent(session: session, id: survivor).ShouldBe(expected: 0);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        session.Step(elapsedMilliseconds: 1);
        CampRolesTests.Activity(session: session, id: survivor).Kind.ShouldBe(expected: CampActivityKind.Guarding);
        Root(session: session).Campaign.Orders.Select(selector: Fact).ShouldBe(expected: rest.Select(selector: Fact));
    }

    /// <summary>Without a controlled member nothing is made new, with an order or without one.</summary>
    [Fact]
    public void ReleaseControlled_NobodyControlled_KeepsTheInstance()
    {
        FoundationSession session = Ready();
        RunPublication root = Root(session: session);
        AssaultProgress.ReleaseControlled(campaign: root.Campaign, population: root.Population).ShouldBeSameAs(
                expected: root.Campaign);
        Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        root = Root(session: session);
        AssaultProgress.ReleaseControlled(campaign: root.Campaign, population: root.Population).ShouldBeSameAs(
                expected: root.Campaign);
    }

    /// <summary>A player strikes a portal with its own attack, without any order.</summary>
    [Fact]
    public void Portal_PlayerAttack_NeedsNoOrder()
    {
        FoundationSession session = Muster(fighters: []);
        CampRecruitTests.Place(session: session, id: Player, position: -98_500);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: -100_000, y: 1000))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        RunPublication root = Root(session: session);
        root.Campaign.Orders.ShouldBeEmpty();
        PortalDefenseTests.Portal(root: root, id: "left.portal.1").Health.ShouldBe(expected: 2492);
    }

    /// <summary>
    /// A run that is saved after the payment, or in the middle of the way with one member less, goes on in the restored
    /// session with the same bytes in every step.
    /// </summary>
    [Fact]
    public void Order_CapturedOnTheWay_ContinuesTheSame()
    {
        FoundationSession session = Marching(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -85_000));
        FoundationSession paid = PortalDefenseTests.Restored(session: session);
        CampCoherenceTests.LockStep(first: session, second: paid, steps: [250, 1000, 750]);
        CampRecruitTests.KillAlone(session: session, victim: "survivor-03");
        Vanish(session: session, id: "enemy");
        Members(session: session).Length.ShouldBe(expected: 7);
        FoundationSession halfway = PortalDefenseTests.Restored(session: session);
        CampSafetyTests.Position(session: halfway, id: "survivor-02").ShouldBeInRange(from: -98_000, to: -86_000);
        CampCoherenceTests.LockStep(first: session, second: halfway, steps: [1000, 1000, 1000, 1000, 500]);
        PortalDefenseTests.Portal(root: Root(session: halfway), id: "left.portal.1").Health.ShouldBeLessThan(
                expected: 2500);
        Fact(order: Root(session: halfway).Campaign.Orders.Single()).ShouldBe(expected: Fact(order: Root(
                session: session).Campaign.Orders.Single()));
    }

    /// <summary>
    /// Two squads are out. When every member of the left one is dead, only the left order ends. The right one keeps
    /// every fact and walks on.
    /// </summary>
    [Fact]
    public void Order_OfBothSides_StayApart()
    {
        FoundationSession session = Muster(fighters: [.. Mixed(first: 2, melee: 4, archers: 4, x: -50_000),
            .. Mixed(first: 10, melee: 4, archers: 4, x: 50_000, side: SiteSide.Right)]);
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        CampRecruitTests.Place(session: session, id: Player, position: 9000);
        Send(session: session, sequence: 2, rally: "right.rally", target: "right.portal.1").status.ShouldBe(
                expected: CampActionStatus.Accepted);
        string right = Fact(order: Root(session: session).Campaign.Orders.Single(predicate: order =>
                order.Side == SiteSide.Right));
        Slay(session: session, victims: Ids(first: 2, count: 8));
        Root(session: session).Campaign.Orders.Select(selector: Fact).ShouldBe(expected: [right]);
        session.Step(elapsedMilliseconds: 500);
        session.Step(elapsedMilliseconds: 500);
        Root(session: session).Campaign.Orders.Select(selector: Fact).ShouldBe(expected: [right]);
        CampRolesTests.Activity(session: session, id: "survivor-10").TargetId.ShouldBe(expected: "right.portal.1");
        CampSafetyTests.Position(session: session, id: "survivor-10").ShouldBeGreaterThan(expected: 50_000);
        (Offer(session: session).Order, Offer(session: session).Status).ShouldBe(expected:
                (null, CampActionStatus.NotEnoughReady));
    }

    /// <summary>
    /// A guest at a rally gets the send row with the price and the recall row in its own private view, and the host at
    /// the other rally has the rows of that one. Two steps away the guest gets none.
    /// </summary>
    [Fact]
    public void Rows_AtTheRally_ReachThePrivateScope()
    {
        (FoundationSession session, _) = Pair(guestX: 9000);
        Rows(session: session, id: "survivor-02").ShouldBe(expected:
                [("camp-assault", "right.rally", 25, "Accepted"), ("camp-recall", "right.rally", 0, "SquadReturning")]);
        Rows(session: session, id: Player).ShouldBe(expected:
                [("camp-assault", "left.rally", 25, "Accepted"), ("camp-recall", "left.rally", 0, "SquadReturning")]);
        CampRecruitTests.Place(session: session, id: "survivor-02", position: 15_000);
        Rows(session: session, id: "survivor-02").ShouldBeEmpty();
    }

    /// <summary>
    /// Lists warriors of one side with their gear at one place: first the melee warriors, then the archers, with
    /// survivor IDs from the first number on.
    /// </summary>
    internal static (string id, bool archer, SiteSide side, long x)[] Mixed(int first, int melee, int archers, long x,
            SiteSide side = SiteSide.Left)
    {
        return [.. Enumerable.Range(start: 0, count: melee + archers).Select(selector: index =>
                (RunPopulation.SurvivorId(ordinal: first + index), index >= melee, side, x))];
    }

    /// <summary>
    /// Starts an authored camp with these warriors, a club for each melee warrior, a bow and 30 arrows for each archer.
    /// In a settled camp each has its side already, and the camp knows the first portal of both sides. A bare warrior
    /// gets nothing.
    /// </summary>
    internal static FoundationSession Muster((string id, bool archer, SiteSide side, long x)[] fighters,
            bool settled = true, string[]? bare = null)
    {
        FoundationSession session = CampRolesTests.Camp();
        int known = Root(session: session).Population.Ordinary().Length;
        long last = fighters.Select(selector: row => RunPopulation.Ordinal(id: row.id).ShouldNotBeNull())
                .DefaultIfEmpty(defaultValue: 0).Max();
        if (last > known)
        {
            CampRecruitTests.Grow(session: session, count: (int)(last - known), role: session.Definitions.InitialRole);
        }

        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach ((string id, bool archer, _, long x) in fighters)
            {
                CampSafetyTests.Move(root: root, id: id, x: x);
                CampSafetyTests.Survivor(root: root, id: id)["Role"] = archer ? Archer : Melee;
            }

            if (settled)
            {
                JsonObject campaign = CampaignRootTests.Section(root: root);
                campaign["Warriors"] = new JsonArray(items: [.. fighters.OrderBy(keySelector: row => row.id,
                        comparer: StringComparer.Ordinal).Select(selector: row => new JsonObject
                        {
                            ["SurvivorId"] = row.id,
                            ["Side"] = (int)row.side,
                        })]);
                campaign["Explored"] = JsonNode.Parse(json: """[{"From":-120000,"To":120000}]""");
            }
        });
        Arm(session: session, gear: fighters.Where(predicate: row => bare?.Contains(value: row.id,
                comparer: StringComparer.Ordinal) != true).SelectMany(selector: row => Gear(id: row.id,
                        archer: row.archer)));
        return session;
    }

    /// <summary>
    /// Starts a camp with four melee warriors and four archers at the left rally, and 25 money. It knows the first
    /// portals or none.
    /// </summary>
    internal static FoundationSession Ready(bool known = true)
    {
        FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -9000));
        if (!known)
        {
            CampOrderTests.Seed(session: session, edit: root =>
                    CampaignRootTests.Section(root: root)["Explored"] = new JsonArray());
        }

        _ = CampRecruitTests.Fund(session: session, amount: 25);
        return session;
    }

    /// <summary>Submits a send with the visible price and target of the left side, or with other terms.</summary>
    internal static (CampActionStatus status, bool replayed) Send(FoundationSession session, long sequence,
            string rally = "left.rally", int price = 25, string? target = "left.portal.1",
            ItemActionController? controller = null)
    {
        return Submit(session: session, sequence: sequence, kind: "camp-assault", request: new
        {
            Rally = rally,
            Price = price,
            Target = target,
        }, controller: controller);
    }

    /// <summary>Submits a recall of an order at a rally.</summary>
    internal static (CampActionStatus status, bool replayed) Recall(FoundationSession session, long sequence,
            string rally = "left.rally", string order = "assault.left.1", ItemActionController? controller = null)
    {
        return Submit(session: session, sequence: sequence, kind: "camp-recall", request: new
        {
            Rally = rally,
            Order = order,
        }, controller: controller);
    }

    /// <summary>Submits one camp action with any request.</summary>
    internal static (CampActionStatus status, bool replayed) Submit(FoundationSession session, long sequence,
            string kind, object request, ItemActionController? controller = null)
    {
        return RunCampActions.Submit(session: session, controller: controller ?? SurvivorsMeleeTests.Control(),
                sequence: sequence, kind: kind, request: JsonSerializer.SerializeToElement(value: request));
    }

    /// <summary>
    /// Starts a camp with these warriors of the left side at their places, a player at the rally and a paid order to
    /// the first left portal that has the first eight of them. The time and the items come before the order.
    /// </summary>
    internal static FoundationSession Marching((string id, bool archer, SiteSide side, long x)[] fighters,
            string[]? bare = null, long start = 1000, Action<FoundationSession>? prepare = null)
    {
        FoundationSession session = Muster(fighters: fighters, bare: bare);
        if (start > 1000)
        {
            CampSafetyTests.StepTo(session: session, elapsed: start);
        }

        prepare?.Invoke(obj: session);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? row in CampaignRootTests.Rows(root: root, name: "Warriors"))
            {
                row.ShouldNotBeNull()["Side"] = (int)SiteSide.Left;
            }

            CampSafetyTests.Move(root: root, id: Player, x: -9000);
            foreach ((string id, _, _, long x) in fighters)
            {
                CampSafetyTests.Move(root: root, id: id, x: x);
            }
        });
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        return session;
    }

    /// <summary>
    /// Starts a camp in which a guest is dead long enough for a respawn, and every free living survivor is a member of
    /// the left squad: eight of them, or only one.
    /// </summary>
    internal static FoundationSession Fallen(bool last)
    {
        FoundationSession session = Muster(fighters: Mixed(first: 3, melee: 4, archers: 4, x: -50_000));
        _ = SurvivorsDeathTests.Join(session: session);
        session.Population.Leased(survivorId: "survivor-02").ShouldBeTrue();
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        CampRecruitTests.KillAlone(session: session, victim: "survivor-02");
        Vanish(session: session, id: "enemy");
        session.Step(elapsedMilliseconds: 1000);
        Slay(session: session, victims: last ? Ids(first: 4, count: 7) : []);
        session.Population.Candidates().Select(selector: row => row.Id).ShouldBe(expected: Root(session: session)
                .Campaign.Orders.Single().Members);
        return session;
    }

    /// <summary>Lets a zombie kill each of these survivors, one after the other and alone.</summary>
    internal static void Slay(FoundationSession session, string[] victims)
    {
        foreach (string victim in victims)
        {
            string enemy = "enemy-" + victim;
            CampRecruitTests.Place(session: session, id: victim, position: -30_000);
            session.TryUpdateVitals(survivorId: victim, health: 1, stamina: 100).ShouldBeTrue();
            SurvivorsMeleeTests.Enemy(session: session, id: enemy, x: -29_500);
            session.AttackUncontrolled(survivorId: enemy, sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
            Vanish(session: session, id: enemy);
        }
    }

    /// <summary>Takes a zombie out of the sight of everybody.</summary>
    internal static void Vanish(FoundationSession session, string id = "hostile-1")
    {
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: id, x: 150_000));
    }

    /// <summary>Gives every fact of an order as text.</summary>
    internal static string Fact(AssaultOrder order)
    {
        return JsonSerializer.Serialize(value: order);
    }

    internal static RallyOffer Offer(FoundationSession session, SiteSide side = SiteSide.Left)
    {
        return RallyOffer.For(root: Root(session: session), side: side).ShouldNotBeNull();
    }

    internal static string[] Ids(int first, int count)
    {
        return [.. Enumerable.Range(start: first, count: count).Select(selector: ordinal =>
                RunPopulation.SurvivorId(ordinal: ordinal))];
    }

    private const string Player = SurvivorsMeleeTests.Owner;
    private const string Melee = "melee-warrior";
    private const string Archer = "warrior-archer";
    private static readonly ImmutableArray<string> _hands = ["left-hand", "right-hand"];

    private static (string owner, string item, string slot, int quantity)[] Gear(string id, bool archer)
    {
        return archer ? [(id, "IT-07", "left-hand", 1), (id, "IT-02", "right-hand", 30)]
                : [(id, "IT-04", "left-hand", 1)];
    }

    /// <summary>Puts new items into the hands of their owners in one edit.</summary>
    private static void Arm(FoundationSession session,
            IEnumerable<(string owner, string item, string slot, int quantity)> gear)
    {
        long next = session.Inventory.NextItemId;
        ImmutableArray<InventoryItem> items = [.. gear.Select(selector: row => new InventoryItem(id: next++,
                definitionId: row.item, quantity: row.quantity,
                condition: session.Definitions.Items[row.item].MaximumCondition,
                location: new Equipment(survivorId: row.owner, slot: row.slot),
                storageGrid: session.Definitions.Items[row.item].Storage))];
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.AddRange(
                items: items), nextItemId: next)).ShouldBeTrue();
    }

    /// <summary>
    /// Puts the guest into the respawn queue of the saved run. In play it would get a survivor at once, but a saved run
    /// can have such a row, and then the next step gives it the survivor.
    /// </summary>
    private static void Wait(FoundationSession session, long epoch)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            root["Succession"].ShouldNotBeNull()["Waiting"] = new JsonArray(new JsonObject
            {
                ["BindingId"] = "guest",
                ["Epoch"] = epoch,
                ["Slot"] = 2,
                ["At"] = Root(session: session).ElapsedMilliseconds,
            });
            root["RespawnReceipts"] = new JsonArray(new JsonObject
            {
                ["BindingId"] = "guest",
                ["Epoch"] = epoch,
                ["Sequence"] = 1,
                ["Status"] = (int)SuccessionStatus.Waiting,
            });
        });
    }

    /// <summary>Gets the rally rows of the private view of one survivor.</summary>
    private static (string? kind, string? target, int price, string? status)[] Rows(FoundationSession session,
            string id)
    {
        return [.. CampProjections.CampView(root: Root(session: session), actor: SurvivorsMeleeTests.Survivor(
                session: session, id: id), generation: 1).rows.Where(predicate: row => row.GetProperty(
                        propertyName: "Kind").GetString() is "camp-assault" or "camp-recall").Select(selector: row => (
                                row.GetProperty(propertyName: "Kind").GetString(),
                                row.GetProperty(propertyName: "TargetId").GetString(),
                                row.GetProperty(propertyName: "Price").GetInt32(),
                                row.GetProperty(propertyName: "Status").GetString()))];
    }

    /// <summary>Checks that a survivor walks to the first left portal for its order.</summary>
    private static void Marches(FoundationSession session, string id)
    {
        CampActivity activity = CampRolesTests.Activity(session: session, id: id);
        (activity.Kind, activity.TargetId, CampSafetyTests.Intent(session: session, id: id)).ShouldBe(expected:
                (CampActivityKind.Assaulting, "left.portal.1", -1), customMessage: id);
    }

    /// <summary>Gets the different activities of the members of the left squad.</summary>
    private static CampActivityKind[] Kinds(FoundationSession session)
    {
        return [.. Members(session: session).Select(selector: id => CampRolesTests.Activity(session: session, id: id)
                .Kind).Distinct()];
    }

    /// <summary>
    /// Submits a send that must be refused. The publication stays the same instance, so money, stash, orders and people
    /// are untouched.
    /// </summary>
    private static void Refuse(FoundationSession session, long sequence, CampActionStatus expected,
            string rally = "left.rally", int price = 25, string? target = "left.portal.1",
            ItemActionController? controller = null)
    {
        RunPublication before = Root(session: session);
        Send(session: session, sequence: sequence, rally: rally, price: price, target: target, controller: controller)
                .ShouldBe(expected: (expected, false));
        Root(session: session).ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// Starts a camp with a full squad on each side and a guest who controls the second survivor. The host stands at
    /// the left rally, and both players carry 25 money.
    /// </summary>
    private static (FoundationSession session, ItemActionController guest) Pair(long guestX)
    {
        FoundationSession session = Muster(fighters: [.. Mixed(first: 3, melee: 4, archers: 4, x: 0),
            .. Mixed(first: 11, melee: 4, archers: 4, x: 0, side: SiteSide.Right)]);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.Population.Leased(survivorId: "survivor-02").ShouldBeTrue();
        CampRecruitTests.Place(session: session, id: "survivor-02", position: guestX);
        _ = CampRecruitTests.Fund(session: session, amount: 25);
        _ = CampRecruitTests.Fund(session: session, amount: 25, owner: "survivor-02");
        return (session, guest);
    }

    /// <summary>Gets the carried money of the host and of the guest.</summary>
    private static (long host, long guest) Purses(FoundationSession session)
    {
        return (CampPaymentTests.Carried(session: session), CampPaymentTests.Carried(session: session,
                survivorId: "survivor-02"));
    }

    /// <summary>Destroys portals in the saved run, with their territory rows.</summary>
    private static void Destroy(FoundationSession session, string[] portals)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (JsonObject row in CampaignRootTests.Rows(root: root, name: "Portals").Concat(
                    second: CampSeamTests.Rows(root: root, section: "Territory", name: "Portals")).Select(
                            selector: row => row.ShouldNotBeNull().AsObject()).Where(predicate: row =>
                                    portals.Contains(value: row["Id"].ShouldNotBeNull().GetValue<string>(),
                                            comparer: StringComparer.Ordinal)))
            {
                if (row.ContainsKey(propertyName: "Active"))
                {
                    row["Active"] = false;
                }
                else
                {
                    row["Health"] = 0;
                    row["DestroyedAt"] = 0;
                }
            }
        });
    }

    /// <summary>Builds a saved order of the left side with one member.</summary>
    private static JsonObject Row(string member, AssaultPhase phase)
    {
        return new JsonObject
        {
            ["Id"] = "assault.left.1",
            ["Side"] = (int)SiteSide.Left,
            ["PortalId"] = "left.portal.1",
            ["Phase"] = (int)phase,
            ["Members"] = new JsonArray(member),
            ["Payer"] = Player,
            ["StartedAt"] = 0,
        };
    }

    /// <summary>Starts a camp with these warriors and gives the squad of the left side with its make-up.</summary>
    private static (string squad, int melee, int archers, int unarmed) Chosen(
            (string id, bool archer, SiteSide side, long x)[] fighters)
    {
        RallyOffer offer = Offer(session: Muster(fighters: fighters));
        return (string.Join(separator: ',', values: offer.Squad), offer.Melee, offer.Archers, offer.Unarmed);
    }

    private static (int stationed, int ready) Counts(FoundationSession session)
    {
        RallyOffer offer = Offer(session: session);
        return (offer.Stationed, offer.Ready);
    }

    private static (long left, long right) Places(FoundationSession session)
    {
        return (Offer(session: session).X, Offer(session: session, side: SiteSide.Right).X);
    }

    private static ImmutableArray<string> Members(FoundationSession session, SiteSide side = SiteSide.Left)
    {
        return Root(session: session).Campaign.Orders.Single(predicate: order => order.Side == side).Members;
    }

    private static long Stashed(FoundationSession session)
    {
        return RunStash.StashQuantity(inventory: session.Inventory, definitionId: "IT-01");
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }
}

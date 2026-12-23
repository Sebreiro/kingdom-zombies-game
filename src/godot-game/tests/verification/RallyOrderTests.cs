using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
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
    /// The recall is known but does nothing yet: Unavailable at the rally and OutOfReach at the other one. Nothing
    /// changes.
    /// </summary>
    [Fact]
    public void Recall_BeforeSquadsCanReturn_AnswersOnly()
    {
        FoundationSession session = Ready();
        Send(session: session, sequence: 1).status.ShouldBe(expected: CampActionStatus.Accepted);
        RunPublication sent = Root(session: session);
        Recall(session: session, sequence: 2, rally: "left.rally").ShouldBe(expected:
                (CampActionStatus.Unavailable, false));
        Recall(session: session, sequence: 3, rally: "right.rally").ShouldBe(expected:
                (CampActionStatus.OutOfReach, false));
        Recall(session: session, sequence: 4, rally: "main").ShouldBe(expected:
                (CampActionStatus.InvalidAction, false));
        Root(session: session).ShouldBeSameAs(expected: sent);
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
    /// In a settled camp each has its side already, and the camp knows the first portal of both sides.
    /// </summary>
    internal static FoundationSession Muster((string id, bool archer, SiteSide side, long x)[] fighters,
            bool settled = true)
    {
        FoundationSession session = CampRolesTests.Camp();
        int known = Root(session: session).Population.Ordinary().Length;
        long last = fighters.Max(selector: row => RunPopulation.Ordinal(id: row.id).ShouldNotBeNull());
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
        Arm(session: session, gear: fighters.SelectMany(selector: row => row.archer
                ? new[] { (row.id, "IT-07", "left-hand", 1), (row.id, "IT-02", "right-hand", 30) }
                : [(row.id, "IT-04", "left-hand", 1)]));
        return session;
    }

    /// <summary>Starts a camp with four melee warriors and four archers at the left rally, and 25 money.</summary>
    internal static FoundationSession Ready()
    {
        FoundationSession session = Muster(fighters: Mixed(first: 2, melee: 4, archers: 4, x: -9000));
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
            string rally, string order = "assault.left.1")
    {
        return Submit(session: session, sequence: sequence, kind: "camp-recall", request: new
        {
            Rally = rally,
            Order = order,
        });
    }

    /// <summary>Submits one camp action with any request.</summary>
    internal static (CampActionStatus status, bool replayed) Submit(FoundationSession session, long sequence,
            string kind, object request, ItemActionController? controller = null)
    {
        return RunCampActions.Submit(session: session, controller: controller ?? SurvivorsMeleeTests.Control(),
                sequence: sequence, kind: kind, request: JsonSerializer.SerializeToElement(value: request));
    }

    private const string Player = SurvivorsMeleeTests.Owner;
    private const string Melee = "melee-warrior";
    private const string Archer = "warrior-archer";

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

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }
}

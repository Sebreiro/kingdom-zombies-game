using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks how the products of the workshop come to the stash (specification 17.9, Workshop and Making room).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorkshopCarryTests
{
    /// <summary>
    /// The products wait on the bench until the evening. At its first moment the master takes them, and they come to
    /// the stash.
    /// </summary>
    [Fact]
    public void Products_WaitForTheEvening()
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 0, queue: [], work: 0, products: [(Arrows, 10)]);
        int stock = Stock(session: session, definition: Arrows);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Finished(session: session).ShouldBe(expected: [(Arrows, 10)]);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Finished(session: session).ShouldBeEmpty();
        Carried(session: session, id: Second, definition: Arrows).ShouldBe(expected: 10);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Arrows) == stock + 10,
                limit: 5);
    }

    /// <summary>
    /// A product store with eight products is full. Then the master brings them away by day and goes on with the queue
    /// (U-17). Seven products stay where they are.
    /// </summary>
    [Fact]
    public void FullProductStore_IsEmptiedByDayAndTheWorkGoesOn()
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 5, queue: [], work: 0, products: [.. Enumerable.Repeat(element: (Arrows, 10),
                count: 7)]);
        Go(session: session, seconds: 5);
        Finished(session: session).Length.ShouldBe(expected: 7);
        Put(session: session, wood: 5, queue: [Club], work: 0, products: [.. Enumerable.Repeat(element: (Arrows, 10),
                count: 8)]);
        int stock = Stock(session: session, definition: Arrows);
        CampHuntTests.Until(session: session, done: () => Finished(session: session) is [(Club, 1)], limit: 60);
        Stock(session: session, definition: Arrows).ShouldBe(expected: stock + 80);
    }

    /// <summary>
    /// While the way to the stash is not safe, the products stay on the bench and the master works on with the wood
    /// that it has. Then it brings them.
    /// </summary>
    [Fact]
    public void WayToTheStashIsNotSafe_ProductsStayAndTheMasterWorksOn()
    {
        FoundationSession session = Crafting();
        CampSafetyTests.StepTo(session: session, elapsed: Evening);
        Put(session: session, wood: 3, queue: [Axe], work: 0, products: [(Hammer, 1)]);
        CloseTheWay(session: session, ids: [Third, Fourth, Fifth, Sixth]);
        Go(session: session, seconds: 5);
        Finished(session: session).ShouldBe(expected: [(Hammer, 1)]);
        Bench(session: session).Work.ShouldBe(expected: 5000);
        Leave(session: session, hostile: "zombie");
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Hammer) == 11, limit: 5);
    }

    /// <summary>
    /// A tool that does not fit into the pockets travels in a free hand. It is new, and after the trip the hand is
    /// empty again.
    /// </summary>
    [Fact]
    public void Tool_TravelsInAFreeHand()
    {
        FoundationSession session = InTheEvening((Axe, 1));
        CampHuntTests.Stepped(session: session);
        InventoryItem axe = Held(session: session, id: Second, definition: Axe);
        axe.Condition.ShouldNotBeNull().ShouldBe(expected: session.Definitions.Items[Axe].MaximumCondition
                .ShouldNotBeNull());
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Axe) == 11, limit: 5);
        Hands(session: session, id: Second).ShouldBeEmpty();
    }

    /// <summary>
    /// A master with two knives in its hands puts one into its pockets, and the axe comes into the free hand (U-22).
    /// Beside a bow the other hand can hold only arrows, so both knives go into the pockets.
    /// </summary>
    [Theory]
    [InlineData(Axe, 10, "IT-03 IT-26")]
    [InlineData(Bow, 5, "IT-07")]
    public void FullHands_TheThingsInTheWayGoIntoThePack(string product, int stock, string hands)
    {
        FoundationSession session = InTheEvening((product, 1));
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "left-hand", definitionId: "IT-03");
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "right-hand", definitionId: "IT-03");
        CampHuntTests.Stepped(session: session);
        Hands(session: session, id: Second).ShouldBe(expected: hands.Split(separator: ' '));
        Carried(session: session, id: Second, definition: "IT-03").ShouldBe(expected: 2);
        Stock(session: session, definition: product).ShouldBe(expected: stock);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: product) == stock + 1,
                limit: 5);
        Stock(session: session, definition: "IT-03").ShouldBe(expected: 5);
    }

    /// <summary>
    /// A master with two clubs, which fit into no pocket, brings one to the stash and keeps the other. Then it carries
    /// the axe in the free hand (U-22). Beside a bow the other hand can hold only arrows, so both clubs go to the
    /// stash.
    /// </summary>
    [Theory]
    [InlineData(Axe, 10, 1)]
    [InlineData(Bow, 5, 0)]
    public void FullHands_TheThingsInTheWayGoToTheStash(string product, int stock, int kept)
    {
        FoundationSession session = InTheEvening((product, 1));
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "left-hand", definitionId: Club);
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "right-hand", definitionId: Club);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: product) == stock + 1,
                limit: 15);
        Stock(session: session, definition: Club).ShouldBe(expected: 7 - kept);
        Hands(session: session, id: Second).ShouldBe(expected: Enumerable.Repeat(element: Club, count: kept));
    }

    /// <summary>
    /// A master without any pocket cannot take a bundle of arrows. It waits at the bench, and the building says that
    /// there is no room. Nothing is lost.
    /// </summary>
    [Fact]
    public void NoRoomAtAll_ProductsStayAndTheBuildingSaysWhy()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        string bare = Bare(session: session, role: "workshop-master");
        CampReservesTests.Place(session: session, survivorId: bare, x: 6000);
        CampSafetyTests.StepTo(session: session, elapsed: Evening);
        Put(session: session, wood: 0, queue: [], work: 0, products: [(Arrows, 10)]);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: bare).ShouldBe(expected: (CampActivityKind.Crafting, Workshop,
                    CraftDuty.NoRoomStage));
            Row(session: session, id: Workshop).Waiting.ShouldBe(expected: WorksWaiting.Room);
            Finished(session: session).ShouldBe(expected: [(Arrows, 10)]);
        }
    }

    /// <summary>
    /// One whole workshop day from the fire, with 15 wood in the stash. The master fetches wood three times, five at a
    /// time. The axe is ready at second 63, the hammer at 103, the bow at 165, the arrows at 195 and the club at 237.
    /// They use 11 wood, and 4 stay on the bench. In the evening the axe and the club go in the hands and the hammer
    /// and the arrows in the pockets. The bow cannot travel beside a tool, so it goes with a second trip.
    /// </summary>
    [Fact]
    public void FullDay_FiveProductsFromFifteenWood()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        CampRolesTests.Stock(session: session, definition: Wood, quantity: 10);
        CampReservesTests.Place(session: session, survivorId: Second, x: CampSafetyTests.FireX,
                role: "workshop-master");
        Put(session: session, wood: 0, queue: [Axe, Hammer, Bow, Arrows, Club]);
        (List<int> ready, int trips) = Watched(session: session, seconds: 300);
        ready.Count.ShouldBe(expected: 5);
        foreach ((int second, int expected) in ready.Zip(second: (int[])[63, 103, 165, 195, 237]))
        {
            second.ShouldBeInRange(from: expected - 3, to: expected + 3);
        }

        trips.ShouldBe(expected: 3);
        Finished(session: session).ShouldBe(expected: [(Axe, 1), (Hammer, 1), (Bow, 1), (Arrows, 10), (Club, 1)]);
        (Bench(session: session).Wood, Stock(session: session, definition: Wood)).ShouldBe(expected: (4, 0));
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        CampHuntTests.Stepped(session: session);
        Finished(session: session).ShouldBe(expected: [(Bow, 1)]);
        Hands(session: session, id: Second).ShouldBe(expected: [Club, Axe]);
        (Carried(session: session, id: Second, definition: Hammer), Carried(session: session, id: Second,
                definition: Arrows)).ShouldBe(expected: (1, 10));
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Bow) == 6, limit: 10);
        ((string[])[Axe, Hammer, Club, Arrows]).Select(selector: id => Stock(session: session, definition: id))
                .ShouldBe(expected: [11, 11, 6, 250]);
        Bench(session: session).Wood.ShouldBe(expected: 4);
    }

    /// <summary>The master at its bench in the evening, with these products on it.</summary>
    private static FoundationSession InTheEvening(params (string product, int quantity)[] products)
    {
        FoundationSession session = Crafting();
        CampSafetyTests.StepTo(session: session, elapsed: Evening);
        Put(session: session, wood: 0, queue: [], work: 0, products: products);
        return session;
    }

    /// <summary>Goes on second by second and lists when a product was ready, and how often wood was fetched.</summary>
    private static (List<int> ready, int trips) Watched(FoundationSession session, int seconds)
    {
        List<int> ready = [];
        int trips = 0;
        int before = 0;
        for (int second = 1; second <= seconds; second++)
        {
            CampHuntTests.Stepped(session: session);
            if (Finished(session: session).Length > ready.Count)
            {
                ready.Add(item: second);
            }

            int wood = Carried(session: session, id: Second, definition: Wood);
            if (wood > before)
            {
                wood.ShouldBe(expected: 5);
                trips++;
            }

            before = wood;
        }

        return (ready, trips);
    }
}

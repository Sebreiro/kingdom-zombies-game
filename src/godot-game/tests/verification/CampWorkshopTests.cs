using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the work of the workshop master by day: the wood it fetches, the time of each product and what stops the
/// work (specification 17.9, Workshop). What it carries away is in <see cref="CampWorkshopCarryTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorkshopTests
{
    /// <summary>
    /// The master fetches wood only when the next product lacks it, not for a later one. It brings five from the stash
    /// to the bench.
    /// </summary>
    [Fact]
    public void Wood_IsFetchedWhenTheNextProductLacksIt()
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 3, queue: [Axe, Club]);
        for (int step = 0; step < 59; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).stage.ShouldBe(expected: CraftDuty.BenchStage);
        }

        CampHuntTests.Stepped(session: session);
        Finished(session: session).ShouldBe(expected: [(Axe, 1)]);
        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: Wood) == 5,
                limit: 3);
        (Stock(session: session, definition: Wood), Bench(session: session).Wood).ShouldBe(expected: (0, 0));
        CampHuntTests.Until(session: session, done: () => Bench(session: session).Wood == 5, limit: 3);
        Carried(session: session, id: Second, definition: Wood).ShouldBe(expected: 0);
        CampHuntTests.Stepped(session: session);
        Bench(session: session).Work.ShouldBe(expected: 1000);
    }

    /// <summary>
    /// A master whose pockets are full of loot brings the loot to the stash and then takes the wood. Nothing is lost.
    /// </summary>
    [Fact]
    public void Wood_NoRoomInThePockets_LootGoesToTheStashFirst()
    {
        FoundationSession session = Crafting();
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: Scraps, quantity: 60);
        Put(session: session, wood: 0, queue: [Axe]);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId,
                RoomWalk.Stage));
        CampHuntTests.Until(session: session, done: () => Bench(session: session).Wood == 5, limit: 10);
        Stock(session: session, definition: Scraps).ShouldBe(expected: 5 + 60);
    }

    /// <summary>With an empty queue the master stands at the bench and fetches nothing.</summary>
    [Fact]
    public void EmptyQueue_MasterWaitsAtTheBench()
    {
        FoundationSession session = Crafting();
        for (int step = 0; step < 15; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Crafting, Workshop,
                    CraftDuty.BenchStage));
            CampSafetyTests.Position(session: session, id: Second).ShouldBe(expected: 6000);
        }

        Stock(session: session, definition: Wood).ShouldBe(expected: 5);
    }

    /// <summary>
    /// Each product takes exactly its time and uses its wood only in the moment when it is finished. Arrows come ten
    /// at a time.
    /// </summary>
    [Theory]
    [InlineData(Axe, 1, 3, 60)]
    [InlineData(Hammer, 1, 2, 40)]
    [InlineData(Bow, 1, 3, 60)]
    [InlineData(Arrows, 10, 1, 30)]
    [InlineData(Club, 1, 2, 40)]
    public void Product_IsFinishedAfterItsTimeAndThenUsesItsWood(string product, int quantity, int wood, int seconds)
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 10, queue: [product]);
        int milliseconds = seconds * 1000;
        CampHuntTests.Stepped(session: session, elapsed: milliseconds - 1);
        Finished(session: session).ShouldBeEmpty();
        (Bench(session: session).Wood, Bench(session: session).Work).ShouldBe(expected: (10, milliseconds - 1));
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Finished(session: session).ShouldBe(expected: [(product, quantity)]);
        (Bench(session: session).Wood, Bench(session: session).Work).ShouldBe(expected: (10 - wood, 0));
        Bench(session: session).Queue.ShouldBeEmpty();
    }

    /// <summary>
    /// One long step and many short ones make the same products in the order of the queue: after 100 seconds the
    /// arrows and the hammer are ready, and the axe has 30 seconds.
    /// </summary>
    [Fact]
    public void LongStep_MakesTheSameProductsAsShortSteps()
    {
        FoundationSession first = Crafting();
        FoundationSession second = Crafting();
        Put(session: first, wood: 10, queue: [Arrows, Hammer, Axe]);
        Put(session: second, wood: 10, queue: [Arrows, Hammer, Axe]);
        CampHuntTests.Stepped(session: first, elapsed: 100_000);
        foreach (int elapsed in (int[])[29_999, 1, 777, 39_224, 1, 29_998])
        {
            CampHuntTests.Stepped(session: second, elapsed: elapsed);
        }

        foreach (FoundationSession session in (FoundationSession[])[first, second])
        {
            Finished(session: session).ShouldBe(expected: [(Arrows, 10), (Hammer, 1)]);
            Bench(session: session).Queue.ShouldBe(expected: [Axe]);
            (Bench(session: session).Wood, Bench(session: session).Work).ShouldBe(expected: (7, 30_000));
        }
    }

    /// <summary>
    /// Without enough wood on the bench and in the stash nothing is made. The master waits at the bench and starts
    /// when wood comes into the stash.
    /// </summary>
    [Fact]
    public void NoWood_MasterWaitsAndStartsWhenWoodComes()
    {
        FoundationSession session = Crafting();
        CampRolesTests.Withdraw(session: session, definitions: [Wood]);
        Put(session: session, wood: 1, queue: [Hammer]);
        for (int step = 0; step < 15; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).stage.ShouldBe(expected: CraftDuty.BenchStage);
        }

        Bench(session: session).Work.ShouldBe(expected: 0);
        CampRolesTests.Stock(session: session, definition: Wood, quantity: 4);
        CampHuntTests.Until(session: session, done: () => Finished(session: session).Length == 1, limit: 50);
        (Bench(session: session).Wood, Stock(session: session, definition: Wood)).ShouldBe(expected: (3, 0));
    }

    /// <summary>
    /// The workshop makes nothing at night. A step over nightfall counts only its ten seconds of daylight, and in the
    /// morning the master goes on with the same product. It walks to bed second by second, because a figure walks on
    /// for the whole of one long step.
    /// </summary>
    [Fact]
    public void Night_StopsTheWorkUntilTheMorning()
    {
        FoundationSession session = Crafting();
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 10_000);
        Put(session: session, wood: 10, queue: [Axe]);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk + 60_000);
        Bench(session: session).Work.ShouldBe(expected: 10_000);
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null, limit: 5);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 1);
        Bench(session: session).Work.ShouldBe(expected: 10_000);
        CampHuntTests.Until(session: session, done: () => Bench(session: session).Work > 10_000, limit: 15);
    }

    /// <summary>
    /// The bell calls the master away from the bench. The begun product, the wood and the queue stay as they are, and
    /// after the alarm the master goes on with the same product.
    /// </summary>
    [Fact]
    public void Alarm_StopsTheWorkUntilItIsOver()
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 10, queue: [Axe, Club], work: 20_000);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
        decimal begun = Bench(session: session).Work;
        begun.ShouldBeInRange(from: 20_000, to: 21_000);
        Calm(session: session);
        Bench(session: session).Work.ShouldBe(expected: begun);
        CampHuntTests.Until(session: session, done: () => Bench(session: session).Work > begun, limit: 15);
        (Bench(session: session).Work, Bench(session: session).Wood).ShouldBe(expected: (begun + 1000, 10));
        Bench(session: session).Queue.ShouldBe(expected: [Axe, Club]);
    }

    /// <summary>
    /// Only a workshop master makes products. Another survivor at the bench makes nothing, and neither does a master
    /// that a player controls.
    /// </summary>
    [Fact]
    public void Bench_NeedsAnUncontrolledMaster()
    {
        FoundationSession session = Yard();
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        CampReservesTests.Place(session: session, survivorId: Third, x: 6000, role: "worker");
        Put(session: session, wood: 10, queue: [Axe]);
        Go(session: session, seconds: 3);
        Bench(session: session).Work.ShouldBe(expected: 0);
        session = Crafting();
        Put(session: session, wood: 10, queue: [Axe]);
        Go(session: session, seconds: 2);
        _ = SurvivorsDeathTests.Join(session: session);
        session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Second);
        Go(session: session, seconds: 3);
        Bench(session: session).Work.ShouldBe(expected: 2000);
    }

    /// <summary>
    /// While a workshop stands, its master hauls no loot, also with nothing to make. Another survivor does it.
    /// </summary>
    [Fact]
    public void Loot_IsNotForTheMasterOfAStandingWorkshop()
    {
        FoundationSession session = Crafting();
        _ = CampHaulTests.Pile(session: session, pileId: "loot", x: 7000, items: [("IT-01", 5)]);
        int money = Stock(session: session, definition: "IT-01");
        CampHuntTests.Until(session: session, done: () =>
        {
            Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Crafting);
            return Stock(session: session, definition: "IT-01") == money + 5;
        }, limit: 15);
    }

    /// <summary>A workshop master without a workshop hauls loot like the others.</summary>
    [Fact]
    public void Loot_IsForAMasterWithoutAWorkshop()
    {
        FoundationSession session = Yard();
        CampReservesTests.Place(session: session, survivorId: Second, x: 6000, role: "workshop-master");
        _ = CampHaulTests.Pile(session: session, pileId: "loot", x: 7000, items: [("IT-01", 5)]);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Hauling);
    }

    /// <summary>
    /// A destroyed workshop loses its wood, its queue, the work and the finished products. The wood in the hands of the
    /// master goes back to the stash.
    /// </summary>
    [Fact]
    public void WorkshopFalls_LosesEverythingOnTheBench()
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 2, queue: [Axe], work: 0, products: [(Hammer, 1)]);
        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: Wood) == 5,
                limit: 3);
        Fall(session: session, id: Workshop);
        CampHuntTests.Stepped(session: session);
        Works(session: session).Benches.ShouldBeEmpty();
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Wood) == 5, limit: 5);
        Stock(session: session, definition: Hammer).ShouldBe(expected: 10);
    }
}

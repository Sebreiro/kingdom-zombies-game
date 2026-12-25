using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks a walk to the stash with goods and own things together (specification 17.9, Making room). A hungry hauler
/// brings money home, and its pack has no room for the meat of the stash. So it takes its spare arrows along. The knife
/// in its hand gives no room, so it is no goods: the hauler fights with it. Its stronger club lies in the pack.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampMixedWalkTests
{
    /// <summary>
    /// The walk helps: the money and the arrows are in the stash, the hauler has eaten one meat, and the knife never
    /// left its hand.
    /// </summary>
    [Fact]
    public void Meal_GetsItsRoomWithoutTheKnife()
    {
        FoundationSession session = Mixed();
        CampHuntTests.Until(session: session, done: () =>
        {
            Hands(session: session, id: Second).ShouldBe(expected: [Knife]);
            return Stock(session: session, definition: Meat) < 10;
        }, limit: 10);
        Home(session: session);
        CampHuntTests.Until(session: session, done: () => SurvivorsMeleeTests.Survivor(session: session, id: Second)
                .Health > 50, limit: 10);
    }

    /// <summary>
    /// A zombie comes to both sides of the hauler, so there is no way out. It strikes the nearest one with its knife,
    /// for 10 damage, and does not stand still. The goods stay with it and come to the stash afterwards.
    /// </summary>
    [Fact]
    public void NoWayOut_HaulerStrikesWithItsKnife()
    {
        FoundationSession session = Mixed();
        decimal here = CampSafetyTests.Position(session: session, id: Second);
        CampSafetyTests.Threat(session: session, id: "left", x: here - 1900);
        CampSafetyTests.Threat(session: session, id: "right", x: here + 700);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Defending, "right", 0));
        SurvivorsMeleeTests.Survivor(session: session, id: Second).Strikes.ShouldBe(expected: 1);
        (SurvivorsMeleeTests.Survivor(session: session, id: "left").Health, SurvivorsMeleeTests.Survivor(
                session: session, id: "right").Health).ShouldBe(expected: (100, 90));
        Hands(session: session, id: Second).ShouldBe(expected: [Knife]);
        Carried(session: session, id: Second, definition: "IT-01").ShouldBe(expected: 25);
        Leave(session: session, hostile: "left");
        Leave(session: session, hostile: "right");
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: "IT-01") == 2025,
                limit: 10);
        Home(session: session);
    }

    /// <summary>
    /// The bell rings on the walk. The hauler answers it at once: it takes its club out of the pack beside the knife
    /// and does not go to the stash. The money and the arrows stay with it, and after the alarm they come home.
    /// </summary>
    [Fact]
    public void Bell_HaulerTakesItsClubAndKeepsTheKnife()
    {
        FoundationSession session = Mixed();
        Alarm(session: session);
        for (int step = 0; step < 30; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Mustering, null, 0));
            Hands(session: session, id: Second).ShouldBe(expected: [Knife, Club]);
        }

        Carried(session: session, id: Second, definition: "IT-01").ShouldBe(expected: 25);
        Carried(session: session, id: Second, definition: Arrows).ShouldBe(expected: 90);
        Calm(session: session);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: "IT-01") == 2025,
                limit: 10);
        Stock(session: session, definition: Knife).ShouldBe(expected: 5);
        Carried(session: session, id: Second, definition: Knife).ShouldBe(expected: 1);
    }

    private const string Knife = "IT-03";
    private const string Meat = "IT-10";

    /// <summary>
    /// The unemployed survivor-02 on its way to the stash with 25 money as loot, 100 ms after it found out that no meat
    /// fits into its pack. Its pack is full: the shirt has arrows, the trousers a helmet, and the belt the club, the
    /// money and more arrows. The money alone frees one square, and the meat needs two. The walk brings the money and
    /// the arrows, and not the knife.
    /// </summary>
    private static FoundationSession Mixed()
    {
        FoundationSession session = Yard();
        CampRolesTests.Stock(session: session, definition: Meat, quantity: 10);
        CampReservesTests.Place(session: session, survivorId: Second, x: 10_000);
        long belt = CampReservesTests.Wear(session: session, survivorId: Second, slot: "belt", definitionId: "IT-21");
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "right-hand", definitionId: Knife);
        long shirt = Worn(session: session, slot: "torso-clothing");
        long first = CampEquipmentTests.Into(session: session, containerId: shirt, definitionId: Arrows, x: 0, y: 0,
                rotated: true, quantity: 30);
        _ = CampEquipmentTests.Into(session: session, containerId: Worn(session: session, slot: "legs"),
                definitionId: "IT-18", x: 0, y: 0);
        _ = CampEquipmentTests.Into(session: session, containerId: belt, definitionId: Club, x: 0, y: 0,
                rotated: true);
        long second = CampEquipmentTests.Into(session: session, containerId: belt, definitionId: Arrows, x: 0, y: 1,
                rotated: true, quantity: 30);
        long third = CampEquipmentTests.Into(session: session, containerId: belt, definitionId: Arrows, x: 2, y: 1,
                rotated: true, quantity: 30);
        long money = CampEquipmentTests.Into(session: session, containerId: belt, definitionId: "IT-01", x: 3, y: 0,
                quantity: 25);
        CampReservesTests.Exhaust(session: session, survivorId: Second, health: 50, stamina: 100);
        Record(session: session, id: Second, kind: CampActivityKind.Hauling, target: RunWorld.StashId, stage: 1,
                cargo: money);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId, 1));
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected:
                [first, second, third, money]);
        return session;
    }

    /// <summary>
    /// Expects the goods in the stash, and the knife and the club with the hauler: the stash has its five knives and
    /// five clubs of the start.
    /// </summary>
    private static void Home(FoundationSession session)
    {
        (Stock(session: session, definition: "IT-01"), Stock(session: session, definition: Arrows), Stock(
                session: session, definition: Knife), Stock(session: session, definition: Club)).ShouldBe(
                        expected: (2025, 330, 5, 5));
        Hands(session: session, id: Second).ShouldBe(expected: [Knife]);
        Carried(session: session, id: Second, definition: Club).ShouldBe(expected: 1);
    }

    private static long Worn(FoundationSession session, string slot)
    {
        return session.Inventory.Equipped(survivorId: Second, slot: slot).ShouldNotBeNull().Id;
    }
}

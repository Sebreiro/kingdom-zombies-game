using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks goods that travel in a hand while a zombie is near or the bell rings (specification 17.9, Bell, decision
/// U-38): the survivor keeps them, takes no weapon into its hands and never fights with them, and they reach the stash.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampHandGoodsTests
{
    /// <summary>
    /// A workshop master walks to the stash with a new bow in its hand when a zombie comes near. It flees with the bow
    /// in its hand, also when it has arrows in its pockets, and brings the bow to the stash afterwards. Nothing falls
    /// to the ground. The stash is one second away, so the first step is a short one.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Day_ZombieNear_MasterFleesWithTheBowAndBringsItHome(bool arrows)
    {
        FoundationSession session = Carrying(product: Bow, own: arrows ? Arrows : null);
        long bow = Held(session: session, id: Second, definition: Bow).Id;
        CampSafetyTests.Threat(session: session, id: "zombie", x: CampSafetyTests.Position(session: session,
                id: Second) + 10_000);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Fleeing);
        Hands(session: session, id: Second).ShouldBe(expected: [Bow]);
        CampHuntTests.Until(session: session, done: () =>
        {
            bool home = Stock(session: session, definition: Bow) == 6;
            Hands(session: session, id: Second).ShouldBe(expected: home ? [] : [Bow]);
            return home;
        }, limit: 30);
        session.Inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBeOfType<StashCell>();
        Struck(session: session).ShouldBe(expected: 0);
    }

    /// <summary>
    /// With a zombie on both sides there is no way out. The master stands and keeps the bow, and it does not defend,
    /// because it has no weapon in its other hand. The steps are short, because the stash is one second away.
    /// </summary>
    [Fact]
    public void Day_NoWayOut_MasterKeepsTheBowAndDoesNotFight()
    {
        FoundationSession session = Carrying(product: Bow);
        decimal here = CampSafetyTests.Position(session: session, id: Second);
        CampSafetyTests.Threat(session: session, id: "left", x: here - 11_000);
        CampSafetyTests.Threat(session: session, id: "right", x: here + 9000);
        for (int step = 0; step < 50; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
            Hands(session: session, id: Second).ShouldBe(expected: [Bow]);
        }

        Struck(session: session).ShouldBe(expected: 0);
    }

    /// <summary>
    /// The bell calls a master with a bow in its hand. It brings the bow to the stash first, and with empty hands it
    /// answers the bell.
    /// </summary>
    [Fact]
    public void Bell_MasterBringsTheBowToTheStashThenAnswers()
    {
        FoundationSession session = Carrying(product: Bow);
        Alarm(session: session);
        CampHuntTests.Until(session: session, done: () =>
        {
            bool home = Stock(session: session, definition: Bow) == 6;
            if (!home)
            {
                Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId, 1));
                Hands(session: session, id: Second).ShouldBe(expected: [Bow]);
            }

            return home;
        }, limit: 6);
        CampHuntTests.Stepped(session: session);
        Alarmed(session: session).ShouldBeTrue();
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
    }

    /// <summary>
    /// A zombie comes near during the alarm: the master with the bow does not defend like the others. It flees with
    /// the bow, and the bow reaches the stash.
    /// </summary>
    [Fact]
    public void Bell_ZombieNear_MasterWithTheBowStaysOutOfTheFight()
    {
        FoundationSession session = Carrying(product: Bow);
        Alarm(session: session);
        CampSafetyTests.Threat(session: session, id: "zombie", x: CampSafetyTests.Position(session: session,
                id: Second) + 10_000);
        CampHuntTests.Until(session: session, done: () =>
        {
            bool home = Stock(session: session, definition: Bow) == 6;
            Doing(session: session, id: Second).kind.ShouldNotBe(expected: CampActivityKind.Defending);
            Hands(session: session, id: Second).ShouldBe(expected: home ? [] : [Bow]);
            return home;
        }, limit: 30);
        Struck(session: session).ShouldBe(expected: 0);
    }

    /// <summary>
    /// A master with its own club in one hand and a new axe in the other one answers the bell. It strikes with the
    /// club alone: the club wears and the axe stays new. It takes no other weapon.
    /// </summary>
    [Fact]
    public void Bell_OwnClubBesideTheAxe_OnlyTheClubFights()
    {
        FoundationSession session = Carrying(product: Axe, own: Club);
        Alarm(session: session);
        CampSafetyTests.Threat(session: session, id: "zombie", x: CampSafetyTests.Position(session: session,
                id: Second) + 3000);
        CampHuntTests.Stepped(session: session);
        CampHuntTests.Until(session: session, done: () =>
        {
            Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Defending);
            Hands(session: session, id: Second).ShouldBe(expected: [Club, Axe]);
            return Held(session: session, id: Second, definition: Club).Condition
                    < session.Definitions.Items[Club].MaximumCondition;
        }, limit: 10);
        Held(session: session, id: Second, definition: Axe).Condition.ShouldBe(
                expected: session.Definitions.Items[Axe].MaximumCondition);
        CampSafetyTests.Root(session: session).Camp.Works.Borrowers.Contains(value: Second,
                comparer: StringComparer.Ordinal).ShouldBeFalse();
    }

    /// <summary>
    /// The master becomes a guard while the bow is in its hand and a zombie is near. The new guard keeps the bow and
    /// does not fight with its fists. When the zombie is gone, the bow comes to the stash.
    /// </summary>
    [Fact]
    public void Guard_WithTheBowOfItsOldJob_KeepsItUntilTheStash()
    {
        FoundationSession session = Carrying(product: Bow);
        decimal here = CampSafetyTests.Position(session: session, id: Second);
        CampSafetyTests.Threat(session: session, id: "zombie", x: here + 9000);
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: Second, role: "melee-warrior", price: 15)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        for (int step = 0; step < 3; step++)
        {
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).kind.ShouldNotBe(expected: CampActivityKind.Defending);
            Hands(session: session, id: Second).ShouldBe(expected: [Bow]);
        }

        Struck(session: session).ShouldBe(expected: 0);
        Leave(session: session, hostile: "zombie");
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Bow) == 6, limit: 30);
    }

    /// <summary>
    /// The master in the evening, one second after it took the product from the bench into its hand. It may have one
    /// thing of its own: a club in the other hand, or five arrows in its pockets.
    /// </summary>
    private static FoundationSession Carrying(string product, string? own = null)
    {
        FoundationSession session = Crafting();
        if (CampSafetyTests.Same(left: own, right: Club))
        {
            _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "left-hand", definitionId: Club);
        }
        else if (own is not null)
        {
            _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: own, quantity: 5);
        }

        CampSafetyTests.StepTo(session: session, elapsed: Evening);
        Put(session: session, wood: 0, queue: [], work: 0, products: [(product, 1)]);
        CampHuntTests.Stepped(session: session);
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected:
                [Held(session: session, id: Second, definition: product).Id]);
        return session;
    }

    /// <summary>Counts the strikes that the master has made.</summary>
    private static int Struck(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: Second).Strikes;
    }
}

using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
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
        Surround(session: session);
        Waits(session: session);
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
    /// The master becomes a guard while the bow is in its hand and a zombie is near, by day or during an alarm. It
    /// gets away step by step like a survivor without a guard job, brings the bow to the stash and does not fight on
    /// the way. Then it is an ordinary guard: it takes its weapon and goes to its post. The zombie is so far away that
    /// the flight ends before the stash is in reach, and that a guard at the stash does not answer it: a guard answers
    /// at 15 u, and at 16 u with a bow and arrows.
    /// </summary>
    [Theory]
    [InlineData("melee-warrior", false)]
    [InlineData("melee-warrior", true)]
    [InlineData("warrior-archer", false)]
    [InlineData("warrior-archer", true)]
    public void Guard_WithTheBowOfItsOldJob_FleesBringsItHomeAndGuards(string role, bool bell)
    {
        const decimal Zombie = 20_500;
        FoundationSession session = Carrying(product: Bow);
        long bow = Held(session: session, id: Second, definition: Bow).Id;
        CampReservesTests.Place(session: session, survivorId: Second, x: 9000);
        CampSafetyTests.Threat(session: session, id: "zombie", x: Zombie);
        if (bell)
        {
            Alarm(session: session);
        }

        Enlist(session: session, role: role, sequence: 2);
        decimal distance = Zombie - CampSafetyTests.Position(session: session, id: Second);
        distance.ShouldBeLessThan(expected: 12_000);
        CampHuntTests.Stepped(session: session, elapsed: 100);
        while (distance <= 12_000)
        {
            Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Fleeing);
            Hands(session: session, id: Second).ShouldBe(expected: [Bow]);
            CampHuntTests.Stepped(session: session, elapsed: 100);
            decimal next = Zombie - CampSafetyTests.Position(session: session, id: Second);
            next.ShouldBeGreaterThan(expected: distance);
            distance = next;
        }

        Short(session: session, done: () => session.Inventory.Find(itemId: bow).ShouldNotBeNull().Location
                is StashCell, each: () => Doing(session: session, id: Second).kind.ShouldNotBe(
                        expected: CampActivityKind.Defending));
        Struck(session: session).ShouldBe(expected: 0);
        Short(session: session, done: () => Doing(session: session, id: Second).kind == CampActivityKind.Guarding
                && Hands(session: session, id: Second).Length > 0);
        CampSafetyTests.Position(session: session, id: Second).ShouldBeInRange(from: -4000, to: 4000);
        CampSafetyTests.Intent(session: session, id: Second).ShouldBe(expected: 1);
        session.Inventory.CarriedBy(survivorId: Second).Any(predicate: item => RunCombatRefill.InHand(item: item)
                && RunCombatRefill.Usable(item: item) && session.Definitions.Combat.Weapons.ContainsKey(
                        key: item.DefinitionId)).ShouldBeTrue();
        Alarmed(session: session).ShouldBe(expected: bell);
    }

    /// <summary>
    /// The master becomes a guard beside the stash while a zombie is near and the way out is open. It does not run past
    /// the stash with the bow: it puts the bow down in the same step, defends and strikes. That holds also when it is
    /// hungry and carries a meal.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Guard_AtTheStash_PutsTheBowDownAndFights(bool bell, bool hungry)
    {
        FoundationSession session = Carrying(product: Bow);
        long bow = Held(session: session, id: Second, definition: Bow).Id;
        CampReservesTests.Place(session: session, survivorId: Second, x: 3000);
        if (hungry)
        {
            _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-10", quantity: 2);
            CampReservesTests.Exhaust(session: session, survivorId: Second, health: 50, stamina: 100);
        }

        CampSafetyTests.Threat(session: session, id: "zombie", x: 14_000);
        if (bell)
        {
            Alarm(session: session);
        }

        Enlist(session: session, role: "melee-warrior", sequence: 2);
        CampHuntTests.Stepped(session: session, elapsed: 100);
        Fights(session: session, bow: bow);
    }

    /// <summary>
    /// The flight of the new guard leads to the stash while the zombie is still near. As soon as the stash is in reach
    /// the guard puts the bow down there and turns to fight. It does not run on.
    /// </summary>
    [Theory]
    [InlineData("melee-warrior", false)]
    [InlineData("melee-warrior", true)]
    [InlineData("warrior-archer", false)]
    [InlineData("warrior-archer", true)]
    public void Guard_FlightReachesTheStash_PutsTheBowDownAndFights(string role, bool bell)
    {
        FoundationSession session = Carrying(product: Bow);
        long bow = Held(session: session, id: Second, definition: Bow).Id;
        CampSafetyTests.Threat(session: session, id: "zombie", x: 15_000);
        if (bell)
        {
            Alarm(session: session);
        }

        Enlist(session: session, role: role, sequence: 2);
        AtStash(session: session).ShouldBeFalse();
        Short(session: session, done: () => AtStash(session: session), each: () =>
        {
            if (!AtStash(session: session))
            {
                Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Fleeing);
                Hands(session: session, id: Second).ShouldBe(expected: [Bow]);
            }
        });
        Fights(session: session, bow: bow);
    }

    /// <summary>
    /// A new guard with its own club in one hand and a new axe of its old job in the other one does not flee. It
    /// defends, strikes with the club alone and keeps the axe. When the zombie is gone, the axe comes to the stash and
    /// the club stays with the guard.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Guard_OwnClubBesideTheAxe_FightsWithTheClubAndKeepsTheAxe(bool bell)
    {
        FoundationSession session = Carrying(product: Axe, own: Club);
        long axe = Held(session: session, id: Second, definition: Axe).Id;
        long club = Held(session: session, id: Second, definition: Club).Id;
        CampSafetyTests.Threat(session: session, id: "zombie", x: CampSafetyTests.Position(session: session,
                id: Second) + 3000);
        if (bell)
        {
            Alarm(session: session);
        }

        Enlist(session: session, role: "melee-warrior", sequence: 2);
        Short(session: session, done: () => session.Inventory.Find(itemId: club).ShouldNotBeNull().Condition
                < session.Definitions.Items[Club].MaximumCondition, each: () =>
                {
                    Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Defending, "zombie", 0));
                    Hands(session: session, id: Second).ShouldBe(expected: [Club, Axe]);
                });
        session.Inventory.Find(itemId: axe).ShouldNotBeNull().Condition.ShouldBe(
                expected: session.Definitions.Items[Axe].MaximumCondition);
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected: [axe]);
        Leave(session: session, hostile: "zombie");
        Short(session: session, done: () => session.Inventory.Find(itemId: axe).ShouldNotBeNull().Location
                is StashCell);
        session.Inventory.PathTo(itemId: club).ShouldNotBeNull().IsCarriedBy(survivorId: Second).ShouldBeTrue();
    }

    /// <summary>
    /// With a zombie on both sides the new guard has no way out. It waits with the bow and does not fight. When the
    /// zombies are gone, the bow comes to the stash.
    /// </summary>
    [Fact]
    public void Guard_NoWayOut_WaitsWithTheBow()
    {
        FoundationSession session = Carrying(product: Bow);
        Surround(session: session);
        Enlist(session: session, role: "melee-warrior", sequence: 1);
        Waits(session: session);
        Leave(session: session, hostile: "left");
        Leave(session: session, hostile: "right");
        Short(session: session, done: () => Stock(session: session, definition: Bow) == 6);
        Struck(session: session).ShouldBe(expected: 0);
    }

    /// <summary>
    /// The way out closes during the flight: a second zombie stands in the way. The master stops at once and waits
    /// with the bow. It does not walk on toward the zombie.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Flight_WayOutCloses_StopsAndWaits(bool guard)
    {
        FoundationSession session = Carrying(product: Bow);
        CampSafetyTests.Threat(session: session, id: "right", x: CampSafetyTests.Position(session: session,
                id: Second) + 9000);
        if (guard)
        {
            Enlist(session: session, role: "melee-warrior", sequence: 1);
        }

        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Fleeing);
        CampSafetyTests.Threat(session: session, id: "left", x: CampSafetyTests.Position(session: session,
                id: Second) - 11_000);
        Waits(session: session);
    }

    /// <summary>
    /// Expects that the new guard has put this bow into the stash, holds no goods and defends against the zombie, and
    /// that it strikes the zombie within ten seconds.
    /// </summary>
    private static void Fights(FoundationSession session, long bow)
    {
        AtStash(session: session).ShouldBeTrue();
        session.Inventory.Find(itemId: bow).ShouldNotBeNull().Location.ShouldBeOfType<StashCell>();
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.IsEmpty.ShouldBeTrue();
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Defending, "zombie", 0));
        CampHuntTests.Until(session: session, done: () => Struck(session: session) > 0, limit: 10);
        Stock(session: session, definition: Bow).ShouldBe(expected: 6);
    }

    /// <summary>Is true when the master can put things into the stash from where it stands.</summary>
    private static bool AtStash(FoundationSession session)
    {
        return RunCampSupplies.AtStash(world: CampSafetyTests.Root(session: session).World,
                survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second));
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

    /// <summary>Puts a zombie on both sides of the master, so that there is no way out.</summary>
    private static void Surround(FoundationSession session)
    {
        decimal here = CampSafetyTests.Position(session: session, id: Second);
        CampSafetyTests.Threat(session: session, id: "left", x: here - 11_000);
        CampSafetyTests.Threat(session: session, id: "right", x: here + 9000);
    }

    /// <summary>
    /// Goes on for five seconds in short steps and expects that the master stands with the bow and does not strike.
    /// </summary>
    private static void Waits(FoundationSession session)
    {
        session.Step(elapsedMilliseconds: 100);
        decimal here = CampSafetyTests.Position(session: session, id: Second);
        for (int step = 0; step < 50; step++)
        {
            Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
            Hands(session: session, id: Second).ShouldBe(expected: [Bow]);
            CampSafetyTests.Position(session: session, id: Second).ShouldBe(expected: here);
            session.Step(elapsedMilliseconds: 100);
        }

        Struck(session: session).ShouldBe(expected: 0);
    }

    /// <summary>Gives the master a guard job from the main building, where the player stands.</summary>
    private static void Enlist(FoundationSession session, string role, long sequence)
    {
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        CampRoleChangeTests.Role(session: session, sequence: sequence, survivor: Second, role: role, price: 15)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
    }

    /// <summary>Goes on in steps of 100 ms for at most 30 seconds until it is done.</summary>
    private static void Short(FoundationSession session, Func<bool> done, Action? each = null)
    {
        for (int step = 0; !done(); step++)
        {
            step.ShouldBeLessThan(expected: 300);
            CampHuntTests.Stepped(session: session, elapsed: 100);
            each?.Invoke();
        }
    }

    /// <summary>Counts the strikes that the master has made.</summary>
    private static int Struck(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: Second).Strikes;
    }
}

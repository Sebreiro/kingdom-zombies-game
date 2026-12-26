using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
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
/// Checks the walk to the stash that only makes room (specification 17.9, Making room). The survivor brings its own
/// things there, so they are no goods: when the walk ends early, the survivor keeps them and fights with them, and it
/// makes room again later. The master has two clubs of its own, which fit into no pocket, and a bow waits at the bench.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampRoomWalkTests
{
    /// <summary>
    /// The bell rings on the walk. The master answers it at once with both clubs in its hands and borrows nothing. A
    /// zombie comes, and one attack hits it with both clubs, 18 damage each. After the alarm the master brings the
    /// clubs to the stash and then the bow.
    /// </summary>
    [Fact]
    public void Bell_MasterDefendsWithItsOwnClubs()
    {
        FoundationSession session = MakingRoom();
        Alarm(session: session);
        for (int step = 0; step < 30; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
            Armed(session: session, stock: 1);
        }

        CampSafetyTests.Threat(session: session, id: "zombie", x: CampSafetyTests.Position(session: session,
                id: Second) + 1000);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Defending, "zombie",
                AlarmDuty.Answered));
        Struck(session: session).ShouldBe(expected: 1);
        SurvivorsMeleeTests.Survivor(session: session, id: "zombie").Health.ShouldBe(expected: 64);
        Armed(session: session, stock: 1);
        CampSafetyTests.Root(session: session).Camp.Works.Borrowers.ShouldBe(expected: [Third, Fourth, Fifth, Sixth]);
        Leave(session: session, hostile: "zombie");
        Calm(session: session);
        BowComesHome(session: session);
    }

    /// <summary>
    /// A zombie comes to both sides of the master on the walk, so there is no way out. It strikes the nearest one with
    /// both of its clubs. When the zombies are gone, it makes room again and the bow comes to the stash. In the first
    /// step the master still goes 0.3 u to the left before it decides.
    /// </summary>
    [Fact]
    public void NoWayOut_MasterStrikesWithItsOwnClubs()
    {
        FoundationSession session = MakingRoom();
        decimal here = CampSafetyTests.Position(session: session, id: Second);
        CampSafetyTests.Threat(session: session, id: "left", x: here - 1900);
        CampSafetyTests.Threat(session: session, id: "right", x: here + 700);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Defending, "right", 0));
        Struck(session: session).ShouldBe(expected: 1);
        (SurvivorsMeleeTests.Survivor(session: session, id: "left").Health, SurvivorsMeleeTests.Survivor(
                session: session, id: "right").Health).ShouldBe(expected: (100, 64));
        Armed(session: session);
        Leave(session: session, hostile: "left");
        Leave(session: session, hostile: "right");
        BowComesHome(session: session);
    }

    /// <summary>
    /// A zombie comes near and there is a way out: the master flees like everybody without a guard job. Its clubs are
    /// no goods on this flight, and afterwards the bow still comes to the stash.
    /// </summary>
    [Fact]
    public void ZombieNear_MasterFleesWithItsClubs()
    {
        FoundationSession session = MakingRoom();
        CampSafetyTests.Threat(session: session, id: "zombie", x: CampSafetyTests.Position(session: session,
                id: Second) + 9000);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Fleeing);
        Armed(session: session);
        Leave(session: session, hostile: "zombie");
        BowComesHome(session: session);
    }

    /// <summary>
    /// At nightfall the walk ends, and the master goes to sleep with its clubs. When the bell rings at night, it
    /// defends with them.
    /// </summary>
    [Fact]
    public void Nightfall_MasterKeepsItsClubsAndDefendsWithThem()
    {
        FoundationSession session = MakingRoom(at: Dusk - 200);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Armed(session: session);
        Sleep(session: session, ids: Second);
        Armed(session: session);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
        Armed(session: session, stock: 1);
    }

    /// <summary>
    /// The master gets a guard job on the walk. The clubs are weapons of the new job, so it goes to its post with them
    /// and not first to the stash.
    /// </summary>
    [Fact]
    public void GuardJob_NewGuardKeepsItsClubs()
    {
        FoundationSession session = MakingRoom();
        _ = CampRecruitTests.Fund(session: session, amount: 50);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: Second, role: "melee-warrior", price: 15)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Armed(session: session);
        CampHuntTests.Until(session: session, done: () =>
        {
            Armed(session: session);
            return Doing(session: session, id: Second).kind == CampActivityKind.Guarding;
        }, limit: 5);
    }

    /// <summary>The master gets hungry on the walk and eats. Its clubs are no goods, and the bow comes home.</summary>
    [Fact]
    public void Meal_OnTheWalk_ClubsStayOwn()
    {
        FoundationSession session = MakingRoom();
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-10", quantity: 2);
        CampReservesTests.Exhaust(session: session, survivorId: Second, health: 10, stamina: 100);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Eating);
        Armed(session: session);
        BowComesHome(session: session);
    }

    /// <summary>
    /// A run that is saved on the walk goes on in the same way: the mark is in the saved record, and the bell finds a
    /// master that fights with its clubs.
    /// </summary>
    [Fact]
    public void SavedRun_KeepsTheWalk()
    {
        FoundationSession session = MakingRoom();
        byte[] saved = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: saved);
        Alarm(session: session);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
        Armed(session: session, stock: 1);
    }

    /// <summary>
    /// The bell rings on the walk, and the run is saved before the next step. The loaded run has the walk and the
    /// alarm. Its first step ends the walk, and the master answers the bell with its clubs. After the alarm the bow
    /// comes home.
    /// </summary>
    [Fact]
    public void SavedRun_AlarmIsAlreadyOn_MasterAnswersTheBell()
    {
        FoundationSession old = MakingRoom();
        Alarm(session: old);
        byte[] saved = old.CaptureRunSnapshot();
        FoundationSession session = Camp();
        session.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: saved);
        Alarmed(session: session).ShouldBeTrue();
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId,
                RoomWalk.Stage));
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
        Armed(session: session, stock: 1);
        Calm(session: session);
        BowComesHome(session: session);
    }

    /// <summary>
    /// The bell rings just before the step in which the master gets into reach of the stash. The walk ends there, no
    /// club goes into the stash, and the master answers the bell with both of them.
    /// </summary>
    [Fact]
    public void Bell_InTheStepThatReachesTheStash_NothingIsPutDown()
    {
        FoundationSession session = MakingRoom();
        CampReservesTests.Place(session: session, survivorId: Second, x: 4200);
        AtStash(session: session).ShouldBeFalse();
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId,
                RoomWalk.Stage));
        Alarm(session: session);
        session.Step(elapsedMilliseconds: 100);
        AtStash(session: session).ShouldBeTrue();
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
        Armed(session: session, stock: 1);
        Calm(session: session);
        BowComesHome(session: session);
    }

    /// <summary>
    /// A player takes the master on the walk, drops one or both clubs on the ground and leaves it again. In every step
    /// each club is there once, no two records list the same thing, and the run can be saved and loaded. In the end the
    /// bow is in the stash, no club is lost and no list has a thing on it.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Player_TakesTheMasterAndDropsClubs_NothingIsLost(int dropped)
    {
        FoundationSession session = MakingRoom();
        long[] clubs = [.. CampReservesTests.Activity(session: session, survivorId: Second).Cargo];
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Second);
        CampHuntTests.Stepped(session: session);
        for (int index = 0; index < dropped; index++)
        {
            session.ItemActions.Submit(controller: guest, sequence: index + 1, request: new DropItemRequest(
                    expected: session.Inventory.PathTo(itemId: clubs[index]).ShouldNotBeNull())).Status
                    .ShouldBe(expected: ItemActionStatus.Applied);
        }

        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(
                expected: clubs[dropped..]);
        for (int step = 0; step < 3; step++)
        {
            Sound(session: session, clubs: clubs);
        }

        session.Population.Leased(survivorId: Second).ShouldBeTrue();
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        for (int step = 0; step < 30; step++)
        {
            Sound(session: session, clubs: clubs);
        }

        Stock(session: session, definition: Bow).ShouldBe(expected: 6);
        Finished(session: session).ShouldBeEmpty();
        CampSafetyTests.Root(session: session).Camp.People.Activities.SelectMany(selector: row => row.Cargo)
                .ShouldBeEmpty();
    }

    /// <summary>
    /// Goes on for one second and expects each of the seven clubs once, no thing on two lists and a run that loads.
    /// </summary>
    private static void Sound(FoundationSession session, long[] clubs)
    {
        CampHuntTests.Stepped(session: session);
        session.Inventory.Items.Count(predicate: item => CampSafetyTests.Same(left: item.DefinitionId, right: Club))
                .ShouldBe(expected: 7);
        session.Inventory.Items.Count(predicate: item => clubs.Contains(value: item.Id)).ShouldBe(expected: 2);
        CampSafetyTests.Root(session: session).Camp.People.Activities.SelectMany(selector: row => row.Cargo)
                .ShouldBeUnique();
        byte[] saved = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
    }

    private static bool AtStash(FoundationSession session)
    {
        return RunCampSupplies.AtStash(world: CampSafetyTests.Root(session: session).World,
                survivor: SurvivorsMeleeTests.Survivor(session: session, id: Second));
    }

    /// <summary>
    /// The master on the way from its bench to the stash with a club in each hand, 100 ms after it began. The clubs are
    /// the load of the walk.
    /// </summary>
    private static FoundationSession MakingRoom(long at = Evening)
    {
        FoundationSession session = Crafting();
        CampSafetyTests.StepTo(session: session, elapsed: at);
        Put(session: session, wood: 0, queue: [], work: 0, products: [(Bow, 1)]);
        long left = CampReservesTests.Wear(session: session, survivorId: Second, slot: "left-hand",
                definitionId: Club);
        long right = CampReservesTests.Wear(session: session, survivorId: Second, slot: "right-hand",
                definitionId: Club);
        session.Step(elapsedMilliseconds: 100);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Hauling, RunWorld.StashId,
                RoomWalk.Stage));
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected: [left, right]);
        return session;
    }

    /// <summary>
    /// Expects that the master holds both clubs, that no record lists them as goods and that the bow is on the bench.
    /// Of the five clubs of the stash none is gone, or four during an alarm, because the four others take one each.
    /// </summary>
    private static void Armed(FoundationSession session, int stock = 5)
    {
        Hands(session: session, id: Second).ShouldBe(expected: [Club, Club]);
        ImmutableArray<long> cargo = CampReservesTests.Activity(session: session, survivorId: Second).Cargo;
        cargo.ShouldBeEmpty();
        Stock(session: session, definition: Club).ShouldBe(expected: stock);
        Finished(session: session).ShouldBe(expected: [(Bow, 1)]);
        CampSafetyTests.Root(session: session).Camp.People.Reservations.Any(predicate: row => CampSafetyTests.Same(
                left: row.SurvivorId, right: Second)).ShouldBeFalse();
    }

    /// <summary>Goes on until the bow and both clubs are in the stash and the hands are empty.</summary>
    private static void BowComesHome(FoundationSession session)
    {
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Bow) == 6,
                limit: 30);
        Stock(session: session, definition: Club).ShouldBe(expected: 7);
        Hands(session: session, id: Second).ShouldBeEmpty();
        Finished(session: session).ShouldBeEmpty();
    }

    private static int Struck(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: Second).Strikes;
    }
}

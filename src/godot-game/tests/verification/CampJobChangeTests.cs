using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what a survivor does when its job changes in the middle of something: the last table of specification 17.9.
/// The answers of the host to a wrong request are in <see cref="CampRoleChangeTests"/>, and the sleepers at night in
/// <see cref="CampNightRestTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampJobChangeTests
{
    /// <summary>
    /// A lumberjack that saws is outside at once and brings its axe to the stash. The wood in the store stays.
    /// </summary>
    [Fact]
    public void Sawing_LeavesTheSawmillAtOnceAndReturnsTheAxe()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        Store(session: session, wood: 4, work: 30_000);
        Change(session: session, id: Second, role: "unassigned", price: 0);
        Inside(session: session, id: Second).ShouldBeNull();
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Axe) == 10, limit: 6);
        Hands(session: session, id: Second).ShouldBeEmpty();
        Stored(session: session).ShouldBe(expected: (4, 30_000));
    }

    /// <summary>
    /// A lumberjack on its way to bed ends this walk, brings its axe to the stash and then goes inside.
    /// </summary>
    [Fact]
    public void WalkToABuildingAtNight_GoesToTheStashFirst()
    {
        FoundationSession session = Yard();
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 1000);
        CampReservesTests.Place(session: session, survivorId: Second, x: 11_000);
        CampHuntTests.Until(session: session, done: () => Doing(session: session, id: Second).kind
                == CampActivityKind.Sheltering, limit: 3);
        Change(session: session, id: Second, role: "unassigned", price: 0);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
        CampHuntTests.Until(session: session, done: () =>
        {
            bool inside = Inside(session: session, id: Second) is not null;
            (inside && Hands(session: session, id: Second).Length > 0).ShouldBeFalse();
            return inside;
        }, limit: 15);
        Stock(session: session, definition: Axe).ShouldBe(expected: 10);
    }

    /// <summary>
    /// A sleeper that gets another civilian job sleeps on with its old tool. At dawn it brings the axe to the stash
    /// and takes the hammer of the new job.
    /// </summary>
    [Fact]
    public void Asleep_ChangesItsToolAtDawn()
    {
        FoundationSession session = Yard();
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: Second);
        Change(session: session, id: Second, role: "worker", price: 8);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 1);
        Inside(session: session, id: Second).ShouldBe(expected: Main);
        Hands(session: session, id: Second).ShouldBe(expected: [Axe]);
        CampHuntTests.Until(session: session, done: () => Hands(session: session, id: Second) is [Hammer], limit: 10);
        (Stock(session: session, definition: Axe), Stock(session: session, definition: Hammer))
                .ShouldBe(expected: (10, 9));
    }

    /// <summary>
    /// A master that stops brings the wood in its hands back to the stash. The wood on the bench, the queue and the
    /// products stay, and the next master goes on with them.
    /// </summary>
    [Fact]
    public void Crafting_LeavesTheBenchToTheNextMaster()
    {
        FoundationSession session = Crafting();
        Put(session: session, wood: 1, queue: [Axe], work: 0, products: [(Arrows, 10)]);
        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: Wood) == 5,
                limit: 3);
        Change(session: session, id: Second, role: "unassigned", price: 0);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Wood) == 5, limit: 5);
        Bench(session: session).Wood.ShouldBe(expected: 1);
        Bench(session: session).Queue.ShouldBe(expected: [Axe]);
        Finished(session: session).ShouldBe(expected: [(Arrows, 10)]);
        Change(session: session, id: Third, role: "workshop-master", price: 12, sequence: 2);
        CampHuntTests.Until(session: session, done: () => Finished(session: session).Length == 2, limit: 75);
        Finished(session: session).ShouldBe(expected: [(Arrows, 10), (Axe, 1)]);
    }

    /// <summary>
    /// A lumberjack that carries wood in the evening brings the wood to the stash first, then the axe, and then it
    /// takes the hammer of the new job.
    /// </summary>
    [Fact]
    public void CarryingWood_DeliversItThenChangesTheTool()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Evening - 1);
        Store(session: session, wood: 9);
        CampHuntTests.Stepped(session: session, elapsed: 1);
        Carried(session: session, id: Second, definition: Wood).ShouldBe(expected: 5);
        Change(session: session, id: Second, role: "worker", price: 8);
        CampHuntTests.Until(session: session, done: () =>
        {
            if (Carried(session: session, id: Second, definition: Wood) > 0)
            {
                Hands(session: session, id: Second).ShouldBe(expected: [Axe]);
            }

            return Hands(session: session, id: Second) is [Hammer];
        }, limit: 12);
        Carried(session: session, id: Second, definition: Wood).ShouldBe(expected: 0);
        (Stock(session: session, definition: Wood), Stock(session: session, definition: Axe), Stored(
                session: session).wood).ShouldBe(expected: (10, 10, 4));
    }

    /// <summary>
    /// A trip outside the camp ends at once, and the survivor comes home with what it carries.
    /// </summary>
    [Theory]
    [InlineData("gatherer", "Gathering")]
    [InlineData("gatherer", "Foraging")]
    [InlineData("hunter", "Hunting")]
    [InlineData("worker", "Hauling")]
    public void TripOutside_EndsAndTheGoodsComeHome(string role, string kind)
    {
        FoundationSession session = Yard();
        CampReservesTests.Place(session: session, survivorId: Second, x: 20_000, role: role);
        long goods = Goods(session: session, id: Second, kind: Enum.Parse<CampActivityKind>(value: kind));
        Change(session: session, id: Second, role: "unassigned", price: 0);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Idle, null, 0));
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected: [goods]);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Scraps) == 7, limit: 10);
    }

    /// <summary>
    /// The loot that a worker was on its way to is free for the others in the moment when the worker loses its job.
    /// </summary>
    [Fact]
    public void OnTheWayToLoot_ReleasesIt()
    {
        FoundationSession session = Yard();
        CampCrew.Workers(session: session, ids: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: 8000);
        _ = CampHaulTests.Pile(session: session, pileId: "loot", x: 24_000, items: [("IT-01", 5)]);
        CampHuntTests.Stepped(session: session);
        CampPeopleState before = CampSafetyTests.Root(session: session).Camp.People;
        before.ReservedBy(survivorId: Second).ShouldNotBeEmpty();
        Change(session: session, id: Second, role: "unassigned", price: 0);
        CampSafetyTests.Root(session: session).Camp.People.Reservations.ShouldBeEmpty();
    }

    /// <summary>
    /// A worker that loses its job stops building. The order keeps the work that was done, and nobody without the job
    /// goes on with it.
    /// </summary>
    [Fact]
    public void Building_StopsAndTheOrderKeepsItsProgress()
    {
        FoundationSession session = Yard();
        CampRepairTests.Seat(session: session, id: Sawmill, tier: 1, last: 1, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Upgrade, tier: 2, paid: 100, total: 60, done: 10), body: CampRepairTests.Body(
                        id: Sawmill, x: 13_100, completed: true, living: true, health: 250, maximum: 250));
        CampCrew.Workers(session: session, ids: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: 13_000);
        Go(session: session, seconds: 5);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Building);
        decimal done = Progress(session: session);
        done.ShouldBeGreaterThan(expected: 10);
        Change(session: session, id: Second, role: "unassigned", price: 0);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Hammer) == 10, limit: 6);
        Go(session: session, seconds: 5);
        Progress(session: session).ShouldBe(expected: done);
    }

    /// <summary>A guard that loses its job leaves its post and brings its weapons to the stash.</summary>
    [Fact]
    public void Guard_LeavesItsPostAndReturnsItsWeapons()
    {
        FoundationSession session = Yard();
        int weapons = Weapons(session: session);
        Guard(session: session, id: Second);
        CampHuntTests.Until(session: session, done: () => Doing(session: session, id: Second).kind
                == CampActivityKind.Guarding, limit: 10);
        Hands(session: session, id: Second).ShouldNotBeEmpty();
        Change(session: session, id: Second, role: "unassigned", price: 0);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
        CampHuntTests.Until(session: session, done: () => Hands(session: session, id: Second).Length == 0, limit: 10);
        Weapons(session: session).ShouldBe(expected: weapons);
    }

    /// <summary>
    /// A guard that loses its job during an alarm answers the bell with its weapons. It returns them only after the
    /// alarm.
    /// </summary>
    [Fact]
    public void GuardInAnAlarm_AnswersTheBellWithItsWeapons()
    {
        FoundationSession session = Yard();
        int weapons = Weapons(session: session);
        Guard(session: session, id: Second);
        Go(session: session, seconds: 3);
        string[] hands = Hands(session: session, id: Second);
        hands.ShouldNotBeEmpty();
        Alarm(session: session);
        Change(session: session, id: Second, role: "unassigned", price: 0, sequence: 2);
        for (int step = 0; step < 10; step++)
        {
            CampHuntTests.Stepped(session: session);
            Hands(session: session, id: Second).ShouldBe(expected: hands);
        }

        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
        Calm(session: session);
        CampHuntTests.Until(session: session, done: () => Weapons(session: session) == weapons, limit: 10);
        Hands(session: session, id: Second).ShouldBeEmpty();
    }

    /// <summary>
    /// A survivor that answered the bell goes on with the alarm in its new job. After the alarm it brings the borrowed
    /// arrows and the bow of the old job to the stash.
    /// </summary>
    [Fact]
    public void AnsweringTheBell_GoesOnAndThenReturnsBorrowedAndOldGear()
    {
        FoundationSession session = Yard();
        (int bows, int arrows) = (Stock(session: session, definition: Bow), Stock(session: session,
                definition: Arrows));
        CampReservesTests.Place(session: session, survivorId: Third, x: CampSafetyTests.FireX, role: "hunter");
        _ = CampCrew.Give(session: session, survivorId: Third, item: Bow);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Hands(session: session, id: Third).ShouldBe(expected: [Arrows, Bow]);
        Change(session: session, id: Third, role: "gatherer", price: 8, sequence: 2);
        for (int step = 0; step < 5; step++)
        {
            Doing(session: session, id: Third).kind.ShouldBe(expected: CampActivityKind.Mustering);
            Hands(session: session, id: Third).ShouldBe(expected: [Arrows, Bow]);
            CampHuntTests.Stepped(session: session);
        }

        Calm(session: session);
        CampHuntTests.Until(session: session, done: () => Hands(session: session, id: Third).Length == 0, limit: 5);
        Stock(session: session, definition: Bow).ShouldBe(expected: bows);
        CampHuntTests.Until(session: session, done: () => Works(session: session).Borrowers.IsEmpty, limit: 5);
        Stock(session: session, definition: Arrows).ShouldBe(expected: arrows);
    }

    /// <summary>
    /// A survivor that flees or hurries home first reaches safety, also with a new civilian job. Only a new guard job
    /// ends that walk at once (U-14).
    /// </summary>
    [Theory]
    [InlineData("Fleeing")]
    [InlineData("Retreating")]
    public void RunningToSafety_OnlyAGuardJobEndsIt(string kind)
    {
        CampActivityKind running = Enum.Parse<CampActivityKind>(value: kind);
        FoundationSession session = Yard();
        CampReservesTests.Place(session: session, survivorId: Second, x: 20_000);
        Record(session: session, id: Second, kind: running);
        Change(session: session, id: Second, role: "gatherer", price: 8);
        Doing(session: session, id: Second).kind.ShouldBe(expected: running);
        Change(session: session, id: Second, role: "melee-warrior", price: 15, sequence: 2, fund: false);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Idle);
    }

    /// <summary>
    /// The host looks at the person first, then at the job that the player saw, and then at the new job. So a request
    /// about a controlled survivor says that, also when its job is another one by now.
    /// </summary>
    [Theory]
    [InlineData("survivor-01", "gatherer", "hunter", nameof(CampActionStatus.Controlled))]
    [InlineData("survivor-77", "gatherer", "hunter", nameof(CampActionStatus.SurvivorGone))]
    [InlineData("survivor-02", "gatherer", "unassigned", nameof(CampActionStatus.JobChanged))]
    [InlineData("survivor-02", "gatherer", "lumberjack", nameof(CampActionStatus.JobChanged))]
    [InlineData("survivor-02", "unassigned", "unassigned", nameof(CampActionStatus.NotEligible))]
    [InlineData("survivor-02", "unassigned", "lumberjack", nameof(CampActionStatus.JobFull))]
    public void Refusal_NamesTheFirstReason(string survivor, string from, string role, string status)
    {
        Send(session: Yard(), sequence: 1, kind: "camp-role", request: JsonSerializer.Serialize(value: new
        {
            Survivor = survivor,
            From = from,
            Role = role,
            Price = 0,
        })).ShouldBe(expected: (Enum.Parse<CampActionStatus>(value: status), false));
    }

    /// <summary>Changes the job of the survivor and pays for it. Without a price nothing is paid.</summary>
    private static void Change(FoundationSession session, string id, string role, int price, long sequence = 1,
            bool fund = true)
    {
        if (price > 0 && fund)
        {
            _ = CampRecruitTests.Fund(session: session, amount: 50);
        }

        CampRoleChangeTests.Role(session: session, sequence: sequence, survivor: id, role: role, price: price)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
    }

    private static decimal Progress(FoundationSession session)
    {
        return CampOrderTests.Structure(session: session, id: Sawmill).Order.ShouldNotBeNull().WorkDone;
    }

    /// <summary>Counts the weapons of a melee warrior in the stash.</summary>
    private static int Weapons(FoundationSession session)
    {
        return ((string[])["IT-03", Club, "IT-05", "IT-06", Axe]).Sum(selector: id => Stock(session: session,
                definition: id));
    }
}

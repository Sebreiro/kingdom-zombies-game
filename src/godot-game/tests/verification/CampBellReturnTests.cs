using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what happens after the alarm: the borrowed weapons go back, and only these (specification 17.9, End of the
/// alarm). In every test the five survivors without a player stand at the stash, which has five clubs.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBellReturnTests
{
    /// <summary>
    /// After the alarm the clubs go back to the stash and the list of the borrowers is empty. A worker keeps its
    /// hammer, and a hunter that got arrows for its own bow keeps the bow and the arrows.
    /// </summary>
    [Fact]
    public void AlarmEnds_BorrowedWeaponsGoBackAndOwnThingsStay()
    {
        FoundationSession session = Camp();
        CampCrew.Workers(session: session, ids: Second);
        CampReservesTests.Place(session: session, survivorId: Third, x: -2000, role: "hunter");
        _ = CampCrew.Give(session: session, survivorId: Third, item: "IT-07");
        int clubs = Stock(session: session, definition: Club);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Listed(session: session).ShouldBe(expected: _others);
        Stock(session: session, definition: Club).ShouldBe(expected: clubs - 4);
        Returned(session: session);
        Stock(session: session, definition: Club).ShouldBe(expected: clubs);
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-25"]);
        Hands(session: session, id: Third).ShouldBe(expected: ["IT-02", "IT-07"]);
        Hands(session: session, id: Fourth).ShouldBeEmpty();
        CampRolesTests.Marked(session: session).ShouldBeEmpty();
    }

    /// <summary>Goods stay with the survivor during the alarm and come to the stash after it.</summary>
    [Fact]
    public void AlarmEnds_GoodsComeToTheStash()
    {
        FoundationSession session = Camp();
        long goods = Goods(session: session, id: Second);
        int stock = Stock(session: session, definition: Scraps);
        Alarm(session: session);
        for (int step = 0; step < 10; step++)
        {
            CampHuntTests.Stepped(session: session);
            CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected: [goods]);
        }

        Returned(session: session);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Scraps) == stock + 2,
                limit: 5);
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBeEmpty();
    }

    /// <summary>
    /// A borrower that dies in the alarm leaves the list, and its club drops with the body. Nobody has to bring it
    /// back.
    /// </summary>
    [Fact]
    public void AlarmEnds_DeadBorrower_LeavesTheList()
    {
        FoundationSession session = Camp();
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        CampReservesTests.Place(session: session, survivorId: Second, x: -9000);
        CampSafetyTests.Threat(session: session, id: "killer", x: -8500);
        session.TryUpdateVitals(survivorId: Second, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        string corpse = SurvivorsDeathTests.Loot(session: session).Deaths[Second].CorpseId;
        session.Inventory.Items.Where(predicate: item => CampSafetyTests.Same(left: item.DefinitionId, right: Club)
                && session.Inventory.PathTo(itemId: item.Id)?.Root is CorpseEquipment body
                && CampSafetyTests.Same(left: body.CorpseId, right: corpse)).Sum(selector: item => item.Quantity)
                .ShouldBe(expected: 1);
        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Root(session: session).World.Hostiles
                .IsEmpty, limit: 15);
        Returned(session: session);
        Stock(session: session, definition: Club).ShouldBe(expected: 4);
    }

    /// <summary>
    /// A borrower that a player controls when the alarm ends keeps the club. When the player leaves it, it brings
    /// the club back.
    /// </summary>
    [Fact]
    public void AlarmEnds_ControlledBorrower_BringsItsClubBackWhenThePlayerLeaves()
    {
        FoundationSession session = Camp();
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        _ = SurvivorsDeathTests.Join(session: session);
        string taken = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        Calm(session: session);
        CampHuntTests.Until(session: session, done: () => Listed(session: session).Length == 1, limit: 5);
        for (int step = 0; step < 5; step++)
        {
            CampHuntTests.Stepped(session: session);
            Listed(session: session).ShouldBe(expected: [taken]);
            CampRolesTests.Marked(session: session).ShouldBeEmpty();
        }

        Hands(session: session, id: taken).ShouldBe(expected: [Club]);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        CampHuntTests.Until(session: session, done: () => Listed(session: session).Length == 0, limit: 5);
        Hands(session: session, id: taken).ShouldBeEmpty();
    }

    /// <summary>A borrower that a player leaves during the alarm answers the bell again, with the same club.</summary>
    [Fact]
    public void Alarm_PlayerLeavesABorrower_ItAnswersAgain()
    {
        FoundationSession session = Camp();
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        _ = SurvivorsDeathTests.Join(session: session);
        string taken = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampHuntTests.Stepped(session: session);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: taken).ShouldBe(expected: (CampActivityKind.Mustering, null, 0));
        Hands(session: session, id: taken).ShouldBe(expected: [Club]);
        Returned(session: session);
        Hands(session: session, id: taken).ShouldBeEmpty();
    }

    /// <summary>
    /// A stash that refuses the club does not stop the work of the borrower: it loses the mark and waits for
    /// nothing, but it stays a borrower. As soon as the stash takes the club, the mark comes back.
    /// </summary>
    [Fact]
    public void Return_StashRefuses_BorrowerGoesOnAndTriesAgainLater()
    {
        FoundationSession session = Camp();
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        CampBundle bundle = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        CampBundle over = bundle.WithCamp(camp: bundle.Camp.WithWorks(works: bundle.Camp.Works.WithAlarm(
                alarm: null)));
        CampInterval interval = CampReservesTests.Interval(root: CampSafetyTests.Root(session: session));
        CampBundle marked = AlarmReturn.Advance(candidate: over, interval: interval);
        marked.Camp.People.JobChanges.ShouldBe(expected: _others);
        CampBundle walking = marked.WithCamp(camp: marked.Camp.WithPeople(people: marked.Camp.People.WithActivity(
                activity: new CampActivity(survivorId: Second, kind: CampActivityKind.Returning, targetId: null,
                        stage: 0, reason: null, cargo: [], decidedAt: null))));
        CampBundle refused = AlarmReturn.Advance(candidate: walking.WithInventory(inventory: Refusing(
                session: session).Inventory), interval: interval);
        refused.Camp.People.JobChanges.ShouldBeEmpty();
        refused.Camp.Works.Borrowers.ShouldBe(expected: _others);
        refused.Camp.People.ActivityOf(survivorId: Second).ShouldNotBeNull().Kind.ShouldBe(
                expected: CampActivityKind.Idle);
        CampBundle again = AlarmReturn.Advance(candidate: refused.WithInventory(inventory: bundle.Inventory),
                interval: interval);
        again.Camp.People.JobChanges.ShouldBe(expected: _others);
    }

    /// <summary>
    /// A second alarm finds a borrower on its way to the stash. It still has the club of the first alarm, so it takes
    /// no second one, and it brings that one back after the second alarm.
    /// </summary>
    [Fact]
    public void SecondAlarm_ClubNotYetBack_IsUsedAgain()
    {
        FoundationSession session = Camp();
        int clubs = Stock(session: session, definition: Club);
        Alarm(session: session);
        for (int step = 0; step < 18; step++)
        {
            CampHuntTests.Stepped(session: session);
        }

        CampReservesTests.Place(session: session, survivorId: Second, x: -11_900);
        Calm(session: session);
        for (int step = 0; Listed(session: session).Length > 1; step++)
        {
            step.ShouldBeLessThan(expected: 20, customMessage: "the others have 4 u to the stash and this one has 8 u");
            CampHuntTests.Stepped(session: session, elapsed: 100);
        }

        Hands(session: session, id: Second).ShouldBe(expected: [Club]);
        Alarm(session: session, sequence: 2);
        Listed(session: session).ShouldBe(expected: [Second]);
        for (int step = 0; step < 6; step++)
        {
            CampHuntTests.Stepped(session: session);
            Carried(session: session, id: Second, definition: Club).ShouldBe(expected: 1);
        }

        Returned(session: session);
        Stock(session: session, definition: Club).ShouldBe(expected: clubs);
    }

    /// <summary>
    /// A borrower that becomes a guard during the alarm goes on with the alarm until it ends. Then the club is a
    /// weapon of its job, so it keeps it. The stash has no better weapon that it could take instead.
    /// </summary>
    [Fact]
    public void Alarm_BorrowerBecomesAGuard_StaysInTheAlarmAndKeepsTheClub()
    {
        FoundationSession session = Camp();
        CampRolesTests.Withdraw(session: session, definitions: ["IT-05", "IT-06", "IT-26"]);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        long club = session.Inventory.CarriedBy(survivorId: Second).Single(predicate: item => CampSafetyTests.Same(
                left: item.DefinitionId, right: Club)).Id;
        _ = CampRecruitTests.Fund(session: session, amount: 15);
        CampRoleChangeTests.Role(session: session, sequence: 2, survivor: Second, role: "melee-warrior", price: 15)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Mustering);
        Returned(session: session);
        CampHuntTests.Until(session: session, done: () => Doing(session: session, id: Second).kind
                == CampActivityKind.Guarding, limit: 10);
        session.Inventory.PathTo(itemId: club).ShouldNotBeNull().IsCarriedBy(survivorId: Second).ShouldBeTrue();
    }

    private const string Club = "IT-04";

    private static readonly string[] _others = [Second, Third, Fourth, Fifth, Sixth];

    /// <summary>Goes on until the alarm is over and nobody is a borrower any more.</summary>
    private static void Returned(FoundationSession session)
    {
        Calm(session: session);
        CampHuntTests.Until(session: session, done: () => Listed(session: session).Length == 0, limit: 10);
    }

    private static string[] Listed(FoundationSession session)
    {
        return [.. CampSafetyTests.Root(session: session).Camp.Works.Borrowers];
    }
}

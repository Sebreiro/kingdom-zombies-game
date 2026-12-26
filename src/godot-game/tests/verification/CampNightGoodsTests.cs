using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks what happens at nightfall to the things that a survivor carries for the camp or owes it: they go to the
/// stash first, but nobody waits outside for a stash that it cannot reach or that refuses them (specification 17.9,
/// Night shelter).
/// </summary>
[Trait("Tier", "1")]
public sealed class CampNightGoodsTests
{
    /// <summary>
    /// A survivor with goods goes to the stash first, puts them down and then goes inside. At the stash both happen
    /// in one step.
    /// </summary>
    [Theory]
    [InlineData(11_000, "gatherer")]
    [InlineData(11_000, "worker")]
    [InlineData(-11_000, "unassigned")]
    [InlineData(-2000, "unassigned")]
    public void Nightfall_SurvivorWithGoods_BringsThemToTheStashAndSleeps(int x, string role)
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Second, x: x, role: role);
        _ = Goods(session: session, id: Second);
        int stock = Stock(session: session, definition: Scraps);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        bool there = x == -2000;
        Doing(session: session, id: Second).ShouldBe(expected: there
                ? (CampActivityKind.Sheltering, Main, 1) : (CampActivityKind.Hauling, RunWorld.StashId, 1));
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null,
                limit: there ? 1 : 10);
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBeEmpty();
        Carried(session: session, id: Second, definition: Scraps).ShouldBe(expected: 0);
        Stock(session: session, definition: Scraps).ShouldBe(expected: stock + 2);
    }

    /// <summary>
    /// When a zombie is near the way to the stash, the survivor does not wait outside: it goes into the building it
    /// can reach, with its goods. After dawn, with the way free again, it brings them to the stash. A hungry survivor
    /// without food goes inside too and makes no trip for food.
    /// </summary>
    [Fact]
    public void Nightfall_WayToTheStashIsClosed_SleepsWithTheGoodsAndBringsThemAfterDawn()
    {
        FoundationSession session = Camp();
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        CampReservesTests.Place(session: session, survivorId: Second, x: -6700);
        long goods = Goods(session: session, id: Second);
        int stock = Stock(session: session, definition: Scraps);
        CampReservesTests.Place(session: session, survivorId: Third, x: -6700);
        CampSafetyTests.Threat(session: session, id: "zombie", x: 8000);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 1);
        CampReservesTests.Exhaust(session: session, survivorId: Third, health: 40, stamina: 100);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        for (int step = 0; step < 5; step++)
        {
            Inside(session: session, id: Second).ShouldBe(expected: Barracks);
            Inside(session: session, id: Third).ShouldBe(expected: Barracks);
            CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBe(expected: [goods]);
            CampHuntTests.Stepped(session: session);
        }

        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 1000);
        Leave(session: session, hostile: "zombie");
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        CampHuntTests.Until(session: session, done: () => Stock(session: session, definition: Scraps)
                == stock + 2, limit: 10);
        CampReservesTests.Activity(session: session, survivorId: Second).Cargo.ShouldBeEmpty();
    }

    /// <summary>
    /// A worker that got another job shortly before nightfall brings its hammer to the stash first and then goes
    /// inside. The change is over before the morning.
    /// </summary>
    [Fact]
    public void Nightfall_JobChangeNotDone_OldToolGoesToTheStashFirst()
    {
        FoundationSession session = Changed(x: 11_000);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Doing(session: session, id: Second).kind.ShouldNotBe(expected: CampActivityKind.Sheltering);
        CampRolesTests.Marked(session: session).ShouldBe(expected: [Second]);
        CampHuntTests.Until(session: session, done: () => Inside(session: session, id: Second) is not null,
                limit: 10);
        Hands(session: session, id: Second).ShouldBeEmpty();
        CampRolesTests.Marked(session: session).ShouldBeEmpty();
    }

    /// <summary>
    /// A stash that does not take the goods keeps nobody awake: the survivor beside it goes inside with them. The
    /// same holds for the old tool of a job change after the stash has refused it. The change then stays open.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Night_StashRefusesTheThings_SurvivorSleepsWithThem(bool changing)
    {
        FoundationSession session = changing ? Changed(x: -2000) : Camp();
        long wood = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-27", quantity: 1);
        CampPolicyContext context = CampHuntTests.Context(session: session, night: true) with
        {
            Candidate = Refusing(session: session),
        };
        var activity = new CampActivity(survivorId: Second, kind: changing ? CampActivityKind.Depositing
                : CampActivityKind.Idle, targetId: null, stage: 0, reason: null, cargo: [wood], decidedAt: null);
        CampPolicyOutcome outcome = ShelterDuty.Decide(context: context, survivor: SurvivorsMeleeTests.Survivor(
                session: session, id: Second), activity: activity).ShouldNotBeNull();
        (outcome.Activity.Kind, outcome.Activity.TargetId, outcome.Activity.Stage).ShouldBe(
                expected: (CampActivityKind.Sheltering, Main, 1));
        outcome.Activity.Cargo.ShouldBe(expected: [wood]);
        outcome.Candidate.Camp.People.JobChanges.ShouldBe(expected: changing ? [Second] : []);
    }

    /// <summary>
    /// Starts the camp, makes survivor-02 a worker with a hammer at x, and gives it the job of a gatherer: it still
    /// has the hammer, which it owes the stash.
    /// </summary>
    private static FoundationSession Changed(long x)
    {
        FoundationSession session = Camp();
        CampCrew.Workers(session: session, ids: Second);
        CampReservesTests.Place(session: session, survivorId: Second, x: x);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 1);
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        CampReservesTests.Place(session: session, survivorId: Second, x: x);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: Second, role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Hands(session: session, id: Second).ShouldBe(expected: ["IT-25"]);
        return session;
    }
}

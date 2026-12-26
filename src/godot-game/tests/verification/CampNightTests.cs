using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks who goes into which building at night and that all work ends (specification 17.9, Night shelter).
/// <see cref="CampNightRestTests"/> has the sleep and the way out, <see cref="CampNightGoodsTests"/> the goods.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampNightTests
{
    /// <summary>
    /// Every survivor without a player and without a guard job walks to the main building and is inside, whatever
    /// its job is. On the way it is outside. The survivor of the player stays where it is.
    /// </summary>
    [Fact]
    public void Nightfall_EveryJobButTheGuards_EndsInsideAndThePlayerStaysOutside()
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Second, x: 11_000, role: "gatherer");
        CampReservesTests.Place(session: session, survivorId: Third, x: -11_000, role: "worker");
        CampReservesTests.Place(session: session, survivorId: Fourth, x: 9000, role: "lumberjack");
        CampReservesTests.Place(session: session, survivorId: Fifth, x: 6600, role: "workshop-master");
        CampReservesTests.Place(session: session, survivorId: Sixth, x: -9000, role: "hunter");
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        foreach (string id in _others)
        {
            Doing(session: session, id: id).ShouldBe(expected: (CampActivityKind.Sheltering, Main, 0),
                    customMessage: id);
            Inside(session: session, id: id).ShouldBeNull(customMessage: id);
        }

        Sleep(session: session, ids: _others);
        foreach (string id in _others)
        {
            Doing(session: session, id: id).ShouldBe(expected: (CampActivityKind.Sheltering, Main, 1),
                    customMessage: id);
            Inside(session: session, id: id).ShouldBe(expected: Main, customMessage: id);
        }

        Inside(session: session, id: Owner).ShouldBeNull();
        CampSafetyTests.Position(session: session, id: Owner).ShouldBe(expected: CampSafetyTests.FireX);
    }

    /// <summary>The two warrior jobs are the guards: they never go inside at night.</summary>
    [Fact]
    public void Nightfall_BothWarriorJobs_StayOutside()
    {
        FoundationSession session = Camp();
        CampReservesTests.Place(session: session, survivorId: Second, x: -2000, role: "melee-warrior");
        CampReservesTests.Place(session: session, survivorId: Third, x: -2000, role: "warrior-archer");
        _ = CampCrew.Give(session: session, survivorId: Second, item: "IT-04");
        _ = CampCrew.Give(session: session, survivorId: Third, item: "IT-07");
        _ = CampCrew.Give(session: session, survivorId: Third, item: "IT-02");
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        for (int step = 0; step < 10; step++)
        {
            foreach (string id in (string[])[Second, Third])
            {
                Doing(session: session, id: id).kind.ShouldNotBe(expected: CampActivityKind.Sheltering,
                        customMessage: id);
                Inside(session: session, id: id).ShouldBeNull(customMessage: id);
            }

            CampHuntTests.Stepped(session: session);
        }

        Inside(session: session, id: Fourth).ShouldBe(expected: Main);
    }

    /// <summary>
    /// The building is the nearest one. With a barracks at -6.7 u and the main building at 0, the line between them
    /// is at -3.35 u.
    /// </summary>
    [Fact]
    public void Nightfall_TwoBuildings_TheNearerOneIsTaken()
    {
        FoundationSession session = Camp();
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        foreach ((string id, decimal x) in new[]
                { (Second, -11_000m), (Third, -3400m), (Fourth, -3300m), (Fifth, 8000m), (Sixth, -7000m) })
        {
            CampReservesTests.Place(session: session, survivorId: id, x: x);
        }

        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: _others);
        _others.Select(selector: id => Inside(session: session, id: id)).ShouldBe(expected:
                [Barracks, Barracks, Main, Main, Barracks]);
    }

    /// <summary>
    /// A survivor passes a nearer building when a zombie is within 12 u of the way to it. Here the zombie at -18.5 u is
    /// near the barracks, but not near the survivor and not near its way to the main building.
    /// </summary>
    [Fact]
    public void Nightfall_WayToTheNearerBuildingIsNotSafe_TheOtherOneIsTaken()
    {
        FoundationSession session = Camp();
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        CampReservesTests.Place(session: session, survivorId: Second, x: -3400);
        CampSafetyTests.Threat(session: session, id: "zombie", x: -18_500);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Inside(session: session, id: Second).ShouldBe(expected: Main);
    }

    /// <summary>
    /// A barracks never holds more people than its ten places. The main building takes the rest, also above its own
    /// six places. Nobody stays outside.
    /// </summary>
    [Fact]
    public void Nightfall_MorePeopleThanPlaces_TheMainBuildingTakesTheRest()
    {
        FoundationSession session = Camp();
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        Gathered(session: session, more: 12, x: -6700);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampHuntTests.Until(session: session, done: () => Count(session: session, building: Barracks)
                + Count(session: session, building: Main) == 17, limit: 10);
        for (int step = 0; step < 5; step++)
        {
            (Count(session: session, building: Barracks), Count(session: session, building: Main)).ShouldBe(
                    expected: (10, 7));
            CampHuntTests.Stepped(session: session);
        }
    }

    /// <summary>A survivor on its way to a barracks holds a place there, so nobody takes it who comes first.</summary>
    [Fact]
    public void Nightfall_SurvivorsOnTheWay_HoldTheirPlaces()
    {
        FoundationSession session = Camp();
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        Gathered(session: session, more: 6, x: -11_900);
        CampRecruitTests.Place(session: session, id: "survivor-12", position: -6700);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Doing(session: session, id: "survivor-11").ShouldBe(expected: (CampActivityKind.Sheltering, Barracks, 0));
        Doing(session: session, id: "survivor-12").ShouldBe(expected: (CampActivityKind.Sheltering, Main, 0));
        CampHuntTests.Until(session: session, done: () => Count(session: session, building: Barracks) == 10,
                limit: 10);
        Sleep(session: session, ids: "survivor-12");
        Inside(session: session, id: "survivor-12").ShouldBe(expected: Main);
    }

    /// <summary>During an upgrade the old level stands, so people sleep in it.</summary>
    [Fact]
    public void Nightfall_BarracksInUpgrade_StillTakesPeople()
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        CampRepairTests.Seat(session: session, id: Barracks, tier: 1, last: 1, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Upgrade, tier: 2, paid: 120, total: 60, done: 5), body: CampRepairTests.Body(
                        id: Barracks, x: -6700, completed: true, living: true, health: 300, maximum: 300));
        CampReservesTests.Place(session: session, survivorId: Second, x: -6700);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Inside(session: session, id: Second).ShouldBe(expected: Barracks);
    }

    /// <summary>A frame and a destroyed barracks do not stand, so nobody sleeps there.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Nightfall_BarracksThatDoesNotStand_TakesNobody(bool destroyed)
    {
        FoundationSession session = Camp();
        if (destroyed)
        {
            CampRepairTests.Destroyed(session: session, id: Barracks, lastTier: 1);
        }
        else
        {
            CampRepairTests.Seat(session: session, id: Barracks, tier: 0, last: 0, order: CampOrderTests.OrderJson(
                    kind: SiteOrderKind.Construction, tier: 1, paid: 60, total: 40, done: 39), body:
                    CampRepairTests.Body(id: Barracks, x: -6700, completed: false, living: true, health: 75,
                            maximum: 300));
        }

        CampReservesTests.Place(session: session, survivorId: Second, x: -6700);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: Second);
        Inside(session: session, id: Second).ShouldBe(expected: Main);
    }

    /// <summary>
    /// When no building stands, the survivor waits where it is and does not work: the worker does not go to its paid
    /// frame, and the gatherer does not go to a plant. A run without its main building is lost, so this is its last
    /// state, and no step changes it. The shelter duty would give the same answer again.
    /// </summary>
    [Fact]
    public void Nightfall_NoBuildingStands_EverybodyWaitsWithoutWork()
    {
        FoundationSession session = Camp();
        CampCrew.Workers(session: session, ids: Second);
        CampReservesTests.Place(session: session, survivorId: Third, x: 5000, role: "gatherer");
        Frame(session: session);
        CampRepairTests.Destroyed(session: session, id: RunCampSites.MainId, lastTier: 1);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        RunPublication lost = CampSafetyTests.Root(session: session);
        (lost.Camp.Clock.Night, lost.Campaign.Ended, lost.Campaign.Outcome.MainDestroyed).ShouldBe(
                expected: (true, true, true));
        CampPolicyContext context = CampHuntTests.Context(session: session, night: true);
        foreach (string id in (string[])[Second, Third])
        {
            Doing(session: session, id: id).ShouldBe(expected: (CampActivityKind.Idle, null, 0), customMessage: id);
            CampSafetyTests.Intent(session: session, id: id).ShouldBe(expected: 0, customMessage: id);
            Inside(session: session, id: id).ShouldBeNull(customMessage: id);
            CampPolicyOutcome waiting = ShelterDuty.Decide(context: context, survivor: SurvivorsMeleeTests.Survivor(
                    session: session, id: id), activity: CampReservesTests.Activity(session: session,
                            survivorId: id)).ShouldNotBeNull(customMessage: id);
            (waiting.Activity.Kind, waiting.TargetX).ShouldBe(expected: (CampActivityKind.Idle, null),
                    customMessage: id);
        }

        session.Step(elapsedMilliseconds: 10_000);
        CampSafetyTests.Root(session: session).ShouldBeSameAs(expected: lost);
        CampWorkerTests.Order(session: session, id: Barracks).WorkDone.ShouldBe(expected: 0);
    }

    /// <summary>
    /// When a zombie is near the only way to shelter, the survivor stays where it is, and it goes inside as soon as the
    /// way is safe.
    /// </summary>
    [Fact]
    public void Night_NoWayToShelterIsSafe_WaitsUntilTheZombieIsGone()
    {
        FoundationSession session = Asleep();
        CampReservesTests.Place(session: session, survivorId: Second, x: 11_000, role: "gatherer");
        CampSafetyTests.Threat(session: session, id: "zombie", x: -1500);
        for (int step = 0; step < 6; step++)
        {
            CampHuntTests.Stepped(session: session);
            CampSafetyTests.Intent(session: session, id: Second).ShouldBe(expected: 0);
            CampSafetyTests.Position(session: session, id: Second).ShouldBe(expected: 11_000);
            Inside(session: session, id: Second).ShouldBeNull();
        }

        Leave(session: session, hostile: "zombie");
        Sleep(session: session, ids: Second);
        Inside(session: session, id: Second).ShouldBe(expected: Main);
    }

    /// <summary>
    /// A worker that builds inside the borders stops at nightfall and goes to sleep. The frame keeps the work done,
    /// and after dawn the worker goes on with it.
    /// </summary>
    [Fact]
    public void Nightfall_WorkerAtAPaidFrame_SleepsAndGoesOnAfterDawn()
    {
        FoundationSession session = Camp();
        CampCrew.Workers(session: session, ids: Second);
        Frame(session: session);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk - 10_000);
        CampHuntTests.Until(session: session, done: () => CampWorkerTests.Order(session: session, id: Barracks)
                .WorkDone > 0, limit: 8);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        decimal done = CampWorkerTests.Order(session: session, id: Barracks).WorkDone;
        Sleep(session: session, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 1000);
        CampWorkerTests.Order(session: session, id: Barracks).WorkDone.ShouldBe(expected: done);
        CampWorkerTests.Order(session: session, id: Barracks).Contributors.ShouldBeEmpty();
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        CampHuntTests.Until(session: session, done: () => CampWorkerTests.Order(session: session, id: Barracks)
                .WorkDone > done, limit: 10);
    }

    /// <summary>
    /// The end of work at nightfall releases what the survivor had reserved, so no pile stays claimed until dawn.
    /// </summary>
    [Fact]
    public void Nightfall_HaulerWithAReservedPile_ReleasesIt()
    {
        FoundationSession session = Camp();
        _ = CampRolesTests.HaulingTrip(session: session, id: Second, role: "unassigned");
        CampSafetyTests.Root(session: session).Camp.People.Reservations.Length.ShouldBe(expected: 1);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampSafetyTests.Root(session: session).Camp.People.Reservations.ShouldBeEmpty();
        Doing(session: session, id: Second).kind.ShouldBe(expected: CampActivityKind.Sheltering);
    }

    /// <summary>A step of no length at night decides like every other step, so no job starts work in it.</summary>
    [Fact]
    public void Night_StepOfNoLength_StartsNoWork()
    {
        FoundationSession session = Asleep();
        CampReservesTests.Place(session: session, survivorId: Second, x: 9000, role: "gatherer");
        session.Step(elapsedMilliseconds: 0);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Sheltering, Main, 0));
    }

    /// <summary>A recruit that is bought at night goes inside like everybody else.</summary>
    [Fact]
    public void Night_NewRecruit_GoesInside()
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        CampRecruitTests.Recruit(session: session, sequence: 1).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Sleep(session: session, ids: "survivor-07");
        Inside(session: session, id: "survivor-07").ShouldBe(expected: Main);
    }

    private static readonly string[] _others = [Second, Third, Fourth, Fifth, Sixth];

    /// <summary>
    /// Puts the five survivors without a player and some more to one place. The new ones are survivor-07 and on, and
    /// nobody has a job.
    /// </summary>
    private static void Gathered(FoundationSession session, int more, long x)
    {
        foreach (string id in _others)
        {
            CampReservesTests.Place(session: session, survivorId: id, x: x);
        }

        CampRecruitTests.Grow(session: session, count: more, role: "unassigned");
        session.Population.Survivors.Count(predicate: (RunSurvivor row) => row.PositionSubunits == x)
                .ShouldBe(expected: 5 + more);
    }

    private static int Count(FoundationSession session, string building)
    {
        return CampShelter.Inside(population: session.Population, buildingId: building);
    }

    /// <summary>Pays for a barracks of level 1: a frame with 40 worker-seconds of work and no work done.</summary>
    private static void Frame(FoundationSession session)
    {
        CampRepairTests.Seat(session: session, id: Barracks, tier: 0, last: 0, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Construction, tier: 1, paid: 60, total: 40, done: 0), body: CampRepairTests.Body(
                        id: Barracks, x: -6700, completed: false, living: true, health: 75, maximum: 300));
    }
}

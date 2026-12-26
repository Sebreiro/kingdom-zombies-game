using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the morning with a zombie at a building (specification 17.9, Inside a building): nobody steps out beside it.
/// The sleepers stay inside until it is gone. The bell, a guard job, a player and the fall of the building bring them
/// out at once. The zombies of these tests stand still and do not strike, so only the danger decides.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampDawnTests
{
    /// <summary>
    /// Two zombies stand at the main building in the morning. Everybody stays inside, also when the first one has left.
    /// In the next step after the last one has left or is dead, everybody is outside, and the gatherer starts its day.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Dawn_ZombiesAtTheMainBuilding_EverybodyComesOutAfterTheLastOne(bool dies)
    {
        FoundationSession session = Resting();
        CampReservesTests.Place(session: session, survivorId: Second, x: CampSafetyTests.FireX, role: "gatherer");
        Sleep(session: session, ids: Second);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 1000);
        CampSafetyTests.Threat(session: session, id: "first", x: 3000);
        CampSafetyTests.Threat(session: session, id: "last", x: CampSafetyTests.FireX + 500, health: 1);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        Stay(session: session, seconds: 3, ids: _others);
        Row(session: session, id: Main).Inside.ShouldBe(expected: 5);
        Leave(session: session, hostile: "first");
        Stay(session: session, seconds: 3, ids: _others);
        if (dies)
        {
            DamageHit hit = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1).Hits.Single();
            (hit.TargetId, hit.Lethal).ShouldBe(expected: ("last", true));
        }
        else
        {
            Leave(session: session, hostile: "last");
        }

        CampHuntTests.Stepped(session: session);
        Outside(session: session, ids: _others);
        Row(session: session, id: Main).Inside.ShouldBe(expected: 0);
        CampHuntTests.Until(session: session, done: () => Doing(session: session, id: Second).kind
                is CampActivityKind.Gathering or CampActivityKind.Foraging, limit: 90);
    }

    /// <summary>
    /// The danger range of the camp decides, 12 u with its end, on both sides of the place where the sleepers come out.
    /// </summary>
    [Theory]
    [InlineData(12_000, true)]
    [InlineData(12_001, false)]
    [InlineData(-12_000, true)]
    [InlineData(-12_001, false)]
    public void Dawn_ZombieAtTheEndOfTheDangerRange_HoldsTheSleepers(int distance, bool held)
    {
        FoundationSession session = Morning(zombie: CampSafetyTests.FireX + distance);
        foreach (string id in _others)
        {
            Inside(session: session, id: id).ShouldBe(expected: held ? Main : null, customMessage: id);
        }
    }

    /// <summary>
    /// A hungry sleeper with food does not eat while a zombie keeps it inside. It eats when it is outside.
    /// </summary>
    [Fact]
    public void Dawn_HungrySleeperBehindTheDoor_EatsWhenItIsOutside()
    {
        FoundationSession session = Resting();
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-10", quantity: 2);
        _ = Morning(zombie: -1500, session: session);
        CampReservesTests.Exhaust(session: session, survivorId: Second, health: 40, stamina: 100);
        Stay(session: session, seconds: 5, ids: _others);
        Carried(session: session, id: Second, definition: "IT-10").ShouldBe(expected: 2);
        Leave(session: session, hostile: "zombie");
        CampHuntTests.Until(session: session, done: () => Carried(session: session, id: Second, definition: "IT-10")
                < 2, limit: 10);
    }

    /// <summary>
    /// The bell brings the held sleepers out at once, and they fight. After the alarm it is day, so nobody goes back
    /// inside, also not when the next zombie comes.
    /// </summary>
    [Fact]
    public void Bell_WhileSleepersAreHeld_TheyDefendAndDoNotGoBackInside()
    {
        FoundationSession session = Morning(zombie: -1500);
        Stay(session: session, seconds: 2, ids: _others);
        Alarm(session: session);
        CampHuntTests.Stepped(session: session);
        Outside(session: session, ids: _others);
        foreach (string id in _others)
        {
            Doing(session: session, id: id).kind.ShouldBe(expected: CampActivityKind.Defending, customMessage: id);
        }

        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Root(session: session).World.Hostiles
                .IsEmpty, limit: 15);
        for (int second = 0; Alarmed(session: session); second++)
        {
            second.ShouldBeLessThan(expected: 25);
            CampHuntTests.Stepped(session: session);
            Outside(session: session, ids: _others);
        }

        CampSafetyTests.Threat(session: session, id: "next", x: 2000);
        for (int second = 0; second < 5; second++)
        {
            CampHuntTests.Stepped(session: session);
            Outside(session: session, ids: _others);
        }
    }

    /// <summary>
    /// The last portal falls before the dawn, so no zombie has a way home, and one stays at the main building. The
    /// sleepers wait inside until it is gone or a player rings the bell. A survivor that fought at the portal is
    /// not inside.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Dawn_NoPortalIsLeftAndTheZombieStays_SleepersWaitForItsEndOrTheBell(bool bell)
    {
        FoundationSession session = CampOrderTests.Authored(contactX: RunPopulation.StartingPosition,
                destroyedPortals: CampVictoryTests.Five);
        CampSafetyTests.AtFire(session: session);
        CampReservesTests.Place(session: session, survivorId: Owner, x: CampSafetyTests.FireX);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn - 2000);
        CampSafetyTests.Threat(session: session, id: "zombie", x: -1500);
        CampVictoryTests.Destroy(session: session, id: Third);
        CampSafetyTests.Root(session: session).Campaign.Outcome.VictoryAt.ShouldBe(expected: Dawn - 2000);
        CampSafetyTests.StepTo(session: session, elapsed: Dawn);
        string[] held = [Second, Fourth, Fifth, Sixth];
        Stay(session: session, seconds: 5, ids: held);
        if (bell)
        {
            Alarm(session: session);
        }
        else
        {
            Leave(session: session, hostile: "zombie");
        }

        CampHuntTests.Stepped(session: session);
        Outside(session: session, ids: held);
    }

    /// <summary>
    /// Only the building with the zombie near its sleepers keeps them. Two sleep in the barracks, 4.7 u left of the
    /// others in the main building. The people of the other building come out at dawn.
    /// </summary>
    [Theory]
    [InlineData(9000, Main)]
    [InlineData(-15_000, Barracks)]
    public void Dawn_ZombieAtOneBuilding_TheOtherOneLetsItsPeopleOut(int zombie, string threatened)
    {
        FoundationSession session = Morning(zombie: zombie, session: Shared());
        string[] first = [Second, Third];
        string[] rest = [Fourth, Fifth, Sixth];
        bool main = threatened is Main;
        for (int second = 0; second < 3; second++)
        {
            foreach (string id in main ? rest : first)
            {
                Inside(session: session, id: id).ShouldBe(expected: threatened, customMessage: id);
            }

            Outside(session: session, ids: main ? first : rest);
            CampHuntTests.Stepped(session: session);
        }

        Row(session: session, id: threatened).Inside.ShouldBe(expected: main ? 3 : 2);
    }

    /// <summary>
    /// The only workers sleep in the barracks, and a zombie is near them and far from the main building. The way from
    /// there to the wall on the other side is clear, but the order says that danger stops it. When the zombie is gone,
    /// the order waits for its workers again.
    /// </summary>
    [Fact]
    public void Dawn_EveryWorkerIsHeld_TheOrderNamesTheDanger()
    {
        const string Wall = "right.wall.1";
        FoundationSession session = Shared();
        CampCrew.Workers(session: session, ids: [Second, Third]);
        CampSafetyTests.Seed(session: session, edit: root => CampWorkerTests.SeedFrame(root: root, id: Wall));
        _ = Morning(zombie: -15_000, session: session);
        foreach (string id in (string[])[Second, Third])
        {
            Inside(session: session, id: id).ShouldBe(expected: Barracks, customMessage: id);
        }

        CampWorkerTests.Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 0, "Danger"));
        Leave(session: session, hostile: "zombie");
        CampHuntTests.Stepped(session: session);
        Outside(session: session, ids: [Second, Third]);
        CampWorkerTests.Site(session: session, id: Wall).ShouldBe(expected: ("Construction", 0, "Worker"));
    }

    /// <summary>
    /// The barracks falls by day while a zombie is near both buildings. Its sleepers are outside at once and unharmed,
    /// and they do not go into the main building, because it is day. The sleepers there stay.
    /// </summary>
    [Fact]
    public void Day_BarracksFallsWhileSleepersAreHeld_TheyAreOutsideAndStayThere()
    {
        FoundationSession session = Morning(zombie: -12_000, session: Shared());
        Inside(session: session, id: Second).ShouldBe(expected: Barracks);
        Fall(session: session, id: Barracks);
        for (int second = 0; second < 3; second++)
        {
            Outside(session: session, ids: [Second, Third]);
            foreach (string id in (string[])[Fourth, Fifth, Sixth])
            {
                Inside(session: session, id: id).ShouldBe(expected: Main, customMessage: id);
            }

            CampHuntTests.Stepped(session: session);
        }

        foreach (string id in (string[])[Second, Third])
        {
            SurvivorsMeleeTests.Survivor(session: session, id: id).Health.ShouldBe(expected: 100, customMessage: id);
        }
    }

    /// <summary>
    /// A held lumberjack and a held workshop master start their day later, and nothing of their work is lost. Until
    /// then the panels of both buildings say that a zombie is near.
    /// </summary>
    [Fact]
    public void Dawn_HeldLumberjackAndMaster_StartTheirWorkLater()
    {
        FoundationSession session = Yard();
        CampRepairTests.Completed(session: session, id: Main, tier: 1);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        CampReservesTests.Place(session: session, survivorId: Third, x: CampSafetyTests.FireX,
                role: "workshop-master");
        Sleep(session: session, ids: [Second, Third]);
        _ = Morning(zombie: -1500, session: session);
        Stay(session: session, seconds: 3, ids: _others);
        foreach (string id in (string[])[Sawmill, Workshop])
        {
            WorksRow row = Row(session: session, id: id);
            (row.Working, row.Waiting).ShouldBe(expected: (false, WorksWaiting.Danger), customMessage: id);
        }

        Leave(session: session, hostile: "zombie");
        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Same(left: Inside(session: session,
                id: Second), right: Sawmill) && Doing(session: session, id: Third).kind == CampActivityKind.Crafting,
                limit: 30);
        foreach (string id in (string[])[Sawmill, Workshop])
        {
            Row(session: session, id: id).Waiting.ShouldBeNull(customMessage: id);
        }
    }

    /// <summary>
    /// A held sleeper that gets another job without a weapon stays inside and has the new job when it comes out. One
    /// that gets a guard job is outside with the job change. The zombie is so far away that the new guard does not
    /// reach it in these two seconds.
    /// </summary>
    [Fact]
    public void Day_JobChangeOfAHeldSleeper_OnlyANewGuardGetsUp()
    {
        FoundationSession session = Morning(zombie: 9900);
        _ = CampRecruitTests.Fund(session: session, amount: 23);
        CampRoleChangeTests.Role(session: session, sequence: 1, survivor: Second, role: "gatherer", price: 8)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampRoleChangeTests.Role(session: session, sequence: 2, survivor: Third, role: "melee-warrior", price: 15)
                .ShouldBe(expected: (CampActionStatus.Accepted, false));
        Inside(session: session, id: Third).ShouldBeNull();
        string[] held = [Second, Fourth, Fifth, Sixth];
        for (int second = 0; second < 2; second++)
        {
            Stay(session: session, seconds: 1, ids: held);
            Outside(session: session, ids: Third);
        }

        Leave(session: session, hostile: "zombie");
        CampHuntTests.Stepped(session: session);
        Outside(session: session, ids: held);
        SurvivorsMeleeTests.Survivor(session: session, id: Second).Role.ShouldBe(expected: "gatherer");
        CampHuntTests.Until(session: session, done: () => Doing(session: session, id: Second).kind
                is CampActivityKind.Gathering or CampActivityKind.Foraging, limit: 90);
    }

    /// <summary>
    /// A guest joins while the sleepers are held and takes one of them. That one is outside at once. The world that
    /// both players get has the others in the list of the people and in the number of the main building, but not as
    /// figures. When the guest leaves, its survivor stays outside, because it is day.
    /// </summary>
    [Fact]
    public void Day_GuestTakesAHeldSleeper_TheOthersStayInsideForBothPlayers()
    {
        FoundationSession session = Morning(zombie: -1500);
        _ = SurvivorsDeathTests.Join(session: session);
        string taken = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        string[] held = [.. _others.Where(predicate: id => !CampSafetyTests.Same(left: id, right: taken))];
        held.Length.ShouldBe(expected: 4);
        Inside(session: session, id: taken).ShouldBeNull();
        Stay(session: session, seconds: 2, ids: held);
        string[] figures = [.. Public(session: session, list: "Actors").Select(selector: Id)];
        figures.Contains(value: taken, comparer: StringComparer.Ordinal).ShouldBeTrue();
        figures.Intersect(second: held, comparer: StringComparer.Ordinal).ShouldBeEmpty();
        Public(session: session, list: "People").Where(predicate: row => held.Contains(value: Id(row: row),
                comparer: StringComparer.Ordinal)).Count(predicate: row => CampSafetyTests.Same(left: row
                        .GetProperty(propertyName: "Activity").GetString(), right: "Sheltering")).ShouldBe(expected: 4);
        Public(session: session, list: "Works").Single(predicate: row => CampSafetyTests.Same(left: Id(row: row),
                right: Main)).GetProperty(propertyName: "Inside").GetInt32().ShouldBe(expected: 4);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        for (int second = 0; second < 3; second++)
        {
            Stay(session: session, seconds: 1, ids: held);
            Outside(session: session, ids: taken);
        }
    }

    /// <summary>
    /// A run saved while the sleepers are held is a valid document. The restored run keeps them inside, makes the same
    /// steps and lets them out in the same one.
    /// </summary>
    [Fact]
    public void RoundTrip_HeldSleepers_GivesTheSameDocumentAndSteps()
    {
        FoundationSession saved = Morning(zombie: -1500);
        Stay(session: saved, seconds: 2, ids: _others);
        byte[] captured = saved.CaptureRunSnapshot();
        FoundationSession loaded = Yard();
        loaded.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        loaded.CaptureRunSnapshot().ShouldBe(expected: captured);
        CampCoherenceTests.LockStep(first: saved, second: loaded, steps: Enumerable.Repeat(element: 1000L, count: 5));
        Stay(session: loaded, seconds: 0, ids: _others);
        Leave(session: saved, hostile: "zombie");
        Leave(session: loaded, hostile: "zombie");
        CampCoherenceTests.LockStep(first: saved, second: loaded, steps: Enumerable.Repeat(element: 1000L, count: 1));
        Outside(session: loaded, ids: _others);
        CampCoherenceTests.LockStep(first: saved, second: loaded, steps: Enumerable.Repeat(element: 1000L,
                count: 20));
    }

    private static readonly string[] _others = [Second, Third, Fourth, Fifth, Sixth];

    /// <summary>Starts the first night: everybody but the player sleeps in the main building.</summary>
    private static FoundationSession Resting()
    {
        FoundationSession session = Yard();
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: _others);
        return session;
    }

    /// <summary>
    /// Goes to the first moment of day 2, with a zombie at this place since the last second of the night. Without a
    /// session it is the one of <see cref="Resting"/>.
    /// </summary>
    private static FoundationSession Morning(decimal zombie, FoundationSession? session = null)
    {
        FoundationSession night = session ?? Resting();
        CampSafetyTests.StepTo(session: night, elapsed: Dawn - 1000);
        CampSafetyTests.Threat(session: night, id: "zombie", x: zombie);
        CampSafetyTests.StepTo(session: night, elapsed: Dawn);
        CampSafetyTests.Root(session: night).Camp.Clock.Night.ShouldBeFalse();
        return night;
    }

    /// <summary>
    /// Starts the first night with a barracks: survivor-02 and survivor-03 sleep in it, the others in the main
    /// building.
    /// </summary>
    private static FoundationSession Shared()
    {
        FoundationSession session = Yard();
        CampRepairTests.Completed(session: session, id: Main, tier: 1);
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: Barracks);
        foreach (string id in (string[])[Second, Third])
        {
            CampReservesTests.Place(session: session, survivorId: id, x: -6700);
        }

        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        Sleep(session: session, ids: _others);
        Row(session: session, id: Barracks).Inside.ShouldBe(expected: 2);
        Row(session: session, id: Main).Inside.ShouldBe(expected: 3);
        return session;
    }

    /// <summary>Expects now and after each of these seconds that the survivors are held in the main building.</summary>
    private static void Stay(FoundationSession session, int seconds, params string[] ids)
    {
        for (int second = 0; second <= seconds; second++)
        {
            if (second > 0)
            {
                CampHuntTests.Stepped(session: session);
            }

            foreach (string id in ids)
            {
                (Inside(session: session, id: id), Doing(session: session, id: id)).ShouldBe(expected: (Main,
                        (CampActivityKind.Sheltering, Main, 1)), customMessage: id);
            }
        }
    }

    /// <summary>Expects that the survivors are in no building.</summary>
    private static void Outside(FoundationSession session, params string[] ids)
    {
        foreach (string id in ids)
        {
            Inside(session: session, id: id).ShouldBeNull(customMessage: id);
        }
    }

    /// <summary>Lists the rows of one collection of the world that every player gets.</summary>
    private static JsonElement[] Public(FoundationSession session, string list)
    {
        return [.. session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: list).EnumerateArray()];
    }

    private static string Id(JsonElement row)
    {
        return row.GetProperty(propertyName: "Id").GetString().ShouldNotBeNull();
    }
}

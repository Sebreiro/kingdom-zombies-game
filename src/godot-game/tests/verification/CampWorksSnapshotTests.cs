using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the works section of a saved run (specification 11.2 and 17.9): nothing of it is lost, a restored run goes on
/// like the saved one. A document that the game cannot write is in <see cref="CampWorksRefusalTests"/>, and one
/// that only disagrees with a changed configuration in <see cref="CampWorksHealingTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorksSnapshotTests
{
    /// <summary>
    /// A working day with wood in the sawmill, a full bench, a search and people inside comes back as the same
    /// document, and the restored run makes the same steps.
    /// </summary>
    [Fact]
    public void RoundTrip_WorkingDay_GivesTheSameDocumentAndSteps()
    {
        FoundationSession saved = Busy();
        FoundationSession loaded = Reloaded(session: saved);
        Stored(session: loaded).ShouldBe(expected: (7, 10_000));
        Bench(session: loaded).Queue.ShouldBe(expected: [Hammer, Axe]);
        (Bench(session: loaded).Wood, Bench(session: loaded).Work).ShouldBe(expected: (9, 25_000));
        Works(session: loaded).QueueMoves.ShouldBe(expected: 4);
        Finished(session: loaded).ShouldBe(expected: [(Arrows, 10), (Club, 1)]);
        Trip(session: loaded, id: Fourth).ShouldNotBeNull().WorkMilliseconds.ShouldBe(expected: 5000);
        Works(session: loaded).ForageDraws.ShouldBe(expected: 7);
        Works(session: loaded).ForageSeed.ShouldBe(expected: Works(session: saved).ForageSeed);
        Inside(session: loaded, id: Second).ShouldBe(expected: Sawmill);
        CampCoherenceTests.LockStep(first: saved, second: loaded, steps: Enumerable.Repeat(element: 1000L,
                count: 40));
        Finished(session: loaded).Length.ShouldBe(expected: 3);
        Works(session: loaded).QueueMoves.ShouldBe(expected: 5);
        Works(session: loaded).ForageDraws.ShouldBeGreaterThan(expected: 7);
    }

    /// <summary>
    /// An alarm with borrowed weapons comes back as the same document. It ends at the same moment in both runs, and
    /// the borrowed weapons go back.
    /// </summary>
    [Fact]
    public void RoundTrip_Alarm_EndsAtTheSameMoment()
    {
        FoundationSession saved = Yard();
        Alarm(session: saved);
        CampHuntTests.Until(session: saved, done: () => !Works(session: saved).Borrowers.IsEmpty, limit: 10);
        FoundationSession loaded = Reloaded(session: saved);
        Works(session: loaded).Alarm.ShouldBe(expected: Works(session: saved).Alarm);
        Works(session: loaded).Borrowers.ShouldBe(expected: Works(session: saved).Borrowers);
        CampCoherenceTests.LockStep(first: saved, second: loaded, steps: Enumerable.Repeat(element: 1000L,
                count: 45));
        Alarmed(session: loaded).ShouldBeFalse();
        Works(session: loaded).Borrowers.ShouldBeEmpty();
    }

    /// <summary>
    /// The host remembers for some seconds that a survivor found no room, so that it does not try on every step. The
    /// memory is not saved. A restored run decides the same as the one that still remembers, while the survivor is
    /// stuck, after a bag comes into the stash and into the night.
    /// </summary>
    [Theory]
    [InlineData("lumberjack")]
    [InlineData("workshop-master")]
    public void Restore_WithAStuckSurvivor_TakesTheSameDecisions(string role)
    {
        FoundationSession saved = Stuck(role: role, id: out string bare);
        int stage = role is "lumberjack" ? SawDuty.NoRoomStage : CraftDuty.NoRoomStage;
        Go(session: saved, seconds: 5);
        Doing(session: saved, id: bare).stage.ShouldBe(expected: stage);
        FoundationSession loaded = Reloaded(session: saved);
        CampCoherenceTests.LockStep(first: saved, second: loaded, steps: Enumerable.Repeat(element: 250L,
                count: 30));
        Doing(session: loaded, id: bare).stage.ShouldBe(expected: stage);
        CampRolesTests.Stock(session: saved, definition: Bag, quantity: 1);
        CampRolesTests.Stock(session: loaded, definition: Bag, quantity: 1);
        CampCoherenceTests.LockStep(first: saved, second: loaded, steps: Enumerable.Repeat(element: 1000L,
                count: 40));
    }

    /// <summary>
    /// A camp by day where every part of the works section but the alarm holds something: a lumberjack inside the
    /// sawmill with 7 wood, a master with a hammer in work and two finished products, and a gatherer that searches.
    /// </summary>
    internal static FoundationSession Busy()
    {
        FoundationSession session = Sawing(tier: 1, ids: Second);
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        CampReservesTests.Place(session: session, survivorId: Third, x: 6000, role: "workshop-master");
        CampReservesTests.Place(session: session, survivorId: Fourth, x: 20_000, role: "gatherer");
        CampHuntTests.Stepped(session: session);
        Searching(session: session, work: 5000, draws: 7, ids: Fourth);
        Store(session: session, wood: 7, work: 10_000);
        Put(session: session, wood: 9, queue: [Hammer, Axe], work: 25_000, products: [(Arrows, 10), (Club, 1)]);
        Moved(session: session, moves: 4);
        return session;
    }

    private const string Bag = "IT-23";

    /// <summary>A survivor in the evening that has no pocket for the goods at its place of work.</summary>
    private static FoundationSession Stuck(string role, out string id)
    {
        FoundationSession session = Yard();
        bool saws = role is "lumberjack";
        _ = CampCrew.Building(session: session, kind: saws ? SiteKind.Sawmill : SiteKind.Workshop);
        id = Bare(session: session, role: role);
        if (saws)
        {
            _ = CampCrew.Give(session: session, survivorId: id, item: Axe);
        }

        CampReservesTests.Place(session: session, survivorId: id, x: saws ? 13_000 : 6000);
        CampSafetyTests.StepTo(session: session, elapsed: Evening);
        if (saws)
        {
            Store(session: session, wood: 9);
        }
        else
        {
            Put(session: session, wood: 0, queue: [], work: 0, products: [(Arrows, 10)]);
        }

        return session;
    }

    /// <summary>Restores the capture of the run into a new session and expects the same document from it.</summary>
    private static FoundationSession Reloaded(FoundationSession session)
    {
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession loaded = Yard();
        loaded.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        loaded.CaptureRunSnapshot().ShouldBe(expected: captured);
        return loaded;
    }
}

using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the side that people at work look to (<see cref="WorkFacing"/>): one that is in reach of its work from the
/// first moment turns toward it and does not work with its back to it.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampFacingTests
{
    /// <summary>
    /// A builder, a repairer and a clearer that stand in reach with their back to the work turn toward it in the first
    /// step, from both sides, and do not move for it.
    /// </summary>
    [Theory]
    [InlineData("Building", -2000, 1)]
    [InlineData("Building", 2000, -1)]
    [InlineData("Repairing", -2000, 1)]
    [InlineData("Repairing", 2000, -1)]
    [InlineData("Clearing", -2000, 1)]
    [InlineData("Clearing", 2000, -1)]
    public void Worker_InReachAtTheStart_FacesItsWork(string work, long offset, int side)
    {
        FoundationSession session = CampSafetyTests.Camp();
        bool clearing = CampSafetyTests.Same(left: work, right: "Clearing");
        (string target, long x) = clearing ? (CampWorkerTests.RightClearing, 50_000L)
                : (CampWorkerTests.RightWall, 25_000L);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            if (clearing)
            {
                CampSafetyTests.Clearing(root: root, id: target)["Order"] = CampWorkerTests.ClearingOrder(ordinal: 1);
            }
            else if (CampSafetyTests.Same(left: work, right: "Repairing"))
            {
                CampWorkerTests.SeedRepair(root: root, id: target, health: 100);
            }
            else
            {
                CampWorkerTests.SeedFrame(root: root, id: target);
            }

            CampCrew.Hire(root: root, ids: Second);
        });
        CampReservesTests.Place(session: session, survivorId: Second, x: x + offset);
        Face(session: session, id: Second, side: -side);
        session.Step(elapsedMilliseconds: 1000);
        CampActivity activity = CampSafetyTests.Activity(session: session, id: Second);
        (activity.Kind.ToString(), activity.TargetId, activity.Stage).ShouldBe(expected: (work, target, 1));
        Faced(session: session, id: Second).ShouldBe(expected: side);
        CampSafetyTests.Position(session: session, id: Second).ShouldBe(expected: x + offset);
        Face(session: session, id: Second, side: -side);
        session.Step(elapsedMilliseconds: 1000);
        Faced(session: session, id: Second).ShouldBe(expected: side, customMessage: "also in the middle of the work");
    }

    /// <summary>A worker that stands exactly at the middle of its work keeps the side that it has.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Worker_OnTheTarget_KeepsItsSide(int side)
    {
        FoundationSession session = Framed(x: 25_000, side: side);
        session.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Activity(session: session, id: Second).Kind.ShouldBe(expected: CampActivityKind.Building);
        Faced(session: session, id: Second).ShouldBe(expected: side);
    }

    /// <summary>A gatherer in reach of its bush turns toward it.</summary>
    [Fact]
    public void Gatherer_InReachAtTheStart_FacesTheBush()
    {
        FoundationSession session = Yard();
        session.Step(elapsedMilliseconds: 0);
        CampGatherTests.Stocks(session: session, edits: CampGatherTests.Only(plantId: "right.berry.1", stock: 3));
        CampReservesTests.Place(session: session, survivorId: Second, x: 12_000, role: "gatherer");
        Face(session: session, id: Second, side: 1);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Gathering, "right.berry.1", 1));
        Faced(session: session, id: Second).ShouldBe(expected: -1);
    }

    /// <summary>A gatherer that searches the ground beside its spot turns toward the spot.</summary>
    [Fact]
    public void Forager_BesideItsSpot_FacesTheSpot()
    {
        FoundationSession session = Barren(x: 30_000, ids: Second);
        Searching(session: session, work: 1000, draws: 0, ids: Second);
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Survivor(root: root, id: Second)
                ["Position"] = 31_000);
        Face(session: session, id: Second, side: 1);
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Foraging, null, 1));
        Faced(session: session, id: Second).ShouldBe(expected: -1);
    }

    /// <summary>A workshop master in reach of its bench turns toward it.</summary>
    [Fact]
    public void Master_InReachAtTheStart_FacesTheBench()
    {
        FoundationSession session = Crafting();
        long bench = CampOrderTests.Structure(session: session, id: Workshop).X;
        foreach (int side in (int[])[1, -1])
        {
            CampReservesTests.Place(session: session, survivorId: Second, x: bench - side * 1000,
                    role: "workshop-master");
            Face(session: session, id: Second, side: -side);
            CampHuntTests.Stepped(session: session);
            Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Crafting, Workshop,
                    CraftDuty.BenchStage));
            Faced(session: session, id: Second).ShouldBe(expected: side);
        }
    }

    /// <summary>
    /// A guard at its post looks where it looked: the post is no work. Its decision there has no target, so the rule
    /// is also asked with its record and a target behind it.
    /// </summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void Guard_AtItsPost_KeepsItsSide(int side)
    {
        FoundationSession session = Yard();
        CampReservesTests.Place(session: session, survivorId: Second, x: CampRolesTests.RightRefuge);
        Guard(session: session, id: Second);
        Face(session: session, id: Second, side: side);
        CampHuntTests.Stepped(session: session);
        CampSafetyTests.Activity(session: session, id: Second).Kind.ShouldBe(expected: CampActivityKind.Guarding);
        CampSafetyTests.Position(session: session, id: Second).ShouldBe(expected: CampRolesTests.RightRefuge);
        Faced(session: session, id: Second).ShouldBe(expected: side);
        RunPublication root = CampSafetyTests.Root(session: session);
        CampBundle bundle = RunCampPolicy.Of(root: root);
        WorkFacing.Turned(bundle: bundle, survivor: CampSafetyTests.Find(root: root, id: Second),
                activity: CampSafetyTests.Activity(session: session, id: Second),
                targetX: CampRolesTests.RightRefuge - side * 1000).ShouldBeSameAs(expected: bundle);
    }

    /// <summary>
    /// The policy of the camp skips a survivor under the control of a player, so an old record of work does not turn
    /// it. Another worker at the same place turns in the same step.
    /// </summary>
    [Fact]
    public void Controlled_WithAWorkRecord_IsSkippedByTheCamp()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampWorkerTests.SeedFrame(root: root, id: CampWorkerTests.RightWall);
            CampOrderTests.Work(root: root, survivor: CampSafetyTests.Owner, position: 23_000,
                    target: CampWorkerTests.RightWall);
            CampOrderTests.Work(root: root, survivor: Second, position: 23_000, target: CampWorkerTests.RightWall);
        });
        Face(session: session, id: CampSafetyTests.Owner, side: -1);
        Face(session: session, id: Second, side: -1);
        session.Step(elapsedMilliseconds: 1000);
        Faced(session: session, id: CampSafetyTests.Owner).ShouldBe(expected: -1);
        Faced(session: session, id: Second).ShouldBe(expected: 1);
    }

    /// <summary>
    /// Only a record of work turns: a fight, a flight, a guard, a sleeper, a call of the bell, a meal, a wait, a walk
    /// home and the stance of a hunter keep the side, and the same bundle comes back.
    /// </summary>
    [Fact]
    public void OtherRecords_AreNeverTurned()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampBundle bundle = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        RunSurvivor survivor = bundle.Population.Survivors.Single(predicate: row => CampSafetyTests.Same(
                left: row.Id, right: Second));
        long behind = (long)RunCampSafety.ContactX(world: bundle.World, survivor: survivor) - survivor.Facing * 1000;
        foreach (CampActivityKind kind in (CampActivityKind[])[CampActivityKind.Idle, CampActivityKind.Returning,
            CampActivityKind.Depositing, CampActivityKind.WaitingForEquipment, CampActivityKind.Eating,
            CampActivityKind.Hunting, CampActivityKind.Guarding, CampActivityKind.Fleeing, CampActivityKind.Defending,
            CampActivityKind.Retreating, CampActivityKind.Sheltering, CampActivityKind.Mustering])
        {
            WorkFacing.Turned(bundle: bundle, survivor: survivor, activity: Row(kind: kind, stage: 1), targetX: behind)
                    .ShouldBeSameAs(expected: bundle, customMessage: kind.ToString());
        }

        CampBundle turned = WorkFacing.Turned(bundle: bundle, survivor: survivor, activity: Row(
                kind: CampActivityKind.Hunting, stage: 2), targetX: behind);
        turned.Population.Survivors.Single(predicate: row => CampSafetyTests.Same(left: row.Id, right: Second))
                .ShouldBe(expected: survivor with { Facing = -survivor.Facing }, customMessage: "at the carcass");
    }

    /// <summary>Seeds the frame of the right wall and one worker at x that looks to this side.</summary>
    private static FoundationSession Framed(long x, int side)
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampWorkerTests.SeedFrame(root: root, id: CampWorkerTests.RightWall);
            CampOrderTests.Work(root: root, survivor: Second, position: x, target: CampWorkerTests.RightWall);
        });
        Face(session: session, id: Second, side: side);
        return session;
    }

    private static CampActivity Row(CampActivityKind kind, int stage)
    {
        return new CampActivity(survivorId: Second, kind: kind, targetId: RunCampSites.MainId, stage: stage,
                reason: null, cargo: [], decidedAt: null);
    }

    private static void Face(FoundationSession session, string id, int side)
    {
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Survivor(root: root, id: id)
                ["Facing"] = side);
    }

    private static int Faced(FoundationSession session, string id)
    {
        return CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: id).Facing;
    }
}

using System;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the places of a crew when something happens to it: a saved game, a player that takes a worker, a death and a
/// heavy load. It also checks the side that people on trips look to when they stand at the thing they came for.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorkCrewTests
{
    /// <summary>
    /// A game that is saved while the workers walk to their places goes on after the load exactly as without it: the
    /// same steps, the same places and the same sides, at a frame and at a clearing.
    /// </summary>
    [Theory]
    [InlineData(CampWorkerTests.RightWall, 22_000, false)]
    [InlineData(CampWorkerTests.RightClearing, 44_100, true)]
    public void SavedOnTheWay_TakesTheSamePlaces(string target, long start, bool clearing)
    {
        FoundationSession session = Site(target: target, kind: clearing ? CampActivityKind.Clearing
                : CampActivityKind.Building, x: start);
        for (int step = 0; step < 6; step++)
        {
            session.Step(elapsedMilliseconds: Step);
        }

        _crew.Count(predicate: id => CampSafetyTests.Intent(session: session, id: id) != 0)
                .ShouldBeGreaterThan(expected: 0, customMessage: "somebody is on the way");
        FoundationSession loaded = CampSeamTests.Load(data: session.CaptureRunSnapshot());
        for (int step = 0; step < 60; step++)
        {
            session.Step(elapsedMilliseconds: Step);
            loaded.Step(elapsedMilliseconds: Step);
            Row(session: loaded).ShouldBe(expected: Row(session: session), customMessage: "step " + step);
        }

        _crew.ShouldAllBe(elementPredicate: id => CampSafetyTests.Intent(session: loaded, id: id) == 0);
        Row(session: loaded).Select(selector: row => row.x).Distinct().Count().ShouldBe(expected: 3);
    }

    /// <summary>
    /// When a player takes the worker at the edge, or it dies, the two others stay at their places and go on with the
    /// work. The next worker takes the free place.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneIsLost_TheOthersStayAndTheNextTakesItsPlace(bool dies)
    {
        FoundationSession session = Site(target: CampWorkerTests.RightWall, kind: CampActivityKind.Building,
                x: 20_000);
        Go(session: session, steps: 60);
        (decimal x, int side)[] stood = Row(session: session);
        if (dies)
        {
            CampRecruitTests.KillAlone(session: session, victim: Second);
        }
        else
        {
            _ = SurvivorsDeathTests.Join(session: session);
            session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: Second);
        }

        Go(session: session, steps: 40);
        Row(session: session)[1..].ShouldBe(expected: stood[1..]);
        CampSafetyTests.Seed(session: session, edit: root => CampOrderTests.Work(root: root, survivor: Fifth,
                position: 20_000, target: CampWorkerTests.RightWall));
        Go(session: session, steps: 60);
        Row(session: session)[1..].ShouldBe(expected: stood[1..]);
        CampSafetyTests.Position(session: session, id: Fifth).ShouldBe(expected: stood[0].x);
        foreach (string id in (string[])[Third, Fourth, Fifth])
        {
            CampSafetyTests.Activity(session: session, id: id).Kind.ShouldBe(expected: CampActivityKind.Building);
        }
    }

    /// <summary>
    /// A worker with a heavy load walks slower and gets its place too: it comes last and everybody has room. The two
    /// others do not wait for it and do not make way.
    /// </summary>
    [Fact]
    public void HeavyLoad_ComesLaterAndHasItsPlace()
    {
        FoundationSession session = Site(target: CampWorkerTests.RightWall, kind: CampActivityKind.Building,
                x: 20_000);
        _ = CampReservesTests.Wear(session: session, survivorId: Second, slot: "backpack", definitionId: "IT-23");
        _ = CampReservesTests.Carry(session: session, survivorId: Second, definitionId: "IT-27", quantity: 25);
        Go(session: session, steps: 10);
        (decimal x, int side)[] row = Row(session: session);
        row[0].x.ShouldBeLessThan(expected: row[1].x - 200, customMessage: "it is slower");
        Go(session: session, steps: 40);
        decimal[] others = [.. Row(session: session)[1..].Select(selector: worker => worker.x)];
        Go(session: session, steps: 30);
        row = Row(session: session);
        row[1..].Select(selector: worker => worker.x).ShouldBe(expected: others);
        decimal[] places = [.. row.Select(selector: worker => worker.x).Order()];
        places.Zip(second: places.Skip(count: 1)).ShouldAllBe(elementPredicate: pair =>
                pair.Second - pair.First >= 500);
        CampSafetyTests.Activity(session: session, id: Second).Kind.ShouldBe(expected: CampActivityKind.Building);
        CampSafetyTests.Intent(session: session, id: Second).ShouldBe(expected: 0);
    }

    /// <summary>
    /// A hunter without arrows and a hungry gatherer that stand at the stash with their back to it turn toward it and
    /// do not walk for it.
    /// </summary>
    [Theory]
    [InlineData(true, -1000, 1)]
    [InlineData(true, 1000, -1)]
    [InlineData(false, -1000, 1)]
    [InlineData(false, 1000, -1)]
    public void Restocker_AtTheStash_FacesIt(bool arrows, long x, int side)
    {
        FoundationSession session = Alone();
        if (arrows)
        {
            _ = CampHuntTests.Hunter(session: session, survivorId: Second, x: x, arrows: 0);
        }
        else
        {
            CampReservesTests.Place(session: session, survivorId: Second, x: x, role: "gatherer");
            session.TryUpdateVitals(survivorId: Second, health: 50, stamina: 100).ShouldBeTrue();
        }

        Face(session: session, side: -side);
        session.Step(elapsedMilliseconds: Step);
        Expect(session: session, kind: arrows ? CampActivityKind.RestockingArrows : CampActivityKind.RestockingFood,
                target: RunWorld.StashId, x: x, side: side);
    }

    /// <summary>
    /// The hunter that comes to its carcass with its back to it turns toward it, and takes the meat in the next step.
    /// With the stash in reach on its other side it then turns to the stash, before it puts the meat there.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Hunter_AtTheCarcassAndTheStash_FacesEach(int side)
    {
        FoundationSession session = Alone();
        _ = CampHuntTests.Hunter(session: session, survivorId: Second, x: side * 1000);
        const string Animal = "right.wild.1.d1.1";
        long meat = CampHuntTests.CarcassPile(session: session, animalId: Animal, x: side * 2000, quantity: 2);
        CampHuntTests.Record(session: session, survivorId: Second, kind: CampActivityKind.Hunting, target: Animal,
                stage: 2, reserved: [(meat, 2)]);
        Face(session: session, side: -side);
        session.Step(elapsedMilliseconds: Step);
        Expect(session: session, kind: CampActivityKind.Hunting, target: CampWildlifeResources.CarcassId(
                animalId: Animal), x: side * 1000, side: side);
        session.Step(elapsedMilliseconds: Step);
        Expect(session: session, kind: CampActivityKind.Delivering, target: RunWorld.StashId, x: side * 1000,
                side: -side);
    }

    /// <summary>
    /// A hauler takes the things of a pile in the step in which it is in reach, so nobody sees it stand there. With
    /// the stash in reach on its other side it turns to the stash, before it puts them there.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Hauler_AtTheStash_FacesIt(int side)
    {
        FoundationSession session = Alone();
        CampReservesTests.Place(session: session, survivorId: Second, x: side * 1000, role: "unassigned");
        CampHuntTests.AddPile(session: session, pileId: "pile", x: side * 2000);
        long arrows = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, _) => inventory.MintStacks(
                definition: definitions.Items["IT-02"], quantity: 5, location: new Ground(pileId: "pile")))
                .ShouldBeTrue();
        CampHuntTests.Record(session: session, survivorId: Second, kind: CampActivityKind.Hauling, target: "pile",
                reserved: [(arrows, 5)]);
        Face(session: session, side: side);
        session.Step(elapsedMilliseconds: Step);
        Expect(session: session, kind: CampActivityKind.Hauling, target: RunWorld.StashId, x: side * 1000,
                side: -side);
        CampSafetyTests.Activity(session: session, id: Second).Cargo.ShouldNotBeEmpty();
    }

    private const int Step = 50;
    private static readonly string[] _crew = [Second, Third, Fourth];

    /// <summary>Starts the paid work at this target with the crew at x.</summary>
    private static FoundationSession Site(string target, CampActivityKind kind, long x)
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            if (kind == CampActivityKind.Clearing)
            {
                CampSafetyTests.Clearing(root: root, id: target)["Order"] = CampWorkerTests.ClearingOrder(ordinal: 1);
            }
            else
            {
                CampWorkerTests.SeedFrame(root: root, id: target);
            }

            foreach (string id in _crew)
            {
                CampOrderTests.Work(root: root, survivor: id, position: x, target: target, kind: kind);
            }
        });
        CampRolesTests.NoUpgrades(session: session);
        return session;
    }

    /// <summary>Starts the camp in which only survivor-02 has something to do.</summary>
    private static FoundationSession Alone()
    {
        FoundationSession session = CampHuntTests.Hunting();
        CampHuntTests.Park(session: session, keep: Second);
        return session;
    }

    private static void Go(FoundationSession session, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: Step);
        }
    }

    /// <summary>Reads where the crew stands and where it looks to.</summary>
    private static (decimal x, int side)[] Row(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return [.. _crew.Select(selector: id => root.Population.Survivors.FirstOrDefault(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: id))).Select(selector: row => (row?.PositionSubunitsExact
                        ?? 0, row?.Facing ?? 0))];
    }

    private static void Face(FoundationSession session, int side)
    {
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Survivor(root: root, id: Second)
                ["Facing"] = side);
    }

    /// <summary>Checks that survivor-02 stands at x with this record and looks to this side.</summary>
    private static void Expect(FoundationSession session, CampActivityKind kind, string target, long x, int side)
    {
        CampActivity activity = CampSafetyTests.Activity(session: session, id: Second);
        (activity.Kind, activity.TargetId).ShouldBe(expected: (kind, target));
        CampSafetyTests.Position(session: session, id: Second).ShouldBe(expected: x);
        CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: Second).Facing
                .ShouldBe(expected: side);
    }
}

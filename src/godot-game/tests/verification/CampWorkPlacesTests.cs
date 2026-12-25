using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the places of the workers of one target beside each other (<see cref="WorkPlaces"/>), in steps of 50 ms as
/// in the game: a worker walks 0.15 u in one.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorkPlacesTests
{
    /// <summary>
    /// Three workers that come together stop beside each other: the first in the first step inside the reach of 3 u,
    /// the others in the first step inside 2.3 u and 1.6 u. Nobody ever walks back, and once they stand they stay.
    /// </summary>
    [Theory]
    [InlineData(20_000, new[] { 22_100, 22_700, 23_450 })]
    [InlineData(30_000, new[] { 27_900, 27_300, 26_550 })]
    public void ThreeWorkers_StandBesideEachOther(long start, int[] places)
    {
        FoundationSession session = Site(ids: [Second, Third, Fourth], x: start);
        decimal[] before = Positions(session: session, ids: [Second, Third, Fourth]);
        for (int step = 0; step < 80; step++)
        {
            session.Step(elapsedMilliseconds: Step);
            decimal[] now = Positions(session: session, ids: [Second, Third, Fourth]);
            now.Zip(second: before).ShouldAllBe(elementPredicate: pair => Math.Abs(value: pair.First - Middle)
                    <= Math.Abs(value: pair.Second - Middle));
            before = now;
            if (step >= 40)
            {
                now.ShouldBe(expected: [.. places.Select(selector: place => (decimal)place)]);
            }
        }
    }

    /// <summary>A single worker stops at the edge of the reach, where it always did.</summary>
    [Fact]
    public void OneWorker_StopsAtTheEdgeOfTheReach()
    {
        FoundationSession session = Site(ids: [Second], x: 20_000);
        Go(session: session, steps: 80);
        Positions(session: session, ids: [Second]).ShouldBe(expected: [22_100m]);
        session = Site(ids: [Second], x: 24_500);
        Go(session: session, steps: 80);
        Positions(session: session, ids: [Second]).ShouldBe(expected: [24_500m], customMessage: "in reach already");
    }

    /// <summary>Workers on the two sides of the target are not in each other's way.</summary>
    [Fact]
    public void TwoSides_HaveTheirOwnPlaces()
    {
        FoundationSession session = Site(ids: [Second, Third], x: 20_000);
        CampSafetyTests.Seed(session: session, edit: root => CampOrderTests.Work(root: root, survivor: Fourth,
                position: 30_000, target: CampWorkerTests.RightWall));
        Go(session: session, steps: 60);
        Positions(session: session, ids: [Second, Third, Fourth]).ShouldBe(expected: [22_100m, 22_700m, 27_900m]);
    }

    /// <summary>
    /// When the first worker leaves, the others stay where they are. A new worker with a higher id takes the free
    /// place at the edge, and one with a lower id does not push anybody who stands.
    /// </summary>
    [Theory]
    [InlineData(Fourth, Fifth)]
    [InlineData(Fourth, Second)]
    public void OneLeaves_TheOthersStayAndTheNextTakesTheFreePlace(string leaves, string comes)
    {
        string[] crew = CampSafetyTests.Same(left: comes, right: Second) ? [Third, Fourth, Fifth]
                : [Second, Third, Fourth];
        FoundationSession session = Site(ids: crew, x: 20_000);
        Go(session: session, steps: 60);
        decimal[] stood = Positions(session: session, ids: crew);
        string[] stay = [.. crew.Where(predicate: id => !CampSafetyTests.Same(left: id, right: leaves))];
        CampSafetyTests.Seed(session: session, edit: root => CampSafetyTests.Survivor(root: root, id: leaves)
                ["Role"] = "melee-warrior");
        Go(session: session, steps: 40);
        decimal[] kept = [.. stood.Where(predicate: (_, index) => !CampSafetyTests.Same(
                left: crew[index], right: leaves))];
        Positions(session: session, ids: stay).ShouldBe(expected: kept);
        CampSafetyTests.Seed(session: session, edit: root => CampOrderTests.Work(root: root, survivor: comes,
                position: 20_000, target: CampWorkerTests.RightWall));
        Go(session: session, steps: 60);
        Positions(session: session, ids: stay).ShouldBe(expected: kept);
        decimal place = Positions(session: session, ids: [comes]).Single();
        kept.ShouldAllBe(elementPredicate: other => Math.Abs(value: other - place) >= 500);
        place.ShouldBeInRange(from: 22_000, to: 23_550);
    }

    /// <summary>
    /// The places cost no work: every worker counts from the moment it is in the full reach, also while it walks on
    /// to its place, so the order gets the same work in each step as before.
    /// </summary>
    [Fact]
    public void Work_CountsFromTheFullReach()
    {
        string[] crew = [Second, Third, Fourth];
        FoundationSession session = Site(ids: crew, x: 20_000);
        decimal done = 0;
        for (int step = 0; step < 120; step++)
        {
            session.Step(elapsedMilliseconds: Step);
            int inside = Positions(session: session, ids: crew).Count(predicate: x => Middle - x <= 3000);
            inside.ShouldBeOneOf(expected: [0, 3], customMessage: "all three come into reach together");
            done += inside * Step / 1000m;
            CampWorkerTests.Order(session: session, id: CampWorkerTests.RightWall).WorkDone.ShouldBe(expected: done);
        }

        done.ShouldBeGreaterThan(expected: 10);
    }

    /// <summary>Workers that start on one spot in the reach spread out, the one with the lowest id stays.</summary>
    [Fact]
    public void SameSpotInReach_TheOthersWalkOn()
    {
        FoundationSession session = Site(ids: [Second, Third, Fourth], x: 22_300);
        Go(session: session, steps: 60);
        Positions(session: session, ids: [Second, Third, Fourth]).ShouldBe(expected: [22_300m, 22_750m, 23_500m]);
    }

    /// <summary>
    /// When the places are used up, the next worker stays where it is: no place lies at the middle of the target or
    /// behind it. In a step in which a walk is longer than one place there are no places at all.
    /// </summary>
    [Fact]
    public void NoFreePlace_StopsAtTheEdge()
    {
        FoundationSession session = Site(ids: [Second, Third, Fourth], x: 23_600);
        Reaches(session: session, reach: 1400, step: Step).ShouldBe(expected: [1400, 700, 1400]);
        Reaches(session: session, reach: 1400, step: 1000).ShouldBe(expected: [1400, 1400, 1400]);
        Reaches(session: session, reach: 3000, step: Step).ShouldBe(expected: [3000, 900, 1600]);
    }

    private const long Middle = 25_000;
    private const int Step = 50;

    /// <summary>Seeds the frame of the right wall at 25 u with its paid order and these workers at x.</summary>
    private static FoundationSession Site(string[] ids, long x)
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampWorkerTests.SeedFrame(root: root, id: CampWorkerTests.RightWall);
            foreach (string id in ids)
            {
                CampOrderTests.Work(root: root, survivor: id, position: x, target: CampWorkerTests.RightWall);
            }
        });
        CampRolesTests.NoUpgrades(session: session);
        return session;
    }

    private static void Go(FoundationSession session, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            session.Step(elapsedMilliseconds: Step);
        }
    }

    private static decimal[] Positions(FoundationSession session, string[] ids)
    {
        return [.. ids.Select(selector: id => CampWorkerTests.Position(session: session, id: id))];
    }

    /// <summary>Asks the places of three workers that stand on one spot, for a work with this reach.</summary>
    private static ImmutableArray<long> Reaches(FoundationSession session, long reach, long step)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        CampBundle bundle = RunCampPolicy.Of(root: root);
        var context = new CampPolicyContext(candidate: bundle, interval: new CampInterval(previous: 0, now: step,
                definitions: root.Definitions), night: false, nightfallAt: null);
        var work = new PaidWork(targetId: CampWorkerTests.RightWall, kind: CampActivityKind.Building, x: Middle,
                reachSubunits: reach, rank: 0);
        return [.. ((string[])[Second, Third, Fourth]).Select(selector: id => WorkPlaces.Reach(context: context,
                survivor: CampSafetyTests.Find(root: root, id: id), work: work, x: 23_600))];
    }
}

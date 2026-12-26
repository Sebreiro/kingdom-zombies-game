using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks that the workers of a clearing stop in front of its trees, that both sides of the map are mirrored, and
/// that a felled tree falls away from its neighbour and past nothing that is built.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampClearingTreesTests
{
    /// <summary>
    /// One, two and three workers come from the camp or from the far side and clear. Each of them stops where the next
    /// trunk on the side it looks to is within the reach of its axe, so nobody chops the air, and has its shoulder
    /// room. From the camp the first stops at the edge of the clearing, the second beside it at the birch, and the
    /// third at the oak. From the far side all three stop at the oak.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1", 1)]
    [InlineData("left.clearing.2", 2)]
    [InlineData("left.clearing.3", 3)]
    [InlineData("right.clearing.1", 1)]
    [InlineData("right.clearing.2", 2)]
    [InlineData("right.clearing.3", 3)]
    public void Workers_HaveATreeInFrontOfThem(string id, int ordinal)
    {
        string[] crew = [Second, Third, Fourth];
        foreach (int workers in (int[])[1, 2, 3])
        {
            foreach (bool camp in (bool[])[true, false])
            {
                FoundationSession session = Open();
                Send(session: session, id: id, ordinal: ordinal, crew: crew[..workers],
                        distance: camp ? 9_000 : -9_000);
                Go(session: session, milliseconds: 4000, steps: 50);
                foreach (string worker in crew[..workers])
                {
                    Ahead(session: session, id: id, worker: worker).ShouldBeLessThanOrEqualTo(expected: AxeReach,
                            customMessage: worker + " of " + workers + (camp ? " from the camp" : " from afar"));
                }

                double[] places = [.. crew[..workers].Select(selector: worker => Distance(session: session, id: id,
                        worker: worker))];
                places.ShouldBe(expected: (camp ? (double[])[5.85, 5.25, 2.55] : [-0.5, 0.2, 0.9])[..workers],
                        tolerance: 0.151);
                double[] row = [.. places.Order()];
                row.Zip(second: row.Skip(count: 1)).ShouldAllBe(elementPredicate: pair => pair.Second - pair.First
                        >= 0.5);
            }
        }
    }

    /// <summary>
    /// A hostile behind the oak is too far away to forbid the way to the middle of the clearing, but near enough to
    /// frighten somebody who stands at the camp side of it. Workers from the far side clear all the time and stay
    /// before the middle. When it comes later, only the one who stands too near to it runs away, and once.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1", false)]
    [InlineData("right.clearing.1", false)]
    [InlineData("left.clearing.1", true)]
    [InlineData("right.clearing.1", true)]
    public void HostileBehindTheOak_DoesNotStopTheWork(string id, bool later)
    {
        string[] crew = [Second, Third, Fourth];
        FoundationSession session = Open();
        long middle = Clearing(session: session, id: id).XSubunits;
        int camp = -Math.Sign(value: middle);
        Send(session: session, id: id, ordinal: 1, crew: crew, distance: -7_000);
        Go(session: session, milliseconds: later ? 3000 : 0, steps: 50);
        CampSafetyTests.Threat(session: session, id: "zombie", x: middle + (camp * 12_500));
        RunPublication root = CampSafetyTests.Root(session: session);
        RunCampSafety.Permit(camp: root.Camp, world: root.World, fromX: middle - (camp * 7000), toX: middle)
                .ShouldBeNull();
        RunCampSafety.Clear(world: root.World, x: middle + (camp * 1000)).ShouldBeFalse();
        Go(session: session, milliseconds: later ? 2000 : 0, steps: 50);
        for (int step = 0; step < 80; step++)
        {
            session.Step(elapsedMilliseconds: 50);
            crew.ShouldAllBe(elementPredicate: worker => CampSafetyTests.Activity(session: session,
                    id: worker).Kind == CampActivityKind.Clearing);
        }

        foreach (string worker in crew)
        {
            Ahead(session: session, id: id, worker: worker).ShouldBeLessThanOrEqualTo(expected: AxeReach);
            Distance(session: session, id: id, worker: worker).ShouldBeLessThan(expected: 0.5);
        }

        CampSafetyTests.Root(session: session).Camp.Events.Count(predicate: item => item.Kind
                == CampEventKind.InterruptedDanger).ShouldBe(expected: later ? 1 : 0);
    }

    /// <summary>
    /// A hostile stands just out of the danger range of the oak. A long frame can carry a worker from the far side a
    /// little past the oak, so its last place must be free of danger there too. Without that the worker flees, comes
    /// back and flees again.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1")]
    [InlineData("right.clearing.1")]
    public void HostileJustOutOfRangeOfTheOak_NobodyWalksIntoIt(string id)
    {
        string[] crew = [Second, Third, Fourth];
        for (int start = 6100; start < 6550; start += 50)
        {
            FoundationSession session = Open();
            long middle = Clearing(session: session, id: id).XSubunits;
            int camp = -Math.Sign(value: middle);
            Send(session: session, id: id, ordinal: 1, crew: crew, distance: -start);
            CampSafetyTests.Threat(session: session, id: "zombie", x: middle + (camp * 13_050));
            Go(session: session, milliseconds: 8520, steps: 142);
            crew.ShouldAllBe(elementPredicate: worker => CampSafetyTests.Activity(session: session,
                    id: worker).Kind == CampActivityKind.Clearing);
            CampSafetyTests.Root(session: session).Camp.Events.ShouldNotContain(elementPredicate: item => item.Kind
                    == CampEventKind.InterruptedDanger, customMessage: $"start {start}");
        }
    }

    /// <summary>
    /// Three workers who are anywhere in the clearing when the order comes also find a tree, in every step that the
    /// game can make. Nobody goes past the middle of the oak by more than one step.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1", new[] { 50 })]
    [InlineData("right.clearing.1", new[] { 50 })]
    [InlineData("right.clearing.1", new[] { 150 })]
    [InlineData("left.clearing.1", new[] { 5, 150, 16 })]
    public void Workers_InTheClearingAlready_FindATree(string id, int[] steps)
    {
        string[] crew = [Second, Third, Fourth];
        FoundationSession session = Open();
        for (long distance = -6_400; distance <= 6_400; distance += 400)
        {
            Send(session: session, id: id, ordinal: 1, crew: crew, distance: distance);
            Go(session: session, milliseconds: 3500, steps: steps);
            foreach (string worker in crew)
            {
                string who = worker + " from " + distance;
                Ahead(session: session, id: id, worker: worker).ShouldBeLessThanOrEqualTo(expected: AxeReach,
                        customMessage: who);
                ((Distance(session: session, id: id, worker: worker) - 1) * Math.Sign(value: distance - 1000))
                        .ShouldBeGreaterThanOrEqualTo(expected: -0.45, customMessage: who);
            }
        }
    }

    /// <summary>
    /// A worker that chops at the oak stays when a new one stands beside it that finds no free place, whichever of them
    /// has the lower id.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1", Fourth, Second)]
    [InlineData("right.clearing.1", Fourth, Second)]
    [InlineData("right.clearing.1", Second, Fourth)]
    public void NewcomerWithoutAPlace_LeavesTheOneWhoChops(string id, string chops, string comes)
    {
        FoundationSession session = Open();
        Send(session: session, id: id, ordinal: 1, crew: [chops], distance: OakPlace);
        Go(session: session, milliseconds: 500, steps: 50);
        long middle = Clearing(session: session, id: id).XSubunits;
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampCrew.Hire(root: root, ids: comes);
            CampSafetyTests.Move(root: root, id: comes, x: middle - (Math.Sign(value: middle) * (OakPlace + 300)));
            CampReservesTests.DropWalk(root: root, survivorId: comes);
        });
        Go(session: session, milliseconds: 2000, steps: 50);
        Distance(session: session, id: id, worker: chops).ShouldBe(expected: OakPlace / 1000.0);
        Distance(session: session, id: id, worker: comes).ShouldBe(expected: (OakPlace + 300) / 1000.0);
        CampSafetyTests.Activity(session: session, id: comes).TargetId.ShouldBe(expected: id);
    }

    /// <summary>
    /// Two workers chop at the oak and leave a gap between them that is no place of the row, but wide enough. A new
    /// worker that stands before them walks into it.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1")]
    [InlineData("right.clearing.1")]
    public void GapBetweenTwo_IsAPlace(string id)
    {
        FoundationSession session = Open();
        long middle = Clearing(session: session, id: id).XSubunits;
        Send(session: session, id: id, ordinal: 1, crew: [Third, Fourth], distance: 1302);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: Fourth, x: middle - (Math.Sign(value: middle) * 2515));
            CampCrew.Hire(root: root, ids: Second);
            CampSafetyTests.Move(root: root, id: Second, x: middle - (Math.Sign(value: middle) * 3977));
            CampReservesTests.DropWalk(root: root, survivorId: Second);
        });
        Go(session: session, milliseconds: 2000, steps: 16);
        Distance(session: session, id: id, worker: Second).ShouldBeInRange(from: 1.802, to: 2.015);
        Distance(session: session, id: id, worker: Third).ShouldBe(expected: 1.302);
        Distance(session: session, id: id, worker: Fourth).ShouldBe(expected: 2.515);
    }

    /// <summary>
    /// A long step can carry a worker past the middle of the oak. It has the oak in front of it from there too, so it
    /// stays on that side and does not walk to and fro between the two who stand there.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1")]
    [InlineData("right.clearing.1")]
    public void LongStepPastTheOak_StaysOnTheOtherSide(string id)
    {
        FoundationSession session = Open();
        long middle = Clearing(session: session, id: id).XSubunits;
        int camp = -Math.Sign(value: middle);
        Send(session: session, id: id, ordinal: 1, crew: [Second, Fourth], distance: 1588);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: Fourth, x: middle + (camp * 149));
            CampCrew.Hire(root: root, ids: Third);
            CampSafetyTests.Move(root: root, id: Third, x: middle + (camp * 499));
            CampReservesTests.DropWalk(root: root, survivorId: Third);
        });
        session.Step(elapsedMilliseconds: 100);
        Go(session: session, milliseconds: 500, steps: 100);
        double past = Distance(session: session, id: id, worker: Third);
        past.ShouldBeInRange(from: 1, to: 1.3);
        for (int step = 0; step < 30; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Distance(session: session, id: id, worker: Third).ShouldBe(expected: past);
        }

        Ahead(session: session, id: id, worker: Third).ShouldBe(expected: 0);
    }

    /// <summary>
    /// The rule and the picture agree on the middle and the width of every trunk: the birch 4.75 u and the oak 1 u from
    /// the centre of the clearing, both on the side of the camp. The right side is the mirror of the left one. The
    /// wood is drawn on both sides of the middle at least as wide as the rule says.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1", -49, -45.25)]
    [InlineData("left.clearing.2", -124, -120.25)]
    [InlineData("left.clearing.3", -214, -210.25)]
    [InlineData("right.clearing.1", 49, 45.25)]
    [InlineData("right.clearing.2", 124, 120.25)]
    [InlineData("right.clearing.3", 214, 210.25)]
    public void Trunks_AreMirrored(string id, double oak, double birch)
    {
        Trees(id: id).Select(selector: Middle).ShouldBe(expected: [oak, birch]);
        MapClearing clearing = Clearing(session: CampSafetyTests.Camp(), id: id);
        clearing.Trees.Select(selector: tree => (clearing.XSubunits + tree.OffsetSubunits) / 1000.0)
                .ShouldBe(expected: [oak, birch]);
        clearing.Trees.Select(selector: tree => tree.WidthSubunits / 2000.0).ShouldBe(expected: Trees(id: id)
                .Select(selector: tree => (Middle: Middle(tree: tree), Wood: Edges(tree: tree)))
                .Select(selector: trunk => Math.Min(val1: trunk.Middle - trunk.Wood.Left, val2: trunk.Wood.Right
                        - trunk.Middle)));
    }

    /// <summary>
    /// Each tree falls away from the other tree of its clearing. Its whole length lies on free ground: it reaches no
    /// wall site and no tower site.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1")]
    [InlineData("left.clearing.2")]
    [InlineData("left.clearing.3")]
    [InlineData("right.clearing.1")]
    [InlineData("right.clearing.2")]
    [InlineData("right.clearing.3")]
    public void Trees_FallAwayFromEachOther(string id)
    {
        Art art = _art.Value;
        CampArtTree[] trees = Trees(id: id);
        SiteMap sites = CampSafetyTests.Root(session: CampSafetyTests.Camp()).Definitions.Camp.Sites;
        foreach (CampArtTree tree in trees)
        {
            double middle = Middle(tree: tree);
            double other = Middle(tree: trees.Single(predicate: one => one != tree));
            double side = Math.Sign(value: art.Fall(tree: tree).Rotation);
            side.ShouldBe(expected: Math.Sign(value: middle - other));
            double end = middle - (side * art.MapNode(id: tree.Leaves).ShouldNotBeNull().Y / 8.0);
            sites.Walls.Concat(second: sites.Towers).Select(selector: site => site.XSubunits / 1000.0)
                    .ShouldAllBe(elementPredicate: x => x + 2 < Math.Min(val1: middle, val2: end)
                            || x - 2 > Math.Max(val1: middle, val2: end));
        }
    }

    private const long OakPlace = 1400;
    private const double AxeReach = WorkGround.AxeReachSubunits / 1000.0;
    private static readonly Lazy<Art> _art = new(valueFactory: CampWorldCueTests.Packaged);

    /// <summary>Starts a camp in which nothing bars the way to the six clearings.</summary>
    private static FoundationSession Open()
    {
        return CampSafetyTests.Camp(destroyedPortals: ["left.portal.1", "left.portal.2", "right.portal.1",
            "right.portal.2"]);
    }

    /// <summary>
    /// Seeds the new paid order of a clearing and these workers at one spot, so far from its centre: positive on the
    /// side of the camp.
    /// </summary>
    private static void Send(FoundationSession session, string id, int ordinal, string[] crew, long distance)
    {
        MapClearing clearing = Clearing(session: session, id: id);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Clearing(root: root, id: id)["Order"] = CampWorkerTests.ClearingOrder(ordinal: ordinal);
            foreach (string worker in crew)
            {
                CampOrderTests.Work(root: root, survivor: worker, position: clearing.XSubunits - (Math.Sign(
                        value: clearing.XSubunits) * distance), target: id, kind: CampActivityKind.Clearing);
            }
        });
    }

    private static void Go(FoundationSession session, int milliseconds, params int[] steps)
    {
        for (int time = 0, turn = 0; time < milliseconds; time += steps[turn % steps.Length], turn++)
        {
            session.Step(elapsedMilliseconds: steps[turn % steps.Length]);
        }
    }

    /// <summary>Gets the distance of a worker from the centre in u: positive on the side of the camp.</summary>
    private static double Distance(FoundationSession session, string id, string worker)
    {
        long centre = Clearing(session: session, id: id).XSubunits;
        return Math.Sign(value: centre) * (double)(centre - CampWorkerTests.Position(session: session, id: worker))
                / 1000;
    }

    /// <summary>
    /// Gets how far the wood of the next drawn trunk begins in front of the face of a worker that clears and stands, in
    /// u. It is 0 for one that stands before the wood itself. A trunk whose middle lies behind the worker is not in
    /// front of it.
    /// </summary>
    private static double Ahead(FoundationSession session, string id, string worker)
    {
        CampActivity activity = CampSafetyTests.Activity(session: session, id: worker);
        (activity.Kind, activity.TargetId, activity.Stage).ShouldBe(expected: (CampActivityKind.Clearing, id, 1));
        (CampSafetyTests.Root(session: session).Camp.IntentFor(survivorId: worker)?.Direction ?? 0)
                .ShouldBe(expected: 0, customMessage: worker + " stands");
        int side = CampSafetyTests.Find(root: CampSafetyTests.Root(session: session), id: worker).Facing;
        double x = (double)CampWorkerTests.Position(session: session, id: worker) / 1000;
        return Trees(id: id).Where(predicate: tree => (Middle(tree: tree) - x) * side >= 0)
                .Select(selector: tree => Edges(tree: tree))
                .Select(selector: edges => Math.Max(val1: 0, val2: Math.Round(value: side > 0 ? edges.Left - x
                        : x - edges.Right, digits: 4)))
                .DefaultIfEmpty(defaultValue: double.PositiveInfinity).Min();
    }

    private static MapClearing Clearing(FoundationSession session, string id)
    {
        return CampSafetyTests.Root(session: session).Definitions.Camp.Sites.Clearings.Single(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: id));
    }

    private static CampArtTree[] Trees(string id)
    {
        return [.. _art.Value.Model.Clearings[id].Trees];
    }

    /// <summary>Gets the middle of the drawn trunk in u.</summary>
    private static double Middle(CampArtTree tree)
    {
        CampMapNode node = _art.Value.MapNode(id: tree.Trunk).ShouldNotBeNull();
        return (node.X + CampArtLayout.TrunkMiddle(part: node.Part)) / 8;
    }

    /// <summary>
    /// Gets the edges of the wood of the drawn trunk in u where the axe meets it: 4 rows, half a u, over the ground.
    /// </summary>
    private static (double Left, double Right) Edges(CampArtTree tree)
    {
        CampMapNode node = _art.Value.MapNode(id: tree.Trunk).ShouldNotBeNull();
        int height = _art.Value.Region(pack: Art.Environment, key: node.Part).ShouldNotBeNull()
                .Height;
        int[] wood = PlantArtTests.Wood(part: node.Part, row: height - 1 - CampArtLayout.TreeMargin - 4);
        return ((node.X + wood[0]) / 8.0, (node.X + wood[^1] + 1) / 8.0);
    }
}

using System;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Camp.Cues;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using Art = KingdomZombies.Foundation.Camp.Cues.CampArtCatalog;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks that the trees of the clearings stand where the workers stop, that both sides of the map are mirrored, and
/// that a felled tree falls away from its neighbour and past nothing that is built.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampClearingTreesTests
{
    /// <summary>
    /// Three workers come from the camp and clear. Each of them stops at most 2 u from the edge of the nearest trunk,
    /// so its axe meets a tree and not the air.
    /// </summary>
    [Theory]
    [InlineData("left.clearing.1", 1)]
    [InlineData("left.clearing.2", 2)]
    [InlineData("left.clearing.3", 3)]
    [InlineData("right.clearing.1", 1)]
    [InlineData("right.clearing.2", 2)]
    [InlineData("right.clearing.3", 3)]
    public void Workers_StopAtATree(string id, int ordinal)
    {
        FoundationSession session = CampSafetyTests.Camp(destroyedPortals: ["left.portal.1", "left.portal.2",
            "right.portal.1", "right.portal.2"]);
        MapClearing clearing = Clearing(session: session, id: id);
        long start = clearing.XSubunits - (Math.Sign(value: clearing.XSubunits) * 9_000L);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Clearing(root: root, id: id)["Order"] = CampWorkerTests.ClearingOrder(ordinal: ordinal);
            foreach (string worker in new[] { Second, Third, Fourth })
            {
                CampOrderTests.Work(root: root, survivor: worker, position: start, target: id,
                        kind: CampActivityKind.Clearing);
            }
        });
        for (int step = 0; step < 60; step++)
        {
            session.Step(elapsedMilliseconds: 50);
        }

        (double Left, double Right)[] trunks = [.. Trees(id: id).Select(selector: Edges)];
        foreach (string worker in new[] { Second, Third, Fourth })
        {
            CampActivity activity = CampSafetyTests.Activity(session: session, id: worker);
            (activity.Kind, activity.TargetId, activity.Stage).ShouldBe(expected: (CampActivityKind.Clearing, id, 1));
            double x = (double)CampWorkerTests.Position(session: session, id: worker) / 1000;
            trunks.Min(selector: trunk => Math.Max(val1: 0, val2: Math.Max(val1: trunk.Left - x,
                    val2: x - trunk.Right))).ShouldBeLessThanOrEqualTo(expected: 2, customMessage: worker);
        }
    }

    /// <summary>
    /// The rule and the picture agree on the middle of every trunk: the birch 4.75 u and the oak 1 u from the centre
    /// of the clearing, both on the side of the camp. The right side is the mirror of the left one.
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
        Art art = CampWorldCueTests.Packaged();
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

    private static MapClearing Clearing(FoundationSession session, string id)
    {
        return CampSafetyTests.Root(session: session).Definitions.Camp.Sites.Clearings.Single(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: id));
    }

    private static CampArtTree[] Trees(string id)
    {
        return [.. CampWorldCueTests.Packaged().Model.Clearings[id].Trees];
    }

    /// <summary>Gets the middle of the drawn trunk in u.</summary>
    private static double Middle(CampArtTree tree)
    {
        CampMapNode node = CampWorldCueTests.Packaged().MapNode(id: tree.Trunk).ShouldNotBeNull();
        return (node.X + CampArtLayout.TrunkMiddle(part: node.Part)) / 8;
    }

    /// <summary>Gets the edges of the wood of the drawn trunk in u, on a row without branches.</summary>
    private static (double Left, double Right) Edges(CampArtTree tree)
    {
        CampMapNode node = CampWorldCueTests.Packaged().MapNode(id: tree.Trunk).ShouldNotBeNull();
        int[] wood = PlantArtTests.Wood(part: node.Part, row: CampSafetyTests.Same(left: node.Part,
                right: "trunk-oak") ? 100 : 62);
        return ((node.X + wood[0]) / 8.0, (node.X + wood[^1] + 1) / 8.0);
    }
}

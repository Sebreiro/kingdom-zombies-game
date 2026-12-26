using System;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the saved records of the barracks, the sawmill and the workshop (specification 11.2 and 17.9): a building
/// stands at its own site and has no level that its kind lacks. The checks that all structures share are in
/// <see cref="CampSeamTests.CampSeam_MalformedSites_RejectAtomically"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBuildingRecordTests
{
    /// <summary>
    /// The workshop has one level, so a second one is refused, reached or ordered. A building of another kind at the
    /// site, or a building away from the sites, is refused too.
    /// </summary>
    [Fact]
    public void Restore_ImpossibleBuilding_IsRefused()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        byte[] baseline = session.CaptureRunSnapshot();
        foreach ((string problem, Action<JsonObject> edit) in new (string, Action<JsonObject>)[]
        {
            ("STRUCTURE", root => Record(root: root, id: Workshop)["LastCompletedTier"] = 2),
            ("STRUCTURE", root => Record(root: root, id: Barracks)["LastCompletedTier"] = 4),
            ("ORDER_KIND", root => Record(root: root, id: Workshop)["Order"] = Upgrade(tier: 2)),
            ("ORDER_KIND", root => Record(root: root, id: Sawmill)["Order"] = Upgrade(tier: 3)),
            ("STRUCTURE_SITE", root => Record(root: root, id: Sawmill)["Kind"] = (int)SiteKind.Workshop),
            ("STRUCTURE_SITE", root => Record(root: root, id: Barracks)["Kind"] = (int)SiteKind.Tower),
            ("STRUCTURE_SITE", root => Record(root: root, id: Barracks)["Id"] = "left.barracks.2"),
        })
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: edit,
                    problem: "RUN_SNAPSHOT_CAMP_" + problem);
        }
    }

    /// <summary>
    /// A saved camp without the record of a building is taken. The building then has no Works row and gives no places.
    /// </summary>
    [Fact]
    public void Restore_WithoutABuildingRecord_IsTaken()
    {
        JsonObject root = JsonNode.Parse(utf8Json: CampWorksSnapshotTests.Busy().CaptureRunSnapshot())
                .ShouldNotBeNull().AsObject();
        CampSeamTests.Rows(root: root, section: "Sites", name: "Structures").Remove(
                item: Record(root: root, id: Barracks)).ShouldBeTrue();
        FoundationSession session = CampSeamTests.Load(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()));
        CampWorksRows.Rows(root: CampSafetyTests.Root(session: session)).Select(selector: row => row.Id)
                .ShouldBe(expected: ["main", Sawmill, Workshop], ignoreOrder: true);
        session.Step(elapsedMilliseconds: 1000);
    }

    private static JsonNode Upgrade(int tier)
    {
        return JsonNode.Parse(json: CampOrderTests.OrderJson(kind: SiteOrderKind.Upgrade, tier: tier, paid: 80,
                total: 20, done: 0)).ShouldNotBeNull();
    }

    private static JsonObject Record(JsonObject root, string id)
    {
        return CampSeamTests.Rows(root: root, section: "Sites", name: "Structures").Single(predicate: row =>
                CampSafetyTests.Same(left: (string?)row.ShouldNotBeNull()["Id"], right: id)).ShouldNotBeNull()
                .AsObject();
    }
}

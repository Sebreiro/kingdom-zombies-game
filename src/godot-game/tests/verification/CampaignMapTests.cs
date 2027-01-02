using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that every new run has the full map of DT-09, the same six survivors and one kit, for one and for four
/// players (WORLD-01). The expected places are the numbers of the specification, in whole units.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignMapTests
{
    /// <summary>
    /// E001: a new run has exactly the portals, walls, towers, clearings, plants and wildlife zones of the
    /// specification. Left IDs stand left of the main building and right IDs right of it.
    /// </summary>
    [Fact]
    public void Phase08_E001_MapEdgesAndSites_AreExact()
    {
        FoundationSession session = Packaged();
        session.Step(elapsedMilliseconds: 100);
        RunPublication root = CampSeamTests.Root(session: session);
        SiteMap map = root.Definitions.Camp.Sites;
        (map.LeftEdgeSubunits, map.RightEdgeSubunits).ShouldBe(expected: (-320_000, 320_000));
        root.Camp.Territory.Portals.Select(selector: row => (row.Id, row.X)).ShouldBe(expected: Both(kind: "portal",
                units: [100, 190, 280]));
        root.Camp.Territory.Clearings.Select(selector: row => (row.Id, row.X)).ShouldBe(expected: Both(
                kind: "clearing", units: [50, 125, 215]));
        Structures(root: root, kind: SiteKind.Wall).ShouldBe(expected: Both(kind: "wall", units: [25, 75, 155, 245]));
        Structures(root: root, kind: SiteKind.Tower).ShouldBe(expected: Both(kind: "tower",
                units: [21, 71, 151, 241]));
        root.Camp.Resources.Plants.Select(selector: row => (row.Id, row.X)).ShouldBe(expected:
        [
            ("left.berry.1", -10_000), ("left.berry.2", -50_000), ("left.fruit.1", -16_000),
            ("right.berry.1", 10_000), ("right.berry.2", 50_000), ("right.fruit.1", 16_000),
        ]);
        map.WildlifeZones.Select(selector: zone => (zone.Id, zone.CenterSubunits)).ShouldBe(expected: Both(
                kind: "wildlife", units: [45, 130, 230]));
        map.WildlifeZones.ShouldAllBe(elementPredicate: zone => zone.WidthSubunits == 15_000);
    }

    /// <summary>
    /// E001: with the portals of a side destroyed a survivor walks to the map edge and never beyond it, in one step
    /// that is far too long and in short steps near the edge. The way is also free for people without a player.
    /// </summary>
    [Theory]
    [InlineData("left", -1)]
    [InlineData("right", 1)]
    public void OpenSide_EndsAtTheMapEdge(string side, int sign)
    {
        string[] destroyed = [side + ".portal.1", side + ".portal.2", side + ".portal.3"];
        long edge = sign * 320_000L;
        FoundationSession once = CampSafetyTests.Camp(destroyedPortals: destroyed);
        RunWorld world = CampSeamTests.Root(session: once).World;
        RunCampTerritory.Passable(world: world, fromX: 0, toX: edge).ShouldBeTrue();
        RunCampTerritory.Passable(world: world, fromX: 0, toX: edge + sign).ShouldBeFalse();
        RunCampTerritory.Passable(world: world, fromX: 0, toX: -edge).ShouldBeFalse();
        Walk(session: once, sign: sign);
        once.Step(elapsedMilliseconds: 600_000);
        CampSafetyTests.Position(session: once, id: SurvivorsMeleeTests.Owner).ShouldBe(expected: edge);
        FoundationSession often = CampSafetyTests.Camp(destroyedPortals: destroyed);
        CampRecruitTests.Place(session: often, id: SurvivorsMeleeTests.Owner, position: edge - (sign * 1000));
        Walk(session: often, sign: sign);
        for (int step = 0; step < 10; step++)
        {
            often.Step(elapsedMilliseconds: 100);
            CampSafetyTests.Position(session: often, id: SurvivorsMeleeTests.Owner).ShouldBeInRange(from: -320_000,
                    to: 320_000);
        }

        CampSafetyTests.Position(session: often, id: SurvivorsMeleeTests.Owner).ShouldBe(expected: edge);
    }

    /// <summary>
    /// E002: a site behind trees and portals opens only when its trees are gone and every nearer portal of its side is
    /// destroyed. A portal farther out or on the other side does not help.
    /// </summary>
    [Theory]
    [InlineData("left.wall.3", -155_000, false, "", CampActionStatus.TreesBlock)]
    [InlineData("left.wall.3", -155_000, true, "", CampActionStatus.PortalBlocks)]
    [InlineData("left.wall.3", -155_000, false, "left.portal.1", CampActionStatus.TreesBlock)]
    [InlineData("left.wall.3", -155_000, true, "left.portal.1", CampActionStatus.Accepted)]
    [InlineData("left.wall.3", -155_000, true, "right.portal.1", CampActionStatus.PortalBlocks)]
    [InlineData("right.tower.3", 151_000, false, "", CampActionStatus.TreesBlock)]
    [InlineData("right.tower.3", 151_000, true, "", CampActionStatus.PortalBlocks)]
    [InlineData("right.tower.3", 151_000, false, "right.portal.1", CampActionStatus.TreesBlock)]
    [InlineData("right.tower.3", 151_000, true, "right.portal.1", CampActionStatus.Accepted)]
    [InlineData("left.wall.4", -245_000, true, "left.portal.1", CampActionStatus.PortalBlocks)]
    [InlineData("left.wall.4", -245_000, true, "left.portal.2", CampActionStatus.PortalBlocks)]
    [InlineData("left.wall.4", -245_000, true, "left.portal.1,left.portal.2", CampActionStatus.Accepted)]
    public void Phase08_E002_OverlappingZones_StaySeparate(string site, int x, bool cleared, string destroyed,
            object expected)
    {
        FoundationSession session = CampOrderTests.Authored(contactX: 0, destroyedPortals: destroyed.Split(
                separator: ',', options: StringSplitOptions.RemoveEmptyEntries));
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        string trees = site[..site.IndexOf(value: '.', comparisonType: StringComparison.Ordinal)] + ".clearing."
                + (site.EndsWith(value: '4') ? "3" : "2");
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Clearing(root: root, id: trees)["Cleared"] = cleared);
        CampClearingTests.BuildStatus(session: session, site: site, contactX: x).ShouldBe(
                expected: (CampActionStatus)expected);
    }

    /// <summary>
    /// E002: the berry bush and the clearing at -50 u are two rows. Workers who clear the trees leave the bush and its
    /// stock as they were.
    /// </summary>
    [Fact]
    public void ClearedTrees_LeaveTheBerries()
    {
        FoundationSession session = CampRolesTests.Camp();
        (long x, int stock) berry = Berry(session: session);
        berry.ShouldBe(expected: (-50_000, 8));
        CampClearingTests.Clearing(session: session, id: "left.clearing.1").X.ShouldBe(expected: -50_000);
        CampClearingTests.SeedOrder(session: session, id: "left.clearing.1", paid: 15, workTotal: 30, workDone: 0,
                tier: 1);
        CampClearingTests.Finish(session: session, clearings: [("left.clearing.1", -50_000)]);
        CampClearingTests.Clearing(session: session, id: "left.clearing.1").Cleared.ShouldBeTrue();
        Berry(session: session).ShouldBe(expected: berry);
    }

    /// <summary>
    /// E003: on a new run no wall, no tower, no barracks, no workshop and no sawmill is built, only the main building
    /// at tier 1 can be hit, and the camp reaches 12 u to each side.
    /// </summary>
    [Fact]
    public void Phase08_E003_UnbuiltSites_HaveNoDefense()
    {
        RunPublication root = CampSeamTests.Root(session: Packaged());
        CampStructure[] sites = [.. root.Camp.Sites.Structures.Where(predicate: row => row.Kind != SiteKind.Main)];
        sites.Length.ShouldBe(expected: 19);
        sites.ShouldAllBe(elementPredicate: row => row.CompletedTier == 0 && row.LastCompletedTier == 0
                && row.Order == null);
        CampStructure main = root.Camp.Sites.Structures.Single(predicate: row => row.Kind == SiteKind.Main);
        (main.CompletedTier, main.X).ShouldBe(expected: (1, 0));
        root.World.Defenses.ShouldHaveSingleItem().Id.ShouldBe(expected: main.Id);
        root.World.CampBorders.ShouldBe(expected: (-12_000, 12_000));
    }

    /// <summary>
    /// E004: the order of the rows in the map file plays no part. A run from reversed rows has the same bytes, at its
    /// start and after a step that places plants and animals. The live lists have the same order too, because a
    /// snapshot sorts its rows.
    /// </summary>
    [Fact]
    public void Phase08_E004_ReorderedRows_GiveTheSameRun()
    {
        string[] lists = ["portals", "walls", "towers", "clearings", "plants", "wildlifeZones"];
        FoundationSession packaged = Packaged();
        FoundationSession reversed = Opened(read: Edited(edit: map =>
        {
            foreach (string list in lists)
            {
                JsonNode[] rows = [.. map[list].ShouldNotBeNull().AsArray().Select(selector: row =>
                        row.ShouldNotBeNull().DeepClone()).Reverse()];
                rows.Length.ShouldBeGreaterThan(expected: 1);
                map[list] = new JsonArray(items: rows);
            }
        }));
        CampSeamTests.Root(session: reversed).Definitions.Camp.Sites.Portals[0].Id.ShouldBe(
                expected: "right.portal.3");
        reversed.CaptureRunSnapshot().ShouldBe(expected: packaged.CaptureRunSnapshot());
        Sites(session: reversed).ShouldBe(expected: Sites(session: packaged));
        packaged.Step(elapsedMilliseconds: 1000);
        reversed.Step(elapsedMilliseconds: 1000);
        CampSeamTests.Root(session: packaged).Camp.Resources.Animals.ShouldNotBeEmpty();
        reversed.CaptureRunSnapshot().ShouldBe(expected: packaged.CaptureRunSnapshot());
        Sites(session: reversed).ShouldBe(expected: Sites(session: packaged));
    }

    /// <summary>
    /// E005: a whole unit is exactly 1,000 subunits. A fraction is refused with the name of its field and never
    /// rounded.
    /// </summary>
    [Theory]
    [InlineData("portals", "x", 100, 100_000)]
    [InlineData("portals", "x", 100.5, null)]
    [InlineData("walls", "x", 25.5, null)]
    [InlineData("towers", "x", 21.5, null)]
    [InlineData("clearings", "x", 50.5, null)]
    [InlineData("plants", "x", 10.5, null)]
    [InlineData("wildlifeZones", "center", 45.5, null)]
    [InlineData("wildlifeZones", "width", 15.5, null)]
    public void Phase08_E005_WholeUnits_ConvertExactly(string list, string field, double units, int? subunits)
    {
        Func<string, int, byte[]?> read = Edited(edit: map => map[list].ShouldNotBeNull().AsArray()
                .First(predicate: row => row.ShouldNotBeNull()["side"].ShouldNotBeNull().GetValue<string>() is "right")
                .ShouldNotBeNull()[field] = JsonValue.Create(value: (decimal)units));
        if (subunits is { } expected)
        {
            RunDefinitions.Load(read: read).Camp.Sites.Portals.Single(predicate: row => CampSafetyTests.Same(
                    left: row.Id, right: "right.portal.1")).XSubunits.ShouldBe(expected: expected);
            return;
        }

        Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(read: read)).Message.ShouldBe(
                expected: "RUN_DEFINITION_INVALID " + MapPath + ": " + field);
    }

    /// <summary>
    /// E006: two starts from the same input give the same bytes. The run has one kit, and no step, join or restore
    /// adds another one.
    /// </summary>
    [Fact]
    public void Phase08_E006_SameInput_GivesOneKit()
    {
        FoundationSession session = Packaged();
        byte[] first = session.CaptureRunSnapshot();
        Packaged().CaptureRunSnapshot().ShouldBe(expected: first);
        ExpectOneKit(session: session);
        session.Inventory.Items.Count(predicate: item => item.Location is StashCell).ShouldBe(expected: 141);
        session.Step(elapsedMilliseconds: 1000);
        ExpectOneKit(session: session);
        Join(session: session, labels: ["guest"]);
        ExpectOneKit(session: session);
        FoundationSession restored = CampSeamTests.Load(data: session.CaptureRunSnapshot());
        ExpectOneKit(session: restored);
        restored.Step(elapsedMilliseconds: 1000);
        ExpectOneKit(session: restored);
    }

    /// <summary>
    /// E007: one player and four players have the same six survivors and the same kit. The four hold four different
    /// survivors out of the six.
    /// </summary>
    [Fact]
    public void Phase08_E007_FourPlayers_ShareTheSix()
    {
        FoundationSession alone = Packaged();
        FoundationSession four = Packaged();
        Join(session: four, labels: ["a", "b", "c"]);
        foreach (FoundationSession session in new[] { alone, four })
        {
            session.Population.Survivors.Select(selector: survivor => survivor.Id).ShouldBe(expected:
            [
                "survivor-01", "survivor-02", "survivor-03", "survivor-04", "survivor-05", "survivor-06",
            ]);
            ExpectOneKit(session: session);
        }

        Held(session: alone).ShouldBe(expected: ["survivor-01"]);
        Held(session: four).ShouldBe(expected: ["survivor-01", "survivor-02", "survivor-03", "survivor-04"]);
        four.AddParticipant(bindingId: "late", playerId: "late", actorId: "late", label: "late").ShouldBeFalse();
        four.Step(elapsedMilliseconds: 1000);
        four.Population.Survivors.Length.ShouldBe(expected: 6);
        ExpectOneKit(session: four);
    }

    /// <summary>
    /// E008: site IDs are compared letter by letter, so the first portal of each side stays its own site. Players with
    /// the same non-ASCII label keep their own survivors, and no label becomes a part of an ID.
    /// </summary>
    [Fact]
    public void Phase08_E008_Identities_AreOrdinal()
    {
        FoundationSession session = Packaged();
        Join(session: session, labels: ["Zoë", "Zoë", "Зоя"]);
        session.Snapshot.Participants.Skip(count: 1).Select(selector: participant => participant.Label).ShouldBe(
                expected: ["Zoë", "Zoë", "Зоя"]);
        Held(session: session).ShouldBe(expected: ["survivor-01", "survivor-02", "survivor-03", "survivor-04"]);
        RunPublication root = CampSeamTests.Root(session: session);
        foreach ((string id, long x) in new[] { ("left.portal.1", -100_000L), ("right.portal.1", 100_000L) })
        {
            root.Camp.Territory.Portals.Single(predicate: row => CampSafetyTests.Same(left: row.Id, right: id)).X
                    .ShouldBe(expected: x);
            root.Campaign.Portals.Count(predicate: row => CampSafetyTests.Same(left: row.Id, right: id)).ShouldBe(
                    expected: 1);
            root.World.SurvivorBarriers.Single(predicate: row => CampSafetyTests.Same(left: row.Id, right: id))
                    .Minimum.X.ShouldBe(expected: x - 1000);
        }

        RunCampSites.Find(state: root.Camp.Sites, id: "left.wall.1").ShouldNotBeNull().X.ShouldBe(expected: -25_000);
        RunCampSites.Find(state: root.Camp.Sites, id: "right.wall.1").ShouldNotBeNull().X.ShouldBe(expected: 25_000);
        RunCampSites.Find(state: root.Camp.Sites, id: "Left.wall.1").ShouldBeNull();
        RunCampTerritory.Find(state: root.Camp.Territory, id: "right.clearing.1").ShouldNotBeNull().X.ShouldBe(
                expected: 50_000);
        RunCampTerritory.Find(state: root.Camp.Territory, id: "RIGHT.clearing.1").ShouldBeNull();
        IEnumerable<string> ids = root.Camp.Territory.Portals.Select(selector: row => row.Id)
                .Concat(second: root.Camp.Territory.Clearings.Select(selector: row => row.Id))
                .Concat(second: root.Camp.Sites.Structures.Select(selector: row => row.Id))
                .Concat(second: root.Population.Survivors.Select(selector: row => row.Id));
        ids.ShouldAllBe(elementPredicate: id => id.All(predicate: char.IsAscii)
                && !id.Contains(value: "Zo", comparisonType: StringComparison.OrdinalIgnoreCase));
    }

    private const string MapPath = "content/config/map-sites.json";

    /// <summary>Starts a run as the game does, with the packaged tables.</summary>
    private static FoundationSession Packaged()
    {
        return Opened(read: SurvivorsLoadTests.Resource);
    }

    private static FoundationSession Opened(Func<string, int, byte[]?> read)
    {
        return FoundationSession.CreateFromResources(sessionId: "world", playerId: "host", actorId: "actor",
                secret: "world", read: read);
    }

    /// <summary>Reads the packaged tables with a change in the map file.</summary>
    private static Func<string, int, byte[]?> Edited(Action<JsonObject> edit)
    {
        return (path, limit) =>
        {
            byte[] bytes = SurvivorsLoadTests.Resource(path: path, limit: limit);
            if (!CampSafetyTests.Same(left: path, right: MapPath))
            {
                return bytes;
            }

            JsonObject map = JsonNode.Parse(utf8Json: bytes).ShouldNotBeNull().AsObject();
            edit(obj: map);
            return Encoding.UTF8.GetBytes(s: map.ToJsonString());
        };
    }

    /// <summary>
    /// Lists the sites of a kind on both sides in ID order: the number of a site counts from the main building
    /// outward, left places are negative.
    /// </summary>
    private static (string id, long x)[] Both(string kind, int[] units)
    {
        return [.. units.Select(selector: (unit, index) => (Numbered(side: "left", kind: kind, index: index),
                unit * -1000L)), .. units.Select(selector: (unit, index) => (Numbered(side: "right", kind: kind,
                        index: index), unit * 1000L))];
    }

    private static string Numbered(string side, string kind, int index)
    {
        return FormattableString.Invariant(formattable: $"{side}.{kind}.{index + 1}");
    }

    private static IEnumerable<(string id, long x)> Structures(RunPublication root, SiteKind kind)
    {
        return root.Camp.Sites.Structures.Where(predicate: row => row.Kind == kind).Select(selector: row =>
                (row.Id, row.X));
    }

    /// <summary>Lists the IDs of all sites, barriers, plants and animals in the order of the running game.</summary>
    private static string[] Sites(FoundationSession session)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        return
        [
            .. root.Camp.Territory.Portals.Select(selector: row => row.Id),
            .. root.Camp.Territory.Clearings.Select(selector: row => row.Id),
            .. root.Camp.Sites.Structures.Select(selector: row => row.Id),
            .. root.World.SurvivorBarriers.Select(selector: row => row.Id),
            .. root.Camp.Resources.Plants.Select(selector: row => row.Id),
            .. root.Camp.Resources.Animals.Select(selector: row => row.Id),
        ];
    }

    private static void Walk(FoundationSession session, int sign)
    {
        session.TryAcceptMotion(controller: CampSafetyTests.Control(), sequence: 1, input: new LocomotionInput(
                left: sign < 0, right: sign > 0)).accepted.ShouldBeTrue();
    }

    private static (long x, int stock) Berry(FoundationSession session)
    {
        return CampSeamTests.Root(session: session).Camp.Resources.Plants.Where(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: "left.berry.2")).Select(selector: row => (row.X, row.Stock))
                .Single();
    }

    /// <summary>Lets one ready guest join for each label.</summary>
    private static void Join(FoundationSession session, string[] labels)
    {
        for (int index = 0; index < labels.Length; index++)
        {
            string binding = FormattableString.Invariant(formattable: $"guest-{index}");
            SurvivorsDeathTests.Remember(session: session, player: binding);
            session.AddParticipant(bindingId: binding, playerId: binding, actorId: binding, label: labels[index])
                    .ShouldBeTrue();
            session.MarkReady(bindingId: binding).ShouldBeTrue();
        }
    }

    /// <summary>Lists the survivors that have a player, in the order of the players.</summary>
    private static string[] Held(FoundationSession session)
    {
        return [.. session.Population.Leases.Select(selector: lease => lease.SurvivorId)];
    }

    /// <summary>
    /// Checks that the run holds the amounts of one kit and of the clothes of six survivors. Nobody eats
    /// or sells anything in the first seconds. Meat of animals has later item numbers and is left out.
    /// </summary>
    private static void ExpectOneKit(FoundationSession session)
    {
        const long LastOpeningItem = 159;
        session.Inventory.Items.Where(predicate: item => item.Id <= LastOpeningItem
                || !CampSafetyTests.Same(left: item.DefinitionId, right: "IT-10"))
                .GroupBy(keySelector: item => item.DefinitionId, comparer: StringComparer.Ordinal)
                .OrderBy(keySelector: group => group.Key, comparer: StringComparer.Ordinal)
                .Select(selector: group => (group.Key, group.Sum(selector: item => item.Quantity))).ShouldBe(expected:
                [
                    ("IT-01", 2000), ("IT-02", 240), ("IT-03", 5), ("IT-04", 5), ("IT-05", 5), ("IT-06", 5),
                    ("IT-07", 5), ("IT-08", 20), ("IT-09", 10), ("IT-10", 10), ("IT-11", 11), ("IT-12", 11),
                    ("IT-13", 5), ("IT-14", 5), ("IT-15", 5), ("IT-16", 5), ("IT-17", 11), ("IT-18", 5),
                    ("IT-19", 5), ("IT-20", 5), ("IT-21", 5), ("IT-22", 5), ("IT-23", 5), ("IT-24", 5),
                    ("IT-25", 10), ("IT-26", 10), ("IT-27", 5), ("IT-28", 5), ("IT-29", 5), ("IT-30", 5),
                ]);
    }
}

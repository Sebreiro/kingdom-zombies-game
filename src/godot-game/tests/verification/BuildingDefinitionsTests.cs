using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Content;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the values of buildings.json against the tables of section 17.9 of the specification, and that a broken
/// buildings.json, or a broken work list in jobs.json, stops the start of a run with a message that names the place.
/// </summary>
[Trait("Tier", "1")]
public sealed class BuildingDefinitionsTests
{
    /// <summary>The three buildings stand at the sites of the site table and none of them blocks anybody.</summary>
    [Fact]
    public void Sites_OfTheThreeBuildings_FollowTheSiteTable()
    {
        BuildingSettings buildings = Buildings;
        buildings.Sites.Select(selector: site => (site.Id, buildings.SiteKinds[site.Id], site.Side, site.XSubunits,
                site.InteractionRadiusSubunits)).ShouldBe(expected:
                [
                    ("left.barracks.1", StructureKind.Barracks, MapSide.Left, -6700L, 3000L),
                    ("right.workshop.1", StructureKind.Workshop, MapSide.Right, 6600L, 3000L),
                    ("right.sawmill.1", StructureKind.Sawmill, MapSide.Right, 13_100L, 3000L),
                ], ignoreOrder: true);
        foreach (StructureSite site in buildings.Sites)
        {
            site.BlocksZombies.ShouldBeFalse(customMessage: site.Id);
            site.ClearingId.ShouldBeNull(customMessage: site.Id);
            site.RequiredDestroyedPortals.ShouldBeEmpty(customMessage: site.Id);
        }
    }

    /// <summary>Every level has the health, price, work, repair fee and main level of its table.</summary>
    [Fact]
    public void Levels_OfTheThreeBuildings_FollowTheLevelTable()
    {
        Buildings.Tiers.Select(selector: tier => (tier.Id, tier.MaximumHealth, tier.Price, tier.WorkerMilliseconds,
                tier.RepairFee, tier.RequiredCompletedMainTier, tier.PreviousTierId)).ShouldBe(expected:
                [
                    ("barracks-1", 300m, 60, 40_000m, 30, 1, null),
                    ("barracks-2", 450m, 120, 60_000m, 60, 2, "barracks-1"),
                    ("barracks-3", 600m, 200, 80_000m, 100, 3, "barracks-2"),
                    ("sawmill-1", 250m, 50, 40_000m, 25, 1, null),
                    ("sawmill-2", 375m, 100, 60_000m, 50, 2, "sawmill-1"),
                    ("sawmill-3", 500m, 160, 80_000m, 80, 3, "sawmill-2"),
                    ("workshop-1", 300m, 80, 50_000m, 40, 1, null),
                ], ignoreOrder: true);
    }

    /// <summary>A rebuild costs the price and the work of the level that it brings back.</summary>
    [Fact]
    public void Levels_OfTheThreeBuildings_CostTheSameToRebuild()
    {
        foreach (StructureTier tier in Buildings.Tiers)
        {
            (tier.RebuildPrice, tier.RebuildWorkerMilliseconds, tier.FullValuation).ShouldBe(
                    expected: ((int?)tier.Price, (decimal?)tier.WorkerMilliseconds, tier.Price),
                    customMessage: tier.Id);
        }
    }

    /// <summary>Each level gives its places, its workers and its stores, and nothing else.</summary>
    [Fact]
    public void Capacities_OfEveryLevel_FollowTheTables()
    {
        Buildings.Capacities.Select(selector: row => (row.Key, row.Value.Places, row.Value.Workers,
                row.Value.WoodStore, row.Value.ProductStore)).ShouldBe(expected:
                [
                    ("barracks-1", 10, 0, 0, 0), ("barracks-2", 20, 0, 0, 0), ("barracks-3", 30, 0, 0, 0),
                    ("sawmill-1", 0, 2, 20, 0), ("sawmill-2", 0, 4, 40, 0), ("sawmill-3", 0, 6, 60, 0),
                    ("workshop-1", 0, 1, 10, 8),
                ], ignoreOrder: true);
    }

    /// <summary>The settings of the sawmill and the workshop with the six recipes in the order of the menu.</summary>
    [Fact]
    public void Work_SawmillAndWorkshop_FollowTheSettingsTable()
    {
        BuildingSettings buildings = Buildings;
        (buildings.SawMillisecondsPerWood, buildings.SawCarryPerTrip, buildings.QueueLimit,
                buildings.WorkshopWoodPerTrip).ShouldBe(expected: (60_000m, 5, 8, 5));
        buildings.Recipes.Select(selector: recipe => (recipe.ProductId, recipe.Quantity, recipe.Wood,
                recipe.Milliseconds)).ShouldBe(expected:
                [
                    ("IT-26", 1, 3, 60_000m), ("IT-25", 1, 2, 40_000m), ("IT-07", 1, 3, 60_000m),
                    ("IT-02", 10, 1, 30_000m), ("IT-04", 1, 2, 40_000m), ("IT-31", 1, 3, 60_000m),
                ]);
    }

    /// <summary>The settings of the bell: the calm time, the range, and what may be borrowed.</summary>
    [Fact]
    public void Alarm_Settings_FollowTheSettingsTable()
    {
        AlarmSettings alarm = Buildings.Alarm;
        (alarm.CalmMilliseconds, alarm.ThreatRangeSubunits, alarm.BorrowBow, alarm.BorrowedArrows)
                .ShouldBe(expected: (20_000m, 30_000L, "IT-07", 20));
        alarm.BorrowMelee.ShouldBe(expected: ["IT-04"]);
    }

    /// <summary>The settings of foraging with the table of finds.</summary>
    [Fact]
    public void Foraging_Settings_FollowTheTableOfFinds()
    {
        ForageSettings foraging = Buildings.Foraging;
        (foraging.SearchMilliseconds, foraging.MinimumSubunits, foraging.MaximumSubunits, foraging.NothingWeight)
                .ShouldBe(expected: (20_000m, 4000L, 14_000L, 7));
        foraging.Finds.Select(selector: find => (find.ItemId, find.Minimum, find.Maximum, find.Weight)).ShouldBe(
                expected: [("IT-28", 1, 2, 4), ("IT-02", 1, 3, 2), ("IT-29", 1, 1, 3), ("IT-27", 1, 1, 3)]);
    }

    /// <summary>The timing of the pictures and sounds of work is content too.</summary>
    [Fact]
    public void Presentation_Settings_FollowTheSettingsTable()
    {
        (Buildings.Presentation.SawCycleMilliseconds, Buildings.Presentation.WorkshopSoundMilliseconds)
                .ShouldBe(expected: (800, 1600));
    }

    /// <summary>
    /// No member is unknown and none is missing: a new or lost member of any object stops the start, so a typing
    /// mistake never turns a rule off in silence.
    /// </summary>
    [Theory]
    [InlineData("extra", "1", "buildings.extra")]
    [InlineData("sites/0/extra", "1", "sites.left.barracks.1.extra")]
    [InlineData("tiers/0/workers", "2", "tiers.barracks-1.workers")]
    [InlineData("tiers/6/places", "2", "tiers.workshop-1.places")]
    [InlineData("sawmill/extra", "1", "sawmill.extra")]
    [InlineData("workshop/extra", "1", "workshop.extra")]
    [InlineData("workshop/recipes/0/extra", "1", "workshop.recipes.IT-26.extra")]
    [InlineData("alarm/extra", "1", "alarm.extra")]
    [InlineData("foraging/extra", "1", "foraging.extra")]
    [InlineData("foraging/finds/0/extra", "1", "foraging.finds.IT-28.extra")]
    [InlineData("presentation/extra", "1", "presentation.extra")]
    [InlineData("alarm", null, "alarm")]
    [InlineData("presentation", null, "presentation")]
    [InlineData("tiers/0/places", null, "tiers.barracks-1.places")]
    [InlineData("tiers/6/productStore", null, "tiers.workshop-1.productStore")]
    [InlineData("workshop/recipes/1/product", null, "workshop.recipes.product")]
    [InlineData("presentation/sawCycleMilliseconds", null, "presentation.sawCycleMilliseconds")]
    public void Reader_UnknownOrMissingMember_IsRefused(string place, string? value, string message)
    {
        Refused(place: place, value: value, message: message);
    }

    /// <summary>A site must be one of the three kinds, once, on its side and inside the first wall.</summary>
    [Theory]
    [InlineData("sites/2", null, "sites")]
    [InlineData("sites/0/id", "\"left.barracks.2\"", "sites.left.barracks.2.id")]
    [InlineData("sites/0/kind", "\"tower\"", "sites.left.barracks.1.kind")]
    [InlineData("sites/2/kind", "\"workshop\"", "sites.right.sawmill.1.kind")]
    [InlineData("sites/0/side", "\"middle\"", "sites.left.barracks.1.side")]
    [InlineData("sites/0/x", "6.7", "sites.left.barracks.1.side")]
    [InlineData("sites/0/x", "0", "sites.left.barracks.1.x")]
    [InlineData("sites/0/x", "-25", "sites.left.barracks.1.x")]
    [InlineData("sites/0/x", "-6.7005", "sites.left.barracks.1.x")]
    [InlineData("sites/0/interactionRadius", "0", "sites.left.barracks.1.interactionRadius")]
    public void Reader_BrokenSite_IsRefused(string place, string? value, string message)
    {
        Refused(place: place, value: value, message: message);
    }

    /// <summary>
    /// The levels of a building follow each other: every level is there once, needs the same main building level, is
    /// stronger and holds more than the level before, and its rebuild and repair prices follow its price.
    /// </summary>
    [Theory]
    [InlineData("tiers/6", null, "tiers")]
    [InlineData("tiers/4/structureId", "\"sawmill-4\"", "tiers.sawmill-2")]
    [InlineData("tiers/4/structureId", "\"sawmill-1\"", "tiers.structureId.sawmill-1")]
    [InlineData("tiers/1/tier", "3", "tiers.barracks-2.tier")]
    [InlineData("tiers/1/kind", "\"sawmill\"", "tiers.barracks-2.kind")]
    [InlineData("tiers/1/previousTier", "null", "tiers.barracks-2.previousTier")]
    [InlineData("tiers/1/requiredCompletedMainTier", "1", "tiers.barracks-2.requiredCompletedMainTier")]
    [InlineData("tiers/1/maximumHealth", "300", "tiers.barracks-2.maximumHealth")]
    [InlineData("tiers/1/places", "10", "tiers.barracks-2.places")]
    [InlineData("tiers/4/workers", "2", "tiers.sawmill-2.workers")]
    [InlineData("tiers/4/woodStore", "20", "tiers.sawmill-2.woodStore")]
    [InlineData("tiers/0/price", "0", "tiers.barracks-1.price")]
    [InlineData("tiers/0/workerSeconds", "0", "tiers.barracks-1.workerSeconds")]
    [InlineData("tiers/0/fullValuation", "61", "tiers.barracks-1.fullValuation")]
    [InlineData("tiers/0/rebuildPrice", "59", "tiers.barracks-1.rebuildPrice")]
    [InlineData("tiers/0/rebuildWorkerSeconds", "39", "tiers.barracks-1.rebuildWorkerSeconds")]
    public void Reader_BrokenLevel_IsRefused(string place, string? value, string message)
    {
        Refused(place: place, value: value, message: message);
    }

    /// <summary>
    /// The repair fee of a level follows the repair rule of the structures file, so another fee is refused.
    /// </summary>
    [Fact]
    public void Reader_RepairFeeOutsideTheRule_IsRefused()
    {
        Refused(place: "tiers/0/repairFee", value: "29",
                message: "tiers.barracks-1.repairFee != content/config/structures.json repair");
    }

    /// <summary>
    /// The rule blocks have their limits. No recipe may cost more wood than the workshop can store, because nobody
    /// could ever make it.
    /// </summary>
    [Theory]
    [InlineData("sawmill/secondsPerWood", "0", "sawmill.secondsPerWood")]
    [InlineData("sawmill/carryPerTrip", "0", "sawmill.carryPerTrip")]
    [InlineData("workshop/queueLimit", "33", "workshop.queueLimit")]
    [InlineData("workshop/woodPerTrip", "0", "workshop.woodPerTrip")]
    [InlineData("workshop/recipes", "[]", "workshop.recipes")]
    [InlineData("workshop/recipes/0/product", "\"IT-99\"", "workshop.recipes.IT-99.product")]
    [InlineData("workshop/recipes/1/product", "\"IT-26\"", "workshop.recipes.IT-26.product")]
    [InlineData("workshop/recipes/0/quantity", "0", "workshop.recipes.IT-26.quantity")]
    [InlineData("workshop/recipes/0/wood", "11", "workshop.recipes.IT-26.wood")]
    [InlineData("tiers/6/woodStore", "2", "workshop.recipes.IT-26.wood")]
    [InlineData("workshop/recipes/0/seconds", "0", "workshop.recipes.IT-26.seconds")]
    [InlineData("alarm/calmSeconds", "0", "alarm.calmSeconds")]
    [InlineData("alarm/threatRangeUnits", "0.5", "alarm.threatRangeUnits")]
    [InlineData("alarm/borrowMelee", "[]", "alarm.borrowMelee")]
    [InlineData("alarm/borrowMelee", "[\"IT-04\",\"IT-04\"]", "alarm.borrowMelee")]
    [InlineData("alarm/borrowMelee", "[\"IT-07\"]", "alarm.borrowMelee")]
    [InlineData("alarm/borrowBow", "\"IT-04\"", "alarm.borrowBow")]
    [InlineData("alarm/borrowedArrows", "0", "alarm.borrowedArrows")]
    [InlineData("presentation/workshopSoundMilliseconds", "0", "presentation.workshopSoundMilliseconds")]
    public void Reader_BrokenRule_IsRefused(string place, string? value, string message)
    {
        Refused(place: place, value: value, message: message);
    }

    /// <summary>The foraging block has a real range and a table of known finds, each once.</summary>
    [Theory]
    [InlineData("foraging/searchSeconds", "601", "foraging.searchSeconds")]
    [InlineData("foraging/minimumUnits", "15", "foraging.maximumUnits")]
    [InlineData("foraging/nothingWeight", "-1", "foraging.nothingWeight")]
    [InlineData("foraging/finds", "[]", "foraging.finds")]
    [InlineData("foraging/finds/0/item", "\"IT-99\"", "foraging.finds.IT-99.item")]
    [InlineData("foraging/finds/0/item", "\"IT-02\"", "foraging.finds.IT-02.item")]
    [InlineData("foraging/finds/1/minimum", "4", "foraging.finds.IT-02.maximum")]
    [InlineData("foraging/finds/0/weight", "0", "foraging.finds.IT-28.weight")]
    public void Reader_BrokenForaging_IsRefused(string place, string? value, string message)
    {
        Refused(place: place, value: value, message: message);
    }

    /// <summary>
    /// The work words of jobs.json decide who builds, guards, saws and crafts. So an unknown word, a word twice, an
    /// empty list, and a deciding word at the wrong job or missing at its job are refused.
    /// </summary>
    [Theory]
    [InlineData("gatherer", "gather-food forage deliver nap")]
    [InlineData("gatherer", "gather-food forage deliver deliver")]
    [InlineData("gatherer", "")]
    [InlineData("gatherer", "gather-food forage deliver construction")]
    [InlineData("gatherer", "gather-food deliver")]
    [InlineData("unassigned", "deliver")]
    [InlineData("worker", "construction clearing idle-hauling")]
    [InlineData("worker", "construction repair clearing")]
    [InlineData("worker", "construction repair clearing idle-hauling saw-wood")]
    [InlineData("lumberjack", "deliver")]
    [InlineData("workshop-master", "craft deliver defend")]
    [InlineData("warrior-archer", "assault")]
    public void JobsReader_BrokenWorkList_IsRefused(string job, string words)
    {
        Loaded(path: Jobs, edit: root => Job(root: root, id: job)["work"] = new JsonArray(items:
                [.. words.Split(separator: ' ', options: StringSplitOptions.RemoveEmptyEntries)
                        .Select(selector: word => (JsonNode)word)]))
                .ShouldBe(expected: "RUN_DEFINITION_INVALID " + Jobs + ": roles." + job + ".work");
    }

    private const string Document = "content/config/buildings.json";
    private const string Jobs = "content/config/jobs.json";

    private static BuildingSettings Buildings => RunDefinitions.Default.Camp.Buildings;

    /// <summary>
    /// Changes one place of buildings.json and expects the message of the refusal. The place is a path of members and
    /// row numbers, for example <c>sites/0/x</c>. A null value takes the member or the row away.
    /// </summary>
    private static void Refused(string place, string? value, string message)
    {
        Loaded(path: Document, edit: root => Change(root: root, place: place, value: value))
                .ShouldBe(expected: "RUN_DEFINITION_INVALID " + Document + ": " + message);
    }

    private static void Change(JsonObject root, string place, string? value)
    {
        string[] steps = place.Split(separator: '/');
        JsonNode parent = root;
        foreach (string step in steps[..^1])
        {
            parent = (parent is JsonArray rows ? rows[index: Index(step: step)] : parent[propertyName: step])
                    .ShouldNotBeNull(customMessage: place);
        }

        JsonNode? changed = value is null ? null : JsonNode.Parse(json: value);
        if (parent is JsonArray list)
        {
            list.RemoveAt(index: Index(step: steps[^1]));
        }
        else if (value is null)
        {
            parent.AsObject().Remove(propertyName: steps[^1]).ShouldBeTrue(customMessage: place);
        }
        else
        {
            parent[propertyName: steps[^1]] = changed;
        }
    }

    private static int Index(string step)
    {
        return int.Parse(s: step, provider: CultureInfo.InvariantCulture);
    }

    private static JsonObject Job(JsonObject root, string id)
    {
        return root["roles"].ShouldNotBeNull().AsArray().Select(selector: row => row.ShouldNotBeNull().AsObject())
                .Single(predicate: row => StringComparer.Ordinal.Equals(x: row["roleId"].ShouldNotBeNull()
                        .GetValue<string>(), y: id));
    }

    /// <summary>Loads the packaged definitions with one edited document and gives the message of the refusal.</summary>
    private static string Loaded(string path, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: SurvivorsLoadTests.Resource(path: path,
                limit: RunDefinitions.MaximumDocumentBytes)).ShouldNotBeNull().AsObject();
        edit(obj: root);
        byte[] bytes = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        return Should.Throw<InvalidDataException>(actual: () => RunDefinitions.Load(read: (candidate, limit) =>
                StringComparer.Ordinal.Equals(x: candidate, y: path) ? bytes
                        : SurvivorsLoadTests.Resource(path: candidate, limit: limit))).Message;
    }
}

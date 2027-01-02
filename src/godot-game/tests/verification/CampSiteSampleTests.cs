using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;
using Reader = KingdomZombies.Foundation.Camp.CampRosterReader;
using Samples = KingdomZombies.Verification.Tests.CampHubSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the building samples of the inspection hub: the rows that the hub makes for each one go through the site
/// model of the game and show the building that the sample describes, and a sample that no host can send is refused.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampSiteSampleTests
{
    /// <summary>
    /// Each sample shows its building with its health and its purchases. A plus is a purchase that the player can make
    /// now, and a minus is one that is off with its reason.
    /// </summary>
    [Theory]
    [InlineData("building.not-built", "right.sawmill.1", null, null, "camp-build+")]
    [InlineData("building.being-built", "left.barracks.1", 75, 300, "")]
    [InlineData("building.night", "left.barracks.1", 300, 300, "camp-upgrade+ camp-repair-")]
    [InlineData("building.damaged", "right.sawmill.1", 140, 375, "camp-upgrade- camp-repair+")]
    [InlineData("building.destroyed", "right.sawmill.1", 0, 375, "camp-rebuild+")]
    [InlineData("building.bench", "right.workshop.1", 300, 300, "")]
    [InlineData("building.main", "main", 1400, 1400, "camp-upgrade- camp-repair-")]
    [InlineData("building.alarm", "main", 420, 600, "camp-repair-")]
    public void BuildingSample_EveryState_ShowsItsBuildingInTheGame(string id, string site, int? health, int? full,
            string orders)
    {
        using var wire = JsonDocument.Parse(json: Samples.Wire(document: Samples.Document(), id: id));
        CampOrderView view = View(wire: wire.RootElement, site: site);
        view.HealthLine.ShouldBe(expected: health is not { } current || full is not { } maximum ? null
                : Fixture.English.Format(id: "camp.site.health", arguments: [CampCopyArgument.Number(name: "current",
                        value: current), CampCopyArgument.Number(name: "maximum", value: maximum)]));
        string.Join(separator: ' ', values: view.Orders.Select(selector: order => order.Kind
                + (order.Enabled ? "+" : "-"))).ShouldBe(expected: orders);
    }

    /// <summary>
    /// The workshop has a full queue, so every product is off, and its master waits. The tiles of the hammer and the
    /// axe tell the damage of the finished weapon.
    /// </summary>
    [Fact]
    public void BuildingSample_Bench_ShowsAFullQueueAndDamage()
    {
        using var wire = JsonDocument.Parse(json: Samples.Wire(document: Samples.Document(), id: "building.bench"));
        CampBenchView bench = View(wire: wire.RootElement, site: "right.workshop.1").Bench.ShouldNotBeNull();
        bench.State.ShouldBe(expected: Fixture.English.Text(id: "camp.workshop.no-room"));
        bench.Slots.Count(predicate: slot => slot.Enabled).ShouldBe(expected: 8);
        bench.Products.Length.ShouldBe(expected: 5);
        bench.Products.ShouldAllBe(elementPredicate: tile => !tile.Enabled);
        bench.Products.Single(predicate: tile => Reader.Same(left: tile.Product, right: "IT-25")).Tooltip.ShouldContain(
                expected: "Damage 14");
        bench.Products.Single(predicate: tile => Reader.Same(left: tile.Product, right: "IT-26")).Tooltip.ShouldContain(
                expected: "Damage 22");
    }

    /// <summary>The bell of the main building is ready in the calm sample and off while the alarm is on.</summary>
    [Theory]
    [InlineData("building.main", "camp.bell.ring", true)]
    [InlineData("building.alarm", "camp.bell.on", false)]
    public void BuildingSample_MainBuilding_ShowsItsBell(string id, string text, bool enabled)
    {
        using var wire = JsonDocument.Parse(json: Samples.Wire(document: Samples.Document(), id: id));
        FoundationRunReadback readback = Samples.Readback(wire: wire.RootElement);
        CampBellView bell = CampBellLines.Build(copy: Fixture.English, world: readback.World,
                rows: CampActionRows.Read(readback: readback, epoch: Samples.Epoch(wire: wire.RootElement)),
                inFlight: null, result: null);
        (bell.Text, bell.Enabled).ShouldBe(expected: (Fixture.English.Text(id: text), enabled));
    }

    /// <summary>The document has no other building sample, so the first test sees every one.</summary>
    [Fact]
    public void BuildingSamples_Document_HoldsEightStates()
    {
        JsonNode root = JsonNode.Parse(utf8Json: Samples.Document()).ShouldNotBeNull();
        IEnumerable<JsonNode> samples = root["samples"].ShouldNotBeNull().AsArray().OfType<JsonNode>();
        samples.Where(predicate: sample => Reader.Same(left: (string?)sample["surface"], right: "building"))
                .Select(selector: sample => (string?)sample["state"]).ShouldBe(expected: ["not-built", "being-built",
                    "night", "damaged", "destroyed", "bench", "main", "alarm"]);
    }

    /// <summary>
    /// A building that no host can send stops the hub with the code, the sample and the reason: more health than the
    /// tier has, a ninth product in the queue, and wood in a building that nobody built.
    /// </summary>
    [Theory]
    [InlineData("building.damaged", "health")]
    [InlineData("building.bench", "queue")]
    [InlineData("building.not-built", "detail")]
    public void BuildingSample_ImpossibleBuilding_IsRefused(string id, string fault)
    {
        JsonNode root = JsonNode.Parse(utf8Json: Samples.Document()).ShouldNotBeNull();
        JsonNode detail = root["samples"].ShouldNotBeNull().AsArray().OfType<JsonNode>().Single(predicate: sample =>
                Reader.Same(left: (string?)sample["id"], right: id))["detail"].ShouldNotBeNull();
        switch (fault)
        {
            case "health":
                detail["health"] = 376;
                break;
            case "queue":
                detail["queue"].ShouldNotBeNull().AsArray().Add(item: "IT-25");
                break;
            case "detail":
                detail["wood"] = 1;
                break;
        }

        TargetInvocationException error = Should.Throw<TargetInvocationException>(actual: () => Samples.Wire(
                document: JsonSerializer.SerializeToUtf8Bytes(value: root), id: id));
        error.InnerException.ShouldBeOfType<InvalidDataException>().Message.ShouldBe(
                expected: "CAMP_PEOPLE_SAMPLE " + id + " " + fault);
    }

    /// <summary>Builds the view of one building from the rows, as the site panel and the Main building tab do.
    /// </summary>
    private static CampOrderView View(JsonElement wire, string site)
    {
        var sites = new FoundationCampSites
        {
            Facts = CampBuildingFacts.Parse(document: Samples.Content(file: "config/buildings.json")),
            ItemLines = ItemLines,
        };
        long epoch = Samples.Epoch(wire: wire);
        return sites.Build(copy: Fixture.English, readback: Samples.Readback(wire: wire), epoch: epoch,
                survivor: Reader.Text(row: wire, name: "Survivor"), generation: epoch, site: site, result: null,
                inFlight: null, now: 0);
    }

    private static ImmutableArray<string> ItemLines(string item)
    {
        using var combat = JsonDocument.Parse(utf8Json: Samples.Content(file: "config/combat.json"));
        using var food = JsonDocument.Parse(utf8Json: Samples.Content(file: "config/food-wildlife.json"));
        return new InventoryTexts(copy: Fixture.English).Lines(facts: InventoryItemFacts.Read(
                combat: combat.RootElement, food: food.RootElement).Of(definition: item));
    }
}

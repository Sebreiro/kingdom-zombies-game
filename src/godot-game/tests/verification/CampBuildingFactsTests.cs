using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Fixture = KingdomZombies.Verification.Tests.CampPeopleFixture;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the numbers that the client itself reads from buildings.json for its panels, against the numbers of the
/// host, and the rows of the bell and the bench in the camp scope.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampBuildingFactsTests
{
    /// <summary>The panels promise what the host gives: every level, every recipe and the queue.</summary>
    [Fact]
    public void Facts_AreTheNumbersOfTheHost()
    {
        CampBuildingFacts facts = CampPanels.Facts;
        BuildingSettings host = RunDefinitions.Default.Camp.Buildings;
        facts.Levels.Length.ShouldBe(expected: host.Tiers.Length);
        foreach (StructureTier tier in host.Tiers)
        {
            CampBuildingLevel level = facts.Level(kind: tier.Kind.ToString(), tier: tier.Tier).ShouldNotBeNull(
                    customMessage: tier.Id);
            BuildingCapacity capacity = host.Capacities[tier.Id];
            (level.Places ?? 0, level.Workers ?? 0, level.WoodStore ?? 0, level.ProductStore ?? 0).ShouldBe(expected:
                    (capacity.Places, capacity.Workers, capacity.WoodStore, capacity.ProductStore),
                    customMessage: tier.Id);
        }

        facts.Recipes.Select(selector: recipe => (recipe.Product, recipe.Quantity, recipe.Wood)).ShouldBe(
                expected: host.Recipes.Select(selector: recipe => (recipe.ProductId, recipe.Quantity, recipe.Wood)));
        facts.QueueLimit.ShouldBe(expected: host.QueueLimit);
        ((string[])["Barracks", "Sawmill", "Workshop", "Wall"]).Select(selector: facts.Top).ShouldBe(
                expected: [3, 3, 1, 0]);
        facts.Level(kind: "Sawmill", tier: 4).ShouldBeNull();
        facts.Recipe(product: "IT-05").ShouldBeNull();
    }

    /// <summary>A wrong document is refused by the name of its member.</summary>
    [Theory]
    [InlineData("tiers", "7", "tiers")]
    [InlineData("tiers/0/tier", "2", "tiers")]
    [InlineData("tiers/0/tier", "0", "tier")]
    [InlineData("tiers/0/tier", "4", "tier")]
    [InlineData("tiers/0/kind", "\"\"", "kind")]
    [InlineData("tiers/0/places", "-1", "places")]
    [InlineData("tiers/0/places", "1.5", "places")]
    [InlineData("tiers/3/workers", "\"2\"", "workers")]
    [InlineData("tiers/3/woodStore", "10001", "woodStore")]
    [InlineData("tiers/6/productStore", "null", "productStore")]
    [InlineData("workshop", "[]", "recipes")]
    [InlineData("workshop/recipes", "{}", "recipes")]
    [InlineData("workshop/recipes/0/product", "\"IT-25\"", "product")]
    [InlineData("workshop/recipes/0/quantity", "0", "quantity")]
    [InlineData("workshop/recipes/0/wood", "-1", "wood")]
    [InlineData("workshop/queueLimit", "0", "queueLimit")]
    [InlineData("workshop/queueLimit", "101", "queueLimit")]
    public void Document_WrongMember_IsRefused(string path, string value, string member)
    {
        JsonNode root = JsonNode.Parse(utf8Json: CampPanels.Document()).ShouldNotBeNull();
        string[] steps = path.Split(separator: '/');
        JsonNode parent = steps[..^1].Aggregate(seed: root, func: (node, step) => (node is JsonArray
                ? node[int.Parse(s: step, provider: CultureInfo.InvariantCulture)] : node[step]).ShouldNotBeNull());
        parent[steps[^1]] = JsonNode.Parse(json: value);
        Should.Throw<InvalidDataException>(actual: () => CampBuildingFacts.Parse(
                document: JsonSerializer.SerializeToUtf8Bytes(value: root))).Message.ShouldBe(
                        expected: "CAMP_BUILDING_FACTS " + member);
    }

    /// <summary>A text that is no JSON is refused as a document.</summary>
    [Fact]
    public void Document_NoJson_IsRefused()
    {
        Should.Throw<InvalidDataException>(actual: () => CampBuildingFacts.Parse(document: "{"u8.ToArray())).Message
                .ShouldBe(expected: "CAMP_BUILDING_FACTS document");
    }

    /// <summary>
    /// The rows of the bell and the bench are read without their price. Without the camp scope there is no list, a
    /// kind of another tab is left out, and a row without a target or a second row for one target is refused.
    /// </summary>
    [Fact]
    public void ActionRows_ReadTheBellAndTheBench()
    {
        CampActionRows.Read(readback: null, epoch: Fixture.Epoch).ShouldBeNull();
        CampActionRows.Read(readback: Rows(), epoch: Fixture.Epoch + 1).ShouldBeNull();
        CampActionRows.Read(readback: Rows(), epoch: Fixture.Epoch).ShouldNotBeNull().ShouldBeEmpty();
        CampOrderOffer[] rows = [.. CampActionRows.Read(readback: Rows(
                Fixture.Offer(target: "main", price: 0, status: "Accepted", kind: "camp-bell"),
                Fixture.Offer(target: "IT-25", price: 0, status: "QueueFull", kind: "camp-craft"),
                Fixture.Offer(target: "a/worker", price: 5, status: "Accepted")), epoch: Fixture.Epoch)
                .ShouldNotBeNull()];
        rows.Select(selector: row => (row.Kind, row.TargetId, row.Price, row.Status)).ShouldBe(
                expected: [("camp-bell", "main", null, "Accepted"), ("camp-craft", "IT-25", null, "QueueFull")]);
        CampActionRows.Status(rows: [.. rows], kind: "camp-craft", target: "IT-25").ShouldBe(expected: "QueueFull");
        CampActionRows.Status(rows: [.. rows], kind: "camp-uncraft", target: "IT-25").ShouldBeNull();
        CampActionRows.Status(rows: null, kind: "camp-bell", target: "main").ShouldBeNull();
        JsonElement twice = Fixture.Offer(target: "main", price: 0, status: "Accepted", kind: "camp-bell");
        foreach (JsonElement[] wrong in (JsonElement[][])
            [[twice, twice], [Fixture.Offer(target: null, price: 0, status: "Accepted", kind: "camp-craft")]])
        {
            Should.Throw<InvalidDataException>(actual: () => CampActionRows.Read(readback: Rows(rows: wrong),
                    epoch: Fixture.Epoch));
        }
    }

    private static FoundationRunReadback Rows(params JsonElement[] rows)
    {
        return Fixture.Readback(world: Fixture.World(people: []), roles: rows, recruit: null);
    }
}

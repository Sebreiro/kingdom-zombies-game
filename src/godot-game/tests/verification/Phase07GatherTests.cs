using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves finite camp plants and gathering (spec R05, AC-08): six plants at the opening dawn, one refill to the limit
/// per dawn, 3 s of a gatherer's own work per unit into its real carried storage, delivery to the stash, and the seven
/// R05 edges E026 to E032.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07GatherTests
{
    /// <summary>One gatherer walks to a berry plant, works 3 s, receives a real berry and delivers it.</summary>
    [Fact]
    public void GatherTracer_OneGatherer_CollectsAndDeliversOneBerry()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        Plants(session: session).ShouldBeEmpty();
        Resources(session: session).PlantDay.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 0);
        Plants(session: session).ShouldBe(expected: _opening);
        Resources(session: session).PlantDay.ShouldBe(expected: 1);
        Gatherer(session: session, survivorId: Worker, x: 4000);
        Stocks(session: session, edits: Only(plantId: RightBerry, stock: 1));
        long next = session.Inventory.NextItemId;
        int stash = StashStock(session: session, food: Berry);
        Stepped(session: session, elapsed: 0);
        ExpectActivity(session: session, kind: "Gathering", target: RightBerry, intent: 1);
        Stepped(session: session, elapsed: 1000);
        Phase07SafetyTests.Position(session: session, id: Worker).ShouldBe(expected: 7000);
        Phase07SafetyTests.Activity(session: session).Stage.ShouldBe(expected: 1);
        ExpectActivity(session: session, kind: "Gathering", target: RightBerry, intent: 0);
        Stepped(session: session, elapsed: 2999);
        Carried(session: session, food: Berry).ShouldBe(expected: 0);
        Resources(session: session).Harvests.Single().WorkMilliseconds.ShouldBe(expected: 2999m);
        Stepped(session: session, elapsed: 1);
        RunInventory.Item berry = session.Inventory.Find(itemId: next).ShouldNotBeNull();
        (berry.DefinitionId, berry.Quantity).ShouldBe(expected: (Berry, 1));
        Carried(session: session, food: Berry).ShouldBe(expected: 1);
        Phase07SafetyTests.Activity(session: session).Cargo.ToArray().ShouldBe(expected: [next]);
        Stock(session: session, plantId: RightBerry).ShouldBe(expected: 0);
        Resources(session: session).Harvests.ShouldBeEmpty();
        ExpectActivity(session: session, kind: "Delivering", target: RunWorld.StashId, intent: -1);
        (StashStock(session: session, food: Berry), Carried(session: session, food: Berry))
                .ShouldBe(expected: (stash, 1));
        Stepped(session: session, elapsed: 1000);
        (Phase07SafetyTests.Position(session: session, id: Worker), StashStock(session: session, food: Berry))
                .ShouldBe(expected: (4000m, stash + 1));
        Stepped(session: session, elapsed: 1000);
        Phase07SafetyTests.Position(session: session, id: Worker).ShouldBe(expected: 4000);
        Phase07SafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: 0);
        StashStock(session: session, food: Berry).ShouldBe(expected: stash + 1);
        Carried(session: session, food: Berry).ShouldBe(expected: 0);
        Phase07SafetyTests.Activity(session: session).Cargo.ShouldBeEmpty();
        Phase07SafetyTests.Person(session: session, id: Worker).GetProperty(propertyName: "Activity").GetString()
                .ShouldBe(expected: "Idle");
        Stock(session: session, plantId: RightBerry).ShouldBe(expected: 0);
    }

    /// <summary>Plant day, plants and harvest rows round-trip byte-identically; nulled harvests reject.</summary>
    [Fact]
    public void PlantState_CaptureRestore_KeepsPlantDayAndHarvests()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 1500);
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession fresh = Phase07SafetyTests.Camp();
        fresh.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        fresh.CaptureRunSnapshot().ShouldBe(expected: captured);
        RunCampResources.State restored = Resources(session: fresh);
        RunCampResources.State original = Resources(session: session);
        restored.Harvests.ToArray().ShouldBe(expected: [new RunCampResources.Harvest(survivorId: Worker,
                plantId: RightBerry, workMilliseconds: 1500)]);
        restored.Harvests.ShouldBe(expected: original.Harvests);
        restored.PlantDay.ShouldBe(expected: original.PlantDay);
        restored.Plants.ShouldBe(expected: original.Plants);
        Phase07SafetyTests.Activity(session: fresh).Stage.ShouldBe(expected: 1);
        Phase07CampSeamTests.RejectEdit(session: fresh, baseline: captured, edit: root =>
                Phase07CampSeamTests.Section(root: root, name: "Resources")["Harvests"] = null);
    }

    /// <summary>Sets plant stocks through a snapshot edit; plants not named keep their stock.</summary>
    internal static void Stocks(FoundationSession session, Dictionary<string, int> edits)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? row in Phase07CampSeamTests.Rows(root: root, section: "Resources", name: "Plants"))
            {
                JsonObject plant = row.ShouldNotBeNull().AsObject();
                if (edits.TryGetValue(key: plant["Id"].ShouldNotBeNull().GetValue<string>(), value: out int stock))
                {
                    plant["Stock"] = stock;
                }
            }
        });
    }

    /// <summary>
    /// Empties every plant of an authored camp that already grew its plants, so a gatherer finds no open plant until
    /// the next dawn: earlier-plan witnesses that seed a gatherer for another duty stay isolated from real gathering.
    /// </summary>
    internal static void Barren(FoundationSession session)
    {
        Phase07CampSeamTests.Root(session: session).Camp.Resources.Plants.Length.ShouldBe(expected: 6);
        Stocks(session: session, edits: _opening.ToDictionary(keySelector: row => row.id, elementSelector: _ => 0,
                comparer: StringComparer.Ordinal));
    }

    private const string Worker = Phase07SafetyTests.Worker;
    private const string Berry = "IT-08";
    private const string Fruit = "IT-09";
    private const string Reserve = "IT-10";
    private const string LeftBerry = "left.berry.1";
    private const string RightBerry = "right.berry.1";
    private const string RightFruit = "right.fruit.1";

    private static readonly (string id, string food, long x, int stock)[] _opening =
    [
        ("left.berry.1", Berry, -10_000, 8), ("left.berry.2", Berry, -50_000, 8), ("left.fruit.1", Fruit, -16_000, 6),
        ("right.berry.1", Berry, 10_000, 8), ("right.berry.2", Berry, 50_000, 8), ("right.fruit.1", Fruit, 16_000, 6),
    ];

    /// <summary>Starts an authored camp and runs its opening Step, which grows the six plants.</summary>
    private static FoundationSession Opened()
    {
        FoundationSession session = Phase07SafetyTests.Camp();
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

    /// <summary>
    /// Makes the survivor a gatherer at x through a snapshot edit, gives it the three-IT-10 food reserve that no plant
    /// yields, and removes the stash body gear so no 07-15 upgrade at the stash claims it.
    /// </summary>
    private static void Gatherer(FoundationSession session, string survivorId, decimal x)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            Phase07SafetyTests.Move(root: root, id: survivorId, x: x);
            Phase07SafetyTests.Survivor(root: root, id: survivorId)["Role"] = "gatherer";
        });
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.PlaceNewCarried(
                inventory: inventory, definitions: definitions, population: population, survivorId: survivorId,
                definitionId: Reserve, quantity: 3)).ShouldBeTrue();
        Phase07RolesTests.NoUpgrades(session: session);
    }


    /// <summary>Gives every plant stock 0 except the named one.</summary>
    private static Dictionary<string, int> Only(string plantId, int stock)
    {
        return _opening.ToDictionary(keySelector: row => row.id, elementSelector: row => Phase07SafetyTests.Same(
                left: row.id, right: plantId) ? stock : 0, comparer: StringComparer.Ordinal);
    }

    /// <summary>Seeds a Stage-1 Gathering record at the plant plus its Harvest row through a snapshot edit.</summary>
    private static void Working(FoundationSession session, string survivorId, string plantId,
            decimal workMilliseconds)
    {
        Phase07SafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray activities = Phase07SafetyTests.Activities(root: root);
            JsonNode? previous = activities.FirstOrDefault(predicate: row => Phase07SafetyTests.Same(
                    left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: survivorId));
            if (previous is not null)
            {
                _ = activities.Remove(item: previous);
            }

            JsonNode activity = Phase07SafetyTests.ActivityRow(id: survivorId,
                    kind: RunCampPeople.ActivityKind.Gathering, target: plantId, cargo: []);
            activity["Stage"] = 1;
            activities.Add(item: activity);
            Phase07CampSeamTests.Rows(root: root, section: "Resources", name: "Harvests").Add(item: new JsonObject
            {
                ["SurvivorId"] = survivorId,
                ["PlantId"] = plantId,
                ["WorkMilliseconds"] = workMilliseconds,
            });
        });
    }

    /// <summary>Reads the public Plants rows.</summary>
    private static (string id, string food, long x, int stock)[] Plants(FoundationSession session)
    {
        (_, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return [.. world.GetProperty(propertyName: "Plants").EnumerateArray().Select(selector: row => (
                row.GetProperty(propertyName: "Id").GetString() ?? string.Empty,
                row.GetProperty(propertyName: "Food").GetString() ?? string.Empty,
                row.GetProperty(propertyName: "X").GetInt64(), row.GetProperty(propertyName: "Stock").GetInt32()))];
    }

    /// <summary>Reads one public plant's stock.</summary>
    private static int Stock(FoundationSession session, string plantId)
    {
        return Plants(session: session).Single(predicate: row => Phase07SafetyTests.Same(left: row.id,
                right: plantId)).stock;
    }

    /// <summary>Counts the direct stash units of the food.</summary>
    private static int StashStock(FoundationSession session, string food)
    {
        return RunStash.StashQuantity(inventory: session.Inventory, definitionId: food);
    }

    /// <summary>Counts the units of the food the survivor carries.</summary>
    private static int Carried(FoundationSession session, string food, string survivorId = Worker)
    {
        return session.Inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                Phase07SafetyTests.Same(left: item.DefinitionId, right: food))
                .Sum(selector: item => decimal.ToInt32(d: item.Quantity));
    }

    private static RunCampResources.State Resources(FoundationSession session)
    {
        return Phase07CampSeamTests.Root(session: session).Camp.Resources;
    }

    /// <summary>
    /// Steps once, checks that the revision rose by exactly one and that every Gathering People row targets the Id
    /// of a public Plants row (the 07-18 activity-target convention).
    /// </summary>
    private static void Stepped(FoundationSession session, long elapsed)
    {
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: elapsed);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        (_, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        string[] plants = [.. Plants(session: session).Select(selector: row => row.id)];
        foreach (JsonElement row in world.GetProperty(propertyName: "People").EnumerateArray().Where(
                predicate: row => Phase07SafetyTests.Same(left: row.GetProperty(propertyName: "Activity").GetString(),
                        right: "Gathering")))
        {
            string target = row.GetProperty(propertyName: "TargetId").GetString() ?? string.Empty;
            plants.Count(predicate: id => Phase07SafetyTests.Same(left: id, right: target)).ShouldBe(expected: 1);
        }
    }

    /// <summary>Asserts the survivor's public People activity and target and its camp intent.</summary>
    private static void ExpectActivity(FoundationSession session, string kind, string? target, int intent,
            string survivorId = Worker)
    {
        JsonElement row = Phase07SafetyTests.Person(session: session, id: survivorId);
        row.GetProperty(propertyName: "Activity").GetString().ShouldBe(expected: kind);
        row.GetProperty(propertyName: "TargetId").GetString().ShouldBe(expected: target);
        Phase07SafetyTests.Intent(session: session, id: survivorId).ShouldBe(expected: intent);
    }
}

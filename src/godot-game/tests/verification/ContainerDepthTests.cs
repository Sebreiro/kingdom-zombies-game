using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves how deep containers may lie in each other, against a plain walk from each bag to its root.</summary>
[Trait("Tier", "1")]
public sealed class ContainerDepthTests
{
    /// <summary>
    /// 600 random groups of eight pouches, of which each holds at most one other, are valid exactly when every pouch
    /// reaches the ground within the allowed levels. The groups have chains of every length and closed rings, and
    /// their items stand in any order, so a pouch can come before or after the one that holds it.
    /// </summary>
    [Fact]
    public void IsValid_RandomChainsAndRings_FollowThePlainWalk()
    {
        RunDefinitions definitions = RunDefinitions.Default;
        RunPopulation population = CampSeamTests.Root(session: new(sessionId: "depth", playerId: "host",
                actorId: "actor", secret: "depth")).Population;
        var random = new Random(Seed: 1107);
        int[] answers = new int[2];
        int rings = 0;
        for (int index = 0; index < 600; index++)
        {
            int[] holder = [.. Enumerable.Range(start: 0, count: 8)];
            random.Shuffle(values: holder);
            bool[] free = [.. holder.Select(selector: (inside, pouch) => inside == pouch || random.Next(
                    maxValue: 3) == 0)];
            int[] order = [.. Enumerable.Range(start: 0, count: 8)];
            random.Shuffle(values: order);
            var inventory = new RunInventory(items: [.. order.Select(selector: pouch => Pouch(definitions: definitions,
                    pouch: pouch, holder: free[pouch] ? null : holder[pouch]))], stashGrid: definitions.StashGrid,
                    stashPageCount: 1, nextItemId: 100);
            int deepest = Enumerable.Range(start: 0, count: 8).Max(selector: pouch => Levels(holder: holder,
                    free: free, pouch: pouch));
            bool valid = deepest <= definitions.MaximumContainerLevels;
            RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population)
                    .ShouldBe(expected: valid, customMessage: $"group {index} with {deepest} levels");
            answers[valid ? 1 : 0]++;
            rings += deepest > 8 ? 1 : 0;
        }

        answers.ShouldAllBe(elementPredicate: count => count > 100);
        rings.ShouldBeGreaterThan(expected: 50);
    }

    /// <summary>
    /// A chain of five pouches is valid from a saved limit of five levels on, whatever the table says. A ring of two or
    /// five pouches is refused at once under every limit that a save can have.
    /// </summary>
    [Fact]
    public void IsValid_SavedLimit_ReplacesTheTableAndEndsARing()
    {
        RunDefinitions definitions = RunDefinitions.Default;
        int?[] limits = [null, 1, 2, 4, 5, 6, 50_000_000, int.MaxValue - 1, int.MaxValue];
        foreach (int? limit in limits)
        {
            foreach ((int pouches, bool ring) in new[] { (5, false), (2, true), (5, true) })
            {
                ImmutableArray<InventoryItem> items = [.. Enumerable.Range(start: 0, count: pouches).Select(
                        selector: pouch => Pouch(definitions: definitions, pouch: pouch, holder:
                                pouch + 1 < pouches ? pouch + 1 : ring ? 0 : null))];
                Valid(items: items, next: 100, limit: limit).ShouldBe(expected: !ring && limit >= 5,
                        customMessage: $"{pouches} pouches, ring {ring}, limit {limit}");
            }
        }
    }

    /// <summary>
    /// A damaged save with two bags in each other is refused, also when it allows the highest number of levels, and the
    /// run stays as it was.
    /// </summary>
    [Fact]
    public void Restore_RingWithTheHighestLimit_IsRefused()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        long[] bags =
        [
            SurvivorsInventoryTests.Seed(session: session, definitionId: "IT-22").Id,
            SurvivorsInventoryTests.Seed(session: session, definitionId: "IT-22").Id,
        ];
        JsonObject root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        JsonObject inventory = root["Inventory"].ShouldNotBeNull().AsObject();
        inventory["MaximumContainerLevels"] = int.MaxValue;
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        foreach (JsonNode? row in inventory["Items"].ShouldNotBeNull().AsArray())
        {
            int bag = Array.IndexOf(array: bags, value: row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<long>());
            if (bag >= 0)
            {
                JsonNode place = row["Location"].ShouldNotBeNull();
                place["Kind"] = (int)SnapshotLocationKind.Container;
                place["GridId"] = bags[1 - bag];
                (place["X"], place["Y"]) = (0, 0);
            }
        }

        byte[] kept = session.CaptureRunSnapshot();
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out error)
                .ShouldBeFalse();
        error.ShouldBe(expected: "RUN_SNAPSHOT_INVENTORY");
        session.CaptureRunSnapshot().ShouldBe(expected: kept);
    }

    /// <summary>
    /// Each item has its own ID, which the inventory has given out. An ID that stands twice would double an item.
    /// </summary>
    [Fact]
    public void IsValid_ItemIds_AreGivenOutOnce()
    {
        RunDefinitions definitions = RunDefinitions.Default;
        InventoryItem first = Pouch(definitions: definitions, pouch: 0, holder: null);
        InventoryItem third = Pouch(definitions: definitions, pouch: 2, holder: null);
        foreach ((ImmutableArray<InventoryItem> items, long next, bool valid) in new[]
        {
            (ImmutableArray.Create(item1: first, item2: third), 4L, true), ([first, third], 3L, false),
            ([first, third], 100L, true), ([first, first], 100L, false), ([third, first, third], 100L, false),
            ([Pouch(definitions: definitions, pouch: -1, holder: null)], 100L, false),
            ([Pouch(definitions: definitions, pouch: -8, holder: null)], 100L, false),
        })
        {
            foreach (int? limit in new int?[] { null, 3 })
            {
                Valid(items: items, next: next, limit: limit).ShouldBe(expected: valid, customMessage:
                        $"{string.Join(separator: ' ', values: items.Select(selector: item => item.Id))} of {next}");
            }
        }
    }

    private static readonly ImmutableDictionary<long, (ItemDefinition definition, bool legacy)> _none =
            ImmutableDictionary.Create<long, (ItemDefinition definition, bool legacy)>();

    private static bool Valid(ImmutableArray<InventoryItem> items, long next, int? limit)
    {
        RunDefinitions definitions = RunDefinitions.Default;
        RunSavedLayout? saved = limit is { } levels ? new RunSavedLayout(maximumContainerLevels: levels,
                legacyStash: false, items: _none, definitions: definitions) : null;
        return RunInventoryRules.IsValid(inventory: new RunInventory(items: items, stashGrid: definitions.StashGrid,
                stashPageCount: 1, nextItemId: next, savedLayout: saved), definitions: definitions, population:
                        CampSeamTests.Root(session: SurvivorsMeleeTests.Start()).Population);
    }

    private static InventoryItem Pouch(RunDefinitions definitions, int pouch, int? holder)
    {
        ItemDefinition rule = definitions.Items["IT-22"];
        return new InventoryItem(id: pouch + 1, definitionId: rule.Id, quantity: 1, condition: rule.MaximumCondition,
                location: holder is { } inside ? RunItemTransfer.Container(definition: rule, containerId: inside + 1,
                        x: 0, y: 0) : new Ground(pileId: "run.pile.1"), storageGrid: rule.Storage);
    }

    /// <summary>Counts the pouch and everything around it; a ring gives more levels than there are pouches.</summary>
    private static int Levels(int[] holder, bool[] free, int pouch)
    {
        int levels = 1;
        for (int current = pouch; !free[current] && levels <= 8; current = holder[current])
        {
            levels++;
        }

        return levels;
    }
}

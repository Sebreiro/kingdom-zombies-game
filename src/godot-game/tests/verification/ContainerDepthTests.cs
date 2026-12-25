using System;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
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

using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves where the things of the start lie in the stash.</summary>
[Trait("Tier", "1")]
public sealed class StartingStashTests
{
    /// <summary>
    /// The stash of the start is filled in one pass. Each thing lies where the ordinary search puts it in a stash with
    /// the things before it, on as many pages as they need, also when a page is narrow, flat or much too small for
    /// all.
    /// </summary>
    [Theory]
    [InlineData(10, 10)]
    [InlineData(5, 4)]
    [InlineData(4, 11)]
    [InlineData(13, 4)]
    [InlineData(40, 40)]
    public void EachThing_LiesAtTheFirstFreePlace(int width, int height)
    {
        RunDefinitions definitions = Definitions(stash: new GridSize(width: width, height: height));
        var session = new FoundationSession(sessionId: "stash", playerId: "host", actorId: "actor", secret: "stash");
        var start = RunInventory.Create(definitions: definitions, population: session.Population);
        int worn = start.Items.Count(predicate: item => item.Location is Equipment);
        ImmutableArray<InventoryItem> stored = start.Items[worn..];
        stored.Length.ShouldBe(expected: definitions.StartingStash.Sum(selector: stack => stack.Count));
        var before = new RunInventory(items: start.Items[..worn], stashGrid: definitions.StashGrid, stashPageCount: 1,
                nextItemId: worn + 1);
        foreach (InventoryItem item in stored)
        {
            ItemDefinition rule = definitions.Items[item.DefinitionId];
            StashCell cell = InventoryCellSearch.FindStashCell(inventory: before, definition: rule).ShouldNotBeNull();
            item.ShouldBe(expected: new InventoryItem(id: before.NextItemId, definitionId: rule.Id,
                    quantity: item.Quantity, condition: rule.MaximumCondition, location: cell,
                    storageGrid: rule.Storage));
            before = before.WithItems(items: before.Items.Add(item: item), nextItemId: before.NextItemId + 1,
                    stashPageCount: Math.Max(val1: before.StashPageCount, val2: cell.Page + 1));
        }

        (start.StashPageCount, start.NextItemId).ShouldBe(expected: (before.StashPageCount, before.NextItemId));
        stored.Select(selector: item => (item.DefinitionId, item.Quantity)).ShouldBe(expected: definitions.StartingStash
                .SelectMany(selector: stack => Enumerable.Repeat(element: (stack.ItemId, stack.Quantity),
                        count: stack.Count)));
    }

    /// <summary>A thing that fits on no page stops the start and is never left out.</summary>
    [Fact]
    public void ThingLargerThanAPage_StopsTheStart()
    {
        var session = new FoundationSession(sessionId: "stash", playerId: "host", actorId: "actor", secret: "stash");
        Should.Throw<InvalidOperationException>(actual: () => RunInventory.Create(definitions: Definitions(
                stash: new GridSize(width: 1, height: 1)), population: session.Population)).Message.ShouldBe(
                        expected: "RUN_STARTING_STASH_FIT");
    }

    private static RunDefinitions Definitions(GridSize stash)
    {
        RunDefinitions real = RunDefinitions.Default;
        return new RunDefinitions(start: new StartSettings(survivorCount: real.SurvivorCount, role: real.InitialRole,
                outfit: real.StartingOutfit, stash: real.StartingStash), survivors: new SurvivorSettings(
                        maximumHealth: real.MaximumHealth, maximumStamina: real.MaximumStamina, refugeUnits: 12,
                        dangerUnits: 12), inventory: new InventorySettings(stashGrid: stash, maximumContainerLevels: 3,
                                quickSlotCount: 4, localUnits: 3, stashUnits: 4), items: real.Items);
    }
}

using System;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Phase1.Tests;

/// <summary>Proves the helpers that mint real items into carried storage, equipment and the stash.</summary>
[Trait("Tier", "1")]
public sealed class Phase07MintingTests
{
    /// <summary>New carried food tops up an existing stack before taking the first free container cell.</summary>
    [Fact]
    public void PlaceNewCarried_ExistingStack_TopsUpBeforeNewCells()
    {
        FoundationSession session = Phase07SaleTests.Start();
        RunInventory.Item stack = Phase07SaleTests.Carry(session: session, definitionId: "IT-08", quantity: 8);
        RunInventory.ContainerCell free = FirstCarriedCell(session: session, definitionId: "IT-08");
        long next = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.PlaceNewCarried(
                inventory: inventory, definitions: definitions, population: population,
                survivorId: Phase06MeleeTests.Owner, definitionId: "IT-08", quantity: 3)).ShouldBeTrue();
        session.Inventory.Find(itemId: stack.Id).ShouldBe(expected: stack with { Quantity = 10 });
        RunInventory.Item minted = session.Inventory.Find(itemId: next).ShouldNotBeNull();
        (minted.DefinitionId, minted.Quantity, minted.Location).ShouldBe(expected: ("IT-08", 1, free));
        session.Inventory.NextItemId.ShouldBe(expected: next + 1);
    }

    /// <summary>More than the free carried capacity, or a dead or unknown survivor, places nothing.</summary>
    [Fact]
    public void PlaceNewCarried_InsufficientRoom_ReturnsNull()
    {
        FoundationSession session = Phase07SaleTests.Start();
        RunDefinitions definitions = session.Definitions;
        int cells = session.Inventory.CarriedBy(survivorId: Phase06MeleeTests.Owner)
                .Select(selector: item => item.StorageGrid).OfType<RunDefinitions.Size>()
                .Sum(selector: grid => grid.Width * grid.Height);
        int capacity = cells * definitions.Items["IT-08"].MaxStack;
        Place(session: session, survivorId: Phase06MeleeTests.Owner, quantity: capacity).ShouldNotBeNull();
        Place(session: session, survivorId: Phase06MeleeTests.Owner, quantity: capacity + 1).ShouldBeNull();
        Place(session: session, survivorId: "survivor-99", quantity: 1).ShouldBeNull();
        Place(session: session, survivorId: Phase06MeleeTests.Owner, quantity: 1,
                population: Dead(session: session, survivorId: Phase06MeleeTests.Owner)).ShouldBeNull();
        Place(session: session, survivorId: Phase06MeleeTests.Owner, quantity: 0).ShouldBeNull();
    }

    /// <summary>A new outfit item fills an empty accepting slot with the next item ID.</summary>
    [Fact]
    public void EquipNew_EmptyAcceptingSlot_CreatesOneItem()
    {
        FoundationSession session = Phase07SaleTests.Start();
        session.Inventory.Equipped(survivorId: "survivor-02", slot: "backpack").ShouldBeNull();
        long next = session.Inventory.NextItemId;
        int count = session.Inventory.Items.Length;
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.EquipNew(
                inventory: inventory, definitions: definitions, population: population, survivorId: "survivor-02",
                slot: "backpack", definitionId: "IT-23")).ShouldBeTrue();
        RunDefinitions.Item rule = session.Definitions.Items["IT-23"];
        session.Inventory.Equipped(survivorId: "survivor-02", slot: "backpack").ShouldBe(expected:
                new RunInventory.Item(id: next, definitionId: "IT-23", quantity: 1, condition: rule.MaximumCondition,
                        location: new RunInventory.Equipment(survivorId: "survivor-02", slot: "backpack"),
                        storageGrid: rule.Storage));
        session.Inventory.Items.Length.ShouldBe(expected: count + 1);
        session.Inventory.NextItemId.ShouldBe(expected: next + 1);
    }

    /// <summary>An occupied, non-accepting, unknown or dead target receives nothing.</summary>
    [Fact]
    public void EquipNew_OccupiedWrongOrDeadTarget_ReturnsNull()
    {
        FoundationSession session = Phase07SaleTests.Start();
        session.Inventory.Equipped(survivorId: Phase06MeleeTests.Owner, slot: "boots").ShouldNotBeNull();
        Equip(session: session, survivorId: Phase06MeleeTests.Owner, slot: "boots", definitionId: "IT-17")
                .ShouldBeNull();
        Equip(session: session, survivorId: Phase06MeleeTests.Owner, slot: "backpack", definitionId: "IT-17")
                .ShouldBeNull();
        Equip(session: session, survivorId: "survivor-99", slot: "backpack", definitionId: "IT-23").ShouldBeNull();
        Equip(session: session, survivorId: Phase06MeleeTests.Owner, slot: "backpack", definitionId: "IT-99")
                .ShouldBeNull();
        RunInventory.Item boots = session.Inventory.Equipped(survivorId: "survivor-02", slot: "boots")
                .ShouldNotBeNull();
        RunInventory unbooted = session.Inventory.WithItems(items: session.Inventory.Items.Remove(item: boots));
        RunStash.EquipNew(inventory: unbooted, definitions: session.Definitions,
                population: Dead(session: session, survivorId: "survivor-02"), survivorId: "survivor-02",
                slot: "boots", definitionId: "IT-17").ShouldBeNull();
        RunStash.EquipNew(inventory: unbooted, definitions: session.Definitions, population: session.Population,
                survivorId: "survivor-02", slot: "boots", definitionId: "IT-17").ShouldNotBeNull();
    }

    /// <summary>An unknown definition or a non-positive quantity mints nothing into the stash.</summary>
    [Fact]
    public void DepositNew_UnknownOrNonPositive_ReturnsNull()
    {
        FoundationSession session = Phase07SaleTests.Start();
        foreach ((string definitionId, int quantity) in new[] { ("IT-99", 1), ("IT-01", 0), ("IT-01", -3) })
        {
            RunStash.DepositNew(inventory: session.Inventory, definitions: session.Definitions,
                    definitionId: definitionId, quantity: quantity).ShouldBeNull();
        }

        RunStash.DepositNew(inventory: session.Inventory, definitions: session.Definitions, definitionId: "IT-01",
                quantity: 1).ShouldNotBeNull();
    }

    private static RunInventory? Place(FoundationSession session, string survivorId, int quantity,
            RunPopulation? population = null)
    {
        return RunStash.PlaceNewCarried(inventory: session.Inventory, definitions: session.Definitions,
                population: population ?? session.Population, survivorId: survivorId, definitionId: "IT-08",
                quantity: quantity);
    }

    private static RunInventory? Equip(FoundationSession session, string survivorId, string slot,
            string definitionId)
    {
        return RunStash.EquipNew(inventory: session.Inventory, definitions: session.Definitions,
                population: session.Population, survivorId: survivorId, slot: slot, definitionId: definitionId);
    }

    private static RunPopulation Dead(FoundationSession session, string survivorId)
    {
        RunPopulation.Survivor survivor = Phase06MeleeTests.Survivor(session: session, id: survivorId);
        return session.Population.Replace(previous: survivor, current: survivor with { Health = 0 });
    }

    private static RunInventory.ContainerCell FirstCarriedCell(FoundationSession session, string definitionId)
    {
        RunDefinitions.Item rule = session.Definitions.Items[definitionId];
        RunInventory.Item container = session.Inventory.CarriedBy(survivorId: Phase06MeleeTests.Owner)
                .Where(predicate: item => item.StorageGrid.HasValue).OrderBy(keySelector: item => item.Id).First();
        RunDefinitions.Size bounds = container.StorageGrid.ShouldNotBeNull();
        RunInventory.GridCell[] occupied = [.. session.Inventory.Items.Select(selector: item => item.Location)
                .OfType<RunInventory.ContainerCell>()];
        for (int y = 0; y < bounds.Height; y++)
        {
            for (int x = 0; x < bounds.Width; x++)
            {
                RunInventory.ContainerCell cell = RunItemTransfer.Container(definition: rule,
                        containerId: container.Id, x: x, y: y);
                if (!occupied.Any(predicate: other => RunItemTransfer.Overlaps(first: cell, second: other)))
                {
                    return cell;
                }
            }
        }

        throw new InvalidOperationException(message: "No free carried cell.");
    }
}

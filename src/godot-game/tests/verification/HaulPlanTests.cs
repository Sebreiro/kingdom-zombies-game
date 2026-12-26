using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the plan of a hauler against pickups that are checked one by one.</summary>
[Trait("Tier", "1")]
public sealed class HaulPlanTests
{
    /// <summary>
    /// For 400 random piles, the plan keeps exactly the items that single checked pickups in the same order would
    /// bring. The carrier wears bags in bags, of which the deepest holds no further container, and the pile has bags
    /// too. So in some groups a bag finds a free cell but would lie too deep, and the plan goes on without it.
    /// </summary>
    [Fact]
    public void Plan_RandomPiles_KeepsWhatSinglePickupsKeep()
    {
        RunPublication root = CampSeamTests.Root(session: new(sessionId: "plan", playerId: "host",
                actorId: "actor", secret: "plan"));
        var random = new Random(Seed: 3391);
        (int bags, int all, int none) = (0, 0, 0);
        for (int index = 0; index < 400; index++)
        {
            RunInventory inventory = Loaded(definitions: root.Definitions, random: random);
            RunInventoryRules.IsValid(inventory: inventory, definitions: root.Definitions, population: root.Population)
                    .ShouldBeTrue();
            var bundle = new CampBundle(camp: root.Camp, population: root.Population, inventory: inventory,
                    world: root.World, combat: root.Combat);
            InventoryItem[] pile = [.. RunCampLoot.At(inventory: inventory, sourceId: Pile)];
            random.Shuffle(values: pile);
            ImmutableArray<InventoryItem> kept = RunCampLoot.Plan(bundle: bundle, definitions: root.Definitions,
                    survivorId: Carrier, candidates: [.. pile], cargo: []);
            (long[] plain, int tooDeep) = Plain(bundle: bundle, definitions: root.Definitions, pile: pile);
            kept.Select(selector: item => item.Id).ShouldBe(expected: plain, customMessage: $"group {index}");
            bags += tooDeep;
            all += kept.Length == pile.Length ? 1 : 0;
            none += kept.IsEmpty ? 1 : 0;
        }

        bags.ShouldBeGreaterThan(expected: 40);
        all.ShouldBeGreaterThan(expected: 10);
        none.ShouldBeGreaterThan(expected: 0);
    }

    private const string Carrier = "survivor-01";
    private const string Pile = "run.pile.1";

    /// <summary>Picks one item after the other and counts the items that had a cell but no allowed level.</summary>
    private static (long[] kept, int tooDeep) Plain(CampBundle bundle, RunDefinitions definitions,
            InventoryItem[] pile)
    {
        RunInventory inventory = bundle.Inventory;
        ImmutableHashSet<long> cargo = [];
        var kept = new List<long>();
        int tooDeep = 0;
        foreach (InventoryItem item in pile)
        {
            if (RunCampLoot.Full(inventory: inventory, definitions: definitions, survivorId: Carrier))
            {
                break;
            }

            LootPickup? pickup = RunCampLoot.Take(inventory: inventory, definitions: definitions,
                    population: bundle.Population, survivorId: Carrier, itemId: item.Id, cargo: cargo);
            if (pickup is { Whole: true })
            {
                inventory = pickup.Inventory;
                cargo = cargo.Union(other: pickup.Received);
                kept.Add(item: item.Id);
            }
            else if (item.StorageGrid.HasValue && Core.Combat.RunCombatRefill.FreeCarriedCell(inventory: inventory,
                    definitions: definitions, survivorId: Carrier, itemId: item.Id) is not null
                    && RunCampLoot.InSource(inventory: inventory, itemId: item.Id, sourceId: Pile))
            {
                tooDeep++;
            }
        }

        return ([.. kept], tooDeep);
    }

    /// <summary>
    /// Makes a carrier with a backpack and up to two pouches in it, one inside the other, of which the inner one has
    /// the lowest ID and is searched first, and a pile of loose items and filled pouches.
    /// </summary>
    private static RunInventory Loaded(RunDefinitions definitions, Random random)
    {
        var items = new List<InventoryItem>
        {
            Item(definitions: definitions, id: 9, kind: "IT-23", location: new Equipment(
                    survivorId: Carrier, slot: "backpack")),
        };
        int worn = random.Next(maxValue: 3);
        if (worn > 0)
        {
            items.Add(item: Item(definitions: definitions, id: 8, kind: "IT-22", location: Cell(
                    definitions: definitions, kind: "IT-22", container: 9)));
        }

        if (worn > 1)
        {
            items.Add(item: Item(definitions: definitions, id: 7, kind: "IT-22", location: Cell(
                    definitions: definitions, kind: "IT-22", container: 8)));
        }

        long next = 20;
        string[] kinds = ["IT-01", "IT-02", "IT-07", "IT-08", "IT-11", "IT-17", "IT-22"];
        int count = random.Next(minValue: 1, maxValue: 9);
        for (int index = 0; index < count; index++)
        {
            string kind = kinds[random.Next(maxValue: kinds.Length)];
            long id = next++;
            items.Add(item: Item(definitions: definitions, id: id, kind: kind, location: new Ground(
                    pileId: Pile)));
            if (kind is "IT-22" && random.Next(maxValue: 2) == 0)
            {
                string inside = random.Next(maxValue: 2) == 0 ? "IT-01" : "IT-22";
                items.Add(item: Item(definitions: definitions, id: next++, kind: inside,
                        location: Cell(definitions: definitions, kind: inside, container: id)));
            }
        }

        return new RunInventory(items: [.. items], stashGrid: definitions.StashGrid, stashPageCount: 1,
                nextItemId: next);
    }

    private static ContainerCell Cell(RunDefinitions definitions, string kind, long container)
    {
        return RunItemTransfer.Container(definition: definitions.Items[kind], containerId: container, x: 0, y: 0);
    }

    private static InventoryItem Item(RunDefinitions definitions, long id, string kind,
            InventoryLocation location)
    {
        ItemDefinition rule = definitions.Items[kind];
        return new InventoryItem(id: id, definitionId: kind, quantity: 1, condition: rule.MaximumCondition,
                location: location, storageGrid: rule.Storage);
    }
}

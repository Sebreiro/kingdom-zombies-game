using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the lookups of an inventory against a plain walk over all its items: the same items in the same order. The
/// order decides which item a survivor takes, so it is a rule of the game.
/// </summary>
[Trait("Tier", "1")]
public sealed class RunInventoryIndexTests
{
    /// <summary>
    /// For 2 000 random inventories each lookup gives what the plain walk gives. The items lie in slots, also two in
    /// one slot, in packs at any depth, in containers that are missing or hold themselves, in the stash, on the
    /// ground, on corpses and on animals. The ids do not go up in the order of the items.
    /// </summary>
    [Fact]
    public void Lookups_RandomInventories_EqualThePlainWalk()
    {
        var random = new Random(Seed: 4240);
        var depths = new HashSet<int>();
        int empty = 0;
        int lost = 0;
        for (int index = 0; index < 2000; index++)
        {
            RunInventory inventory = Filled(random: random);
            Check(inventory: inventory, name: $"inventory {index}");
            empty += _people.Count(predicate: id => inventory.CarriedBy(survivorId: id).IsEmpty);
            lost += inventory.Items.Count(predicate: item => inventory.PathTo(itemId: item.Id) is null);
            depths.UnionWith(other: inventory.Items.Select(selector: item =>
                    inventory.PathTo(itemId: item.Id)?.Items.Length ?? 0));
        }

        empty.ShouldBeGreaterThan(expected: 100);
        lost.ShouldBeGreaterThan(expected: 100);
        depths.IsSupersetOf(other: [0, 1, 2, 3, 4]).ShouldBeTrue();
    }

    /// <summary>
    /// An inventory that comes from another one answers for its own items, also when somebody asked the old one
    /// before. The old one still answers for the old items.
    /// </summary>
    [Fact]
    public void Lookups_AfterAChange_AnswerForTheNewItems()
    {
        var random = new Random(Seed: 4241);
        for (int index = 0; index < 300; index++)
        {
            RunInventory before = Filled(random: random);
            Check(inventory: before, name: $"before {index}");
            ItemDefinition kind = RunDefinitions.Default.Items["IT-08"];
            foreach (RunInventory after in new[]
            {
                before.WithItems(items: Items(random: random)), before.WithItems(items: []),
                before.WithReferences(references: before.QuickReferences.SetItem(key: (_people[0], 1), value: 1)),
                before.MoveToCorpse(survivorId: _people[0], corpseId: "corpse-9"),
                before.MoveAnimalRemains(animalId: "animal-1", pileId: "pile-9"),
                before.MintStacks(definition: kind, quantity: kind.MaxStack + 1, location: new Equipment(
                        survivorId: _people[1], slot: "belt")),
            })
            {
                Check(inventory: after, name: $"after {index}");
            }

            Check(inventory: before, name: $"still {index}");
        }
    }

    /// <summary>Several threads that ask a fresh inventory at the same time all get complete answers.</summary>
    [Fact]
    public void Lookups_ManyReadersAtOnce_GetCompleteAnswers()
    {
        var random = new Random(Seed: 4242);
        for (int index = 0; index < 300; index++)
        {
            RunInventory inventory = Filled(random: random);
            _ = Parallel.For(fromInclusive: 0, toExclusive: 8, body: reader => Check(inventory: inventory,
                    name: $"inventory {index}, reader {reader}"));
        }
    }

    /// <summary>
    /// Two items with one id are a broken inventory. The search by id gives the first one, and the other lookups still
    /// answer for each item. The inventory says that it has an id twice.
    /// </summary>
    [Fact]
    public void Lookups_OneIdTwice_FindsTheFirstAndSaysSo()
    {
        InventoryItem first = Item(id: 7, location: new Ground(pileId: "pile-1"));
        InventoryItem second = Item(id: 7, location: new Equipment(survivorId: _people[0], slot: "belt"));
        RunInventory inventory = Inventory(items: [first, second]);
        inventory.Find(itemId: 7).ShouldBeSameAs(expected: first);
        inventory.Equipped(survivorId: _people[0], slot: "belt").ShouldBeSameAs(expected: second);
        inventory.RepeatsAnId.ShouldBeTrue();
        for (int time = 0; time < 2; time++)
        {
            inventory.CarriedBy(survivorId: _people[0]).ShouldBe(expected: [second]);
        }

        Inventory(items: [first]).RepeatsAnId.ShouldBeFalse();
    }

    /// <summary>
    /// The rules refuse an inventory in which only one thing is wrong: two stacks of the stash have one id.
    /// </summary>
    [Fact]
    public void Rules_OneIdTwice_RefuseTheInventory()
    {
        FoundationSession session = CampSafetyTests.Camp();
        RunInventory right = session.Inventory;
        right.IsValidFor(definitions: session.Definitions, population: session.Population).ShouldBeTrue();
        InventoryItem[] stacks = [.. right.InStash.Where(predicate: item => item.StorageGrid is null).Take(count: 2)];
        RunInventory wrong = right.WithItems(items: right.Items.Replace(oldValue: stacks[1],
                newValue: new InventoryItem(id: stacks[0].Id, definitionId: stacks[1].DefinitionId,
                        quantity: stacks[1].Quantity, condition: stacks[1].Condition, location: stacks[1].Location,
                        storageGrid: null)));
        wrong.IsValidFor(definitions: session.Definitions, population: session.Population).ShouldBeFalse();
    }

    // The last one never has anything.
    private static readonly string[] _people = ["survivor-01", "survivor-02", "survivor-10", "SURVIVOR-01", "nobody"];

    private static readonly string[] _slots = ["left-hand", "right-hand", "belt", "backpack"];

    /// <summary>Compares every lookup of the inventory with a plain walk over its items.</summary>
    private static void Check(RunInventory inventory, string name)
    {
        ImmutableArray<InventoryItem> items = inventory.Items;
        for (long id = -1; id <= items.Length + 2; id++)
        {
            inventory.Find(itemId: id).ShouldBeSameAs(expected: Plain(items: items, id: id), customMessage: name);
            Same(actual: inventory.PathTo(itemId: id)?.Items, expected: Path(items: items, id: id)).ShouldBeTrue(
                    customMessage: $"{name}, path of {id}");
        }

        foreach (string survivor in _people)
        {
            foreach (string slot in _slots.Append(element: "none"))
            {
                inventory.Equipped(survivorId: survivor, slot: slot).ShouldBeSameAs(expected: items.FirstOrDefault(
                        predicate: item => item.Location is Equipment held && Is(left: held.SurvivorId,
                                right: survivor) && Is(left: held.Slot, right: slot)), customMessage: name);
            }

            InventoryItem[] carried = [.. items.Where(predicate: item => Path(items: items, id: item.Id)
                    ?[^1].Location is Equipment held && Is(left: held.SurvivorId, right: survivor))];
            Same(actual: inventory.CarriedBy(survivorId: survivor), expected: carried).ShouldBeTrue(
                    customMessage: $"{name}, things of {survivor}");
        }
    }

    private static bool Same(IEnumerable<InventoryItem>? actual, IEnumerable<InventoryItem>? expected)
    {
        return actual is null || expected is null ? actual is null && expected is null
                : actual.SequenceEqual(second: expected, comparer: ReferenceEqualityComparer.Instance);
    }

    private static bool Is(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static InventoryItem? Plain(ImmutableArray<InventoryItem> items, long id)
    {
        return items.FirstOrDefault(predicate: item => item.Id == id);
    }

    /// <summary>
    /// Walks from the item to its outermost container; null for an unknown id, a missing container and a ring.
    /// </summary>
    private static List<InventoryItem>? Path(ImmutableArray<InventoryItem> items, long id)
    {
        List<InventoryItem> path = [];
        InventoryItem? current = Plain(items: items, id: id);
        while (current is not null && !path.Contains(item: current))
        {
            path.Add(item: current);
            if (current.Location is not ContainerCell cell)
            {
                return path;
            }

            current = Plain(items: items, id: cell.ContainerId);
        }

        return null;
    }

    private static RunInventory Filled(Random random)
    {
        return Inventory(items: Items(random: random));
    }

    private static RunInventory Inventory(ImmutableArray<InventoryItem> items)
    {
        return new RunInventory(items: items, stashGrid: new GridSize(width: 10, height: 6), stashPageCount: 1,
                nextItemId: items.Length + 1);
    }

    /// <summary>Makes up to 40 items with the ids from 1 in a random order.</summary>
    private static ImmutableArray<InventoryItem> Items(Random random)
    {
        int count = random.Next(maxValue: 41);
        long[] ids = [.. Enumerable.Range(start: 1, count: count).Select(selector: id => (long)id)];
        random.Shuffle(values: ids);
        return [.. ids.Select(selector: id => Item(id: id, location: Place(random: random, count: count)))];
    }

    private static InventoryItem Item(long id, InventoryLocation location)
    {
        return new InventoryItem(id: id, definitionId: "IT-08", quantity: 1, condition: null, location: location,
                storageGrid: null);
    }

    private static InventoryLocation Place(Random random, int count)
    {
        var square = new GridSize(width: 1, height: 1);
        string slot = _slots[random.Next(maxValue: _slots.Length)];
        return random.Next(maxValue: 10) switch
        {
            0 or 1 or 2 => new Equipment(survivorId: _people[random.Next(maxValue: _people.Length - 1)], slot: slot),
            3 => new StashCell(page: 0, x: 0, y: 0, rotated: false, footprint: square),
            4 => new Ground(pileId: "pile-1"),
            5 => new CorpseEquipment(corpseId: _people[0], slot: slot),
            6 => new AnimalBody(animalId: "animal-1"),
            _ => new ContainerCell(containerId: random.Next(minValue: 1, maxValue: count + 3), x: 0, y: 0,
                    rotated: false, footprint: square),
        };
    }
}

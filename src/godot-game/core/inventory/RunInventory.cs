using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Inventory;

/// <summary>Owns each item instance and its one location within the run.</summary>
internal sealed class RunInventory
{
    internal RunInventory(ImmutableArray<InventoryItem> items, GridSize stashGrid, int stashPageCount,
            long nextItemId, ImmutableDictionary<(string survivor, int slot), long>? quickReferences = null,
            RunSavedLayout? savedLayout = null)
    {
        Items = items;
        StashGrid = stashGrid;
        StashPageCount = stashPageCount;
        NextItemId = nextItemId;
        QuickReferences = quickReferences ?? [];
        SavedLayout = savedLayout;
    }

    internal ImmutableArray<InventoryItem> Items { get; }
    internal GridSize StashGrid { get; }
    internal int StashPageCount { get; }
    internal long NextItemId { get; }
    internal ImmutableDictionary<(string survivor, int slot), long> QuickReferences { get; }
    internal RunSavedLayout? SavedLayout { get; }

    /// <summary>Gets the items that lie directly in a stash cell, in the order of <see cref="Items"/>.</summary>
    internal ImmutableArray<InventoryItem> InStash => Index.InStash;

    /// <summary>Gets of each kind the two empty items in the stash that are in the best condition.</summary>
    internal ImmutableArray<InventoryItem> BestInStash => Index.BestInStash;

    /// <summary>Is true when two items have one ID, which only an unchecked candidate can have.</summary>
    internal bool RepeatsAnId => Index.RepeatsAnId;

    internal static RunInventory Create(RunDefinitions definitions, RunPopulation population)
    {
        return population.CreateInitialInventory(definitions: definitions);
    }

    internal InventoryItem? Find(long itemId)
    {
        return Index.Find(itemId: itemId);
    }

    internal InventoryItem? Equipped(string survivorId, string slot)
    {
        return Index.Equipped(place: new Equipment(survivorId: survivorId, slot: slot));
    }

    internal ItemPath? PathTo(long itemId)
    {
        return Index.PathTo(itemId: itemId);
    }

    internal ImmutableArray<InventoryItem> CarriedBy(string survivorId)
    {
        return Index.CarriedBy(survivorId: survivorId);
    }

    /// <summary>Gets every item at any depth of the corpse or pile, in ascending ID.</summary>
    internal ImmutableArray<InventoryItem> LootOf(string id)
    {
        return Index.LootOf(sourceId: id);
    }

    /// <summary>Is true when an item lies directly in the container.</summary>
    internal bool IsFilled(long containerId)
    {
        return Index.IsFilled(containerId: containerId);
    }

    /// <summary>Gets the items that lie directly in the container, in the order of <see cref="Items"/>.</summary>
    internal IEnumerable<InventoryItem> InContainer(long containerId)
    {
        return Index.InContainer(containerId: containerId);
    }

    /// <summary>
    /// Is true when the inventory keeps every rule for these people. The rules read only who is alive, and the items
    /// never change, so the last answer holds until somebody dies or joins.
    /// </summary>
    internal bool IsValidFor(RunDefinitions definitions, RunPopulation population)
    {
        Tuple<RunDefinitions, RunPopulation, bool>? known = _checked;
        if (known is null || !ReferenceEquals(objA: known.Item1, objB: definitions)
                || !SameLiving(first: known.Item2, second: population))
        {
            known = Tuple.Create(item1: definitions, item2: population, item3: RunInventoryRules.IsValid(
                    inventory: this, definitions: definitions, population: population));
            _checked = known;
        }

        return known.Item3;
    }

    /// <summary>
    /// Gives the inventory after an edit of its items. This is the one way for each edit, so a thing of an older save
    /// takes the present rules when it is touched (<see cref="RunSavedLayout.Resettled"/>).
    /// </summary>
    internal RunInventory WithItems(ImmutableArray<InventoryItem> items, long? nextItemId = null,
            int? stashPageCount = null)
    {
        (ImmutableArray<InventoryItem> settled, GridSize stash, RunSavedLayout? layout) =
                SavedLayout?.Resettled(before: this, items: items) ?? (items, StashGrid, null);
        return new RunInventory(items: settled, stashGrid: stash, stashPageCount: stashPageCount ?? StashPageCount,
                nextItemId: nextItemId ?? NextItemId, quickReferences: QuickReferences, savedLayout: layout);
    }

    internal RunInventory WithReferences(ImmutableDictionary<(string survivor, int slot), long> references)
    {
        var changed = new RunInventory(items: Items, stashGrid: StashGrid, stashPageCount: StashPageCount,
                nextItemId: NextItemId, quickReferences: references, savedLayout: SavedLayout);
        changed._index = _index;
        return changed;
    }

    internal RunInventory MoveToCorpse(string survivorId, string corpseId)
    {
        ImmutableArray<InventoryItem> items = [.. Items.Select(selector: item =>
                item.Location is Equipment equipment && StringComparer.Ordinal.Equals(
                        x: equipment.SurvivorId, y: survivorId)
                        ? item with { Location = new CorpseEquipment(corpseId: corpseId, slot: equipment.Slot) }
                        : item)];
        return Enumerable.SequenceEqual(first: items, second: Items) ? this : WithItems(items: items);
    }

    /// <summary>
    /// Takes every item out of the run that one of the survivors wears or carries at any depth. All other items keep
    /// their instances and their order, and no ID is given out again. The same inventory comes back when they carry
    /// nothing.
    /// </summary>
    internal RunInventory WithoutCarriedBy(IReadOnlyCollection<string> survivorIds)
    {
        ArgumentNullException.ThrowIfNull(argument: survivorIds);
        var gone = survivorIds.SelectMany(selector: id => CarriedBy(survivorId: id)).Select(selector: item => item.Id)
                .ToHashSet();
        return gone.Count == 0 ? this : WithItems(items: Items.RemoveAll(match: item => gone.Contains(item: item.Id)));
    }

    /// <summary>
    /// Mints new items of one definition at one location that is not a grid cell: full stacks and a final remainder,
    /// numbered from <see cref="NextItemId"/>. It throws before building anything, so this instance never changes.
    /// </summary>
    internal RunInventory MintStacks(ItemDefinition definition, int quantity, InventoryLocation location)
    {
        ArgumentNullException.ThrowIfNull(argument: definition);
        ArgumentNullException.ThrowIfNull(argument: location);
        ArgumentOutOfRangeException.ThrowIfLessThan(value: quantity, other: 1);
        if (location is GridCell)
        {
            throw new ArgumentException(message: "RUN_INVENTORY_MINT_GRID", paramName: nameof(location));
        }

        int stacks = ((quantity - 1) / definition.MaxStack) + 1;
        long next = checked(NextItemId + stacks);
        var items = Items.ToBuilder();
        for (int index = 0; index < stacks; index++)
        {
            items.Add(item: new InventoryItem(id: NextItemId + index, definitionId: definition.Id,
                    quantity: Math.Min(val1: definition.MaxStack, val2: quantity - (index * definition.MaxStack)),
                    condition: definition.MaximumCondition, location: location, storageGrid: definition.Storage));
        }

        return WithItems(items: items.ToImmutable(), nextItemId: next);
    }

    /// <summary>Moves every item a dead animal owned, unchanged, to the ground pile that marks its remains.</summary>
    internal RunInventory MoveAnimalRemains(string animalId, string pileId)
    {
        ImmutableArray<InventoryItem> items = [.. Items.Select(selector: item =>
                item.Location is AnimalBody body && StringComparer.Ordinal.Equals(x: body.AnimalId, y: animalId)
                        ? item with { Location = new Ground(pileId: pileId) }
                        : item)];
        return Enumerable.SequenceEqual(first: items, second: Items) ? this : WithItems(items: items);
    }

    internal bool HasLoot(string id)
    {
        return Index.HasLoot(sourceId: id);
    }

    private Tuple<RunDefinitions, RunPopulation, bool>? _checked;
    private ItemIndex? _index;

    /// <summary>
    /// Gets the lookup tables of <see cref="Items"/>, built on first use. The items never change, so the tables never
    /// go stale, and two threads that build them at the same time get equal answers.
    /// </summary>
    private ItemIndex Index => _index ??= new ItemIndex(items: Items);

    private static bool SameLiving(RunPopulation first, RunPopulation second)
    {
        return ReferenceEquals(objA: first, objB: second) || Living(population: first).SequenceEqual(
                second: Living(population: second), comparer: StringComparer.Ordinal);
    }

    private static IEnumerable<string> Living(RunPopulation population)
    {
        return population.Survivors.Where(predicate: survivor => survivor.Health > 0)
                .Select(selector: survivor => survivor.Id);
    }
}

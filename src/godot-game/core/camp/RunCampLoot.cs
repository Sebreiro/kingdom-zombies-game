using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Loot sources, real pickups and fit planning shared by hunting and hauling (spec R06 and R15): an item moves from its
/// corpse or pile only through the delivered transfers, merges only into the carrier's cargo stacks, never mints or
/// deletes an item, and the 16 kg return threshold reads the delivered load weight (C-08 single authority).
/// </summary>
internal static class RunCampLoot
{
    /// <summary>Gets the outermost location of the item's path, or null when the item or its path is missing.</summary>
    internal static RunInventory.Location? Root(RunInventory inventory, long itemId)
    {
        return inventory.PathTo(itemId: itemId)?.Root;
    }

    /// <summary>Is true when the item lies at any depth of the pile or corpse with that ID (ordinal).</summary>
    internal static bool InSource(RunInventory inventory, long itemId, string sourceId)
    {
        return Root(inventory: inventory, itemId: itemId) switch
        {
            RunInventory.Ground ground => StringComparer.Ordinal.Equals(x: ground.PileId, y: sourceId),
            RunInventory.CorpseEquipment corpse => StringComparer.Ordinal.Equals(x: corpse.CorpseId, y: sourceId),
            _ => false,
        };
    }

    /// <summary>Is true when the item lies at any depth of some pile or corpse.</summary>
    internal static bool InAnySource(RunInventory inventory, long itemId)
    {
        return Root(inventory: inventory, itemId: itemId) is RunInventory.Ground or RunInventory.CorpseEquipment;
    }

    /// <summary>Gets every loot source (corpse and pile anchors, carcasses too) in ordinal ID order.</summary>
    internal static ImmutableArray<RunWorld.Anchor> Sources(RunWorld world)
    {
        return [.. world.Anchors.Where(predicate: anchor => anchor.Kind is RunWorld.Access.Corpse
                or RunWorld.Access.Pile).OrderBy(keySelector: anchor => anchor.Id, comparer: StringComparer.Ordinal)];
    }

    /// <summary>
    /// Gets the item's DT-07 hauling category from configuration, the first matching rule winning: broken gear at
    /// Condition 0, money, ammunition, usable combat gear (a weapon or armor), food, containers (a storage item worn on
    /// the belt or backpack slot or carried with no slot) and clothing otherwise.
    /// </summary>
    internal static string Category(RunDefinitions definitions, RunInventory.Item item)
    {
        string id = item.DefinitionId;
        if (item.Condition == 0)
        {
            return "broken-gear";
        }

        if (StringComparer.Ordinal.Equals(x: id, y: definitions.Camp.Jobs.MoneyItemId))
        {
            return "money";
        }

        if (RunCombatRefill.IsArrow(item: item))
        {
            return "ammunition";
        }

        if (definitions.Combat.Weapons.ContainsKey(key: id) || definitions.Combat.ArmorByItem.ContainsKey(key: id))
        {
            return "usable-combat-gear";
        }

        if (definitions.Food.ContainsKey(key: id))
        {
            return "food";
        }

        RunDefinitions.Item rule = definitions.Items[id];
        return rule.Storage.HasValue && rule.Slot is null or "belt" or "backpack" ? "containers" : "clothing";
    }

    /// <summary>Gets the index of the item's category in the configured priority, or its length when absent.</summary>
    internal static int Rank(RunDefinitions definitions, RunInventory.Item item)
    {
        ImmutableArray<string> priority = definitions.Camp.Jobs.Hauling.Priority;
        int index = priority.IndexOf(item: Category(definitions: definitions, item: item),
                equalityComparer: StringComparer.Ordinal);
        return index < 0 ? priority.Length : index;
    }

    /// <summary>Gets the source's unclaimed items at any depth, ordered by category rank, then ID.</summary>
    internal static ImmutableArray<RunInventory.Item> Available(RunInventory inventory, RunDefinitions definitions,
            RunCampPeople.State people, string sourceId)
    {
        return [.. At(inventory: inventory, sourceId: sourceId)
                .Where(predicate: item => !Claimed(inventory: inventory, people: people, itemId: item.Id))
                .OrderBy(keySelector: item => Rank(definitions: definitions, item: item))
                .ThenBy(keySelector: item => item.Id)];
    }

    /// <summary>Gets every item at any depth of the source, in ascending ID.</summary>
    internal static ImmutableArray<RunInventory.Item> At(RunInventory inventory, string sourceId)
    {
        return [.. inventory.Items.Where(predicate: item => InSource(inventory: inventory, itemId: item.Id,
                sourceId: sourceId)).OrderBy(keySelector: item => item.Id)];
    }

    /// <summary>
    /// Is true when the item, one of its ancestors or one of its descendants holds a reservation, so another carrier
    /// leaves it alone.
    /// </summary>
    internal static bool Claimed(RunInventory inventory, RunCampPeople.State people, long itemId)
    {
        if (people.Reservations.IsDefaultOrEmpty)
        {
            return false;
        }

        HashSet<long> reserved = [.. people.Reservations.Select(selector: row => row.ItemId)];
        if (inventory.PathTo(itemId: itemId) is { } path
                && path.Items.Any(predicate: step => reserved.Contains(item: step.Id)))
        {
            return true;
        }

        return reserved.Any(predicate: id => inventory.PathTo(itemId: id)?.Items
                .Any(predicate: step => step.Id == itemId) == true);
    }

    /// <summary>
    /// Is true when the survivor's delivered load weight is at or above the DT-07 return threshold (16 kg), compared
    /// in exact decimals; this is the single inclusive return rule.
    /// </summary>
    internal static bool Full(RunInventory inventory, RunDefinitions definitions, string survivorId)
    {
        return RunLocomotion.Load(inventory: inventory, definitions: definitions, survivorId: survivorId).Weight
                >= definitions.Camp.Jobs.Hauling.ReturnKilograms;
    }

    /// <summary>
    /// Picks one item from its corpse or pile into the survivor's carried storage: a stackable item without a grid
    /// first merges into the survivor's cargo stacks of the same definition and Condition (ascending ID, never a
    /// personal stack), then any remainder moves whole into the first free carried cell with its descendants. A move
    /// that breaks the inventory rules is dropped while a valid merge is kept. Null when nothing moved; nothing is
    /// minted or deleted.
    /// </summary>
    internal static Pickup? Take(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, long itemId, ImmutableHashSet<long> cargo)
    {
        if (inventory.PathTo(itemId: itemId) is not { } path
                || path.Root is not (RunInventory.Ground or RunInventory.CorpseEquipment))
        {
            return null;
        }

        (RunInventory merged, ImmutableArray<long> received) = MergeIntoCargo(inventory: inventory,
                definitions: definitions, population: population, survivorId: survivorId, item: path.Item,
                cargo: cargo);
        if (merged.Find(itemId: itemId) is null)
        {
            return new Pickup(inventory: merged, received: received, whole: true);
        }

        RunInventory? moved = RunCombatRefill.FreeCarriedCell(inventory: merged, definitions: definitions,
                survivorId: survivorId, itemId: itemId) is { } cell ? RunItemTransfer.Move(inventory: merged,
                        expected: merged.PathTo(itemId: itemId), destination: cell) : null;
        if (moved is not null && RunInventoryRules.IsValid(inventory: moved, definitions: definitions,
                population: population))
        {
            return new Pickup(inventory: moved, received: received.Add(item: itemId), whole: true);
        }

        return received.IsEmpty ? null : new Pickup(inventory: merged, received: received, whole: false);
    }

    /// <summary>
    /// Simulates pickups of the candidates in the given order on the bundle inventory: it stops once the load is
    /// full, keeps each candidate that would leave its source whole and skips one that does not fit. The kept items
    /// are what the survivor would actually carry (AC-25).
    /// </summary>
    internal static ImmutableArray<RunInventory.Item> Plan(RunCamp.Bundle bundle, RunDefinitions definitions,
            string survivorId, ImmutableArray<RunInventory.Item> candidates, ImmutableHashSet<long> cargo)
    {
        RunInventory inventory = bundle.Inventory;
        ImmutableArray<RunInventory.Item>.Builder kept = ImmutableArray.CreateBuilder<RunInventory.Item>();
        foreach (RunInventory.Item candidate in candidates)
        {
            if (Full(inventory: inventory, definitions: definitions, survivorId: survivorId))
            {
                break;
            }

            if (Take(inventory: inventory, definitions: definitions, population: bundle.Population,
                    survivorId: survivorId, itemId: candidate.Id, cargo: cargo) is { Whole: true } pickup)
            {
                inventory = pickup.Inventory;
                cargo = cargo.Union(other: pickup.Received);
                kept.Add(item: candidate);
            }
        }

        return kept.ToImmutable();
    }

    /// <summary>
    /// Picks the survivor's reserved items at its source in the given order while its load is below the return
    /// threshold: each pickup appends its received IDs to the cargo (distinct), an item that is gone or does not fit
    /// stays where it is, and every reservation the survivor holds is released afterwards. The same bundle comes back
    /// when nothing changes.
    /// </summary>
    internal static (RunCamp.Bundle bundle, ImmutableArray<long> cargo) Collect(RunCamp.Bundle bundle,
            RunDefinitions definitions, string survivorId, IEnumerable<long> itemIds, ImmutableArray<long> cargo)
    {
        RunInventory inventory = bundle.Inventory;
        List<long> carried = [.. cargo];
        foreach (long id in itemIds)
        {
            if (Full(inventory: inventory, definitions: definitions, survivorId: survivorId))
            {
                break;
            }

            if (Take(inventory: inventory, definitions: definitions, population: bundle.Population,
                    survivorId: survivorId, itemId: id, cargo: [.. carried]) is { } pickup)
            {
                inventory = pickup.Inventory;
                carried.AddRange(collection: pickup.Received.Where(predicate: received =>
                        !carried.Contains(item: received)));
            }
        }

        RunCampPeople.State people = bundle.Camp.People.Release(survivorId: survivorId);
        RunCamp.Bundle result = ReferenceEquals(objA: inventory, objB: bundle.Inventory) ? bundle
                : bundle.WithInventory(inventory: inventory);
        result = ReferenceEquals(objA: people, objB: bundle.Camp.People) ? result
                : result.WithCamp(camp: result.Camp.WithPeople(people: people));
        return (result, carried.Count == cargo.Length ? cargo : [.. carried]);
    }

    private static (RunInventory inventory, ImmutableArray<long> received) MergeIntoCargo(RunInventory inventory,
            RunDefinitions definitions, RunPopulation population, string survivorId, RunInventory.Item item,
            ImmutableHashSet<long> cargo)
    {
        RunDefinitions.Item rule = definitions.Items[item.DefinitionId];
        if (rule.MaxStack <= 1 || item.StorageGrid.HasValue || cargo.IsEmpty)
        {
            return (inventory, []);
        }

        RunInventory merged = inventory;
        ImmutableArray<long>.Builder received = ImmutableArray.CreateBuilder<long>();
        foreach (RunInventory.Item stack in inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: stack => cargo.Contains(item: stack.Id) && stack.Id != item.Id
                        && StringComparer.Ordinal.Equals(x: stack.DefinitionId, y: item.DefinitionId)
                        && stack.Condition == item.Condition && stack.Quantity < rule.MaxStack)
                .OrderBy(keySelector: stack => stack.Id))
        {
            if (merged.Find(itemId: item.Id) is null)
            {
                break;
            }

            if (RunItemTransfer.Merge(inventory: merged, definitions: definitions,
                    expectedSource: merged.PathTo(itemId: item.Id), expectedDestination: merged.PathTo(
                            itemId: stack.Id)) is { } next)
            {
                merged = next;
                received.Add(item: stack.Id);
            }
        }

        return received.Count == 0 || !RunInventoryRules.IsValid(inventory: merged, definitions: definitions,
                population: population) ? (inventory, []) : (merged, received.ToImmutable());
    }

    /// <summary>One pickup's result: the inventory, the carried IDs that received units, and whether it left.</summary>
    internal sealed record Pickup
    {
        /// <summary>Creates a pickup result.</summary>
        internal Pickup(RunInventory inventory, ImmutableArray<long> received, bool whole)
        {
            Inventory = inventory;
            Received = received;
            Whole = whole;
        }

        /// <summary>Gets the inventory after the pickup.</summary>
        internal RunInventory Inventory { get; }

        /// <summary>Gets the cargo stacks merged into, then the moved item ID when it moved.</summary>
        internal ImmutableArray<long> Received { get; }

        /// <summary>Gets whether the item left its source.</summary>
        internal bool Whole { get; }
    }
}

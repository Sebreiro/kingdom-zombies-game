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
    internal static InventoryLocation? Root(RunInventory inventory, long itemId)
    {
        return inventory.PathTo(itemId: itemId)?.Root;
    }

    /// <summary>Is true when the item lies at any depth of the pile or corpse with that ID (ordinal).</summary>
    internal static bool InSource(RunInventory inventory, long itemId, string sourceId)
    {
        return SourceOf(inventory: inventory, itemId: itemId) is { } id
                && StringComparer.Ordinal.Equals(x: id, y: sourceId);
    }

    /// <summary>Gets the ID of the pile or corpse that holds the item at any depth, or null.</summary>
    internal static string? SourceOf(RunInventory inventory, long itemId)
    {
        return Root(inventory: inventory, itemId: itemId) switch
        {
            Ground ground => ground.PileId,
            CorpseEquipment corpse => corpse.CorpseId,
            _ => null,
        };
    }

    /// <summary>Is true when the item lies at any depth of some pile or corpse.</summary>
    internal static bool InAnySource(RunInventory inventory, long itemId)
    {
        return Root(inventory: inventory, itemId: itemId) is Ground or CorpseEquipment;
    }

    /// <summary>Gets every loot source (corpse and pile anchors, carcasses too) in ordinal ID order.</summary>
    internal static ImmutableArray<WorldAnchor> Sources(RunWorld world)
    {
        return [.. world.Anchors.Where(predicate: anchor => anchor.Kind is WorldAccess.Corpse
                or WorldAccess.Pile).OrderBy(keySelector: anchor => anchor.Id, comparer: StringComparer.Ordinal)];
    }

    /// <summary>
    /// Gets the loot source with that ID (ordinal), or null. Anchor IDs are unique, so the first match is the only one
    /// and a hauler that knows its source needs no sorted list.
    /// </summary>
    internal static WorldAnchor? SourceAt(RunWorld world, string sourceId)
    {
        foreach (WorldAnchor anchor in world.Anchors)
        {
            if (anchor.Kind is WorldAccess.Corpse or WorldAccess.Pile
                    && StringComparer.Ordinal.Equals(x: anchor.Id, y: sourceId))
            {
                return anchor;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the item's DT-07 hauling category from configuration, the first matching rule winning: broken gear at
    /// Condition 0, money, ammunition, usable combat gear (a weapon, armor or a shield), food, containers (a storage
    /// item worn on the belt or backpack slot or carried with no slot) and clothing otherwise.
    /// </summary>
    internal static string Category(RunDefinitions definitions, InventoryItem item)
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

        if (definitions.Combat.Weapons.ContainsKey(key: id) || definitions.Combat.ArmorByItem.ContainsKey(key: id)
                || definitions.Combat.ShieldByItem.ContainsKey(key: id))
        {
            return "usable-combat-gear";
        }

        if (definitions.Food.ContainsKey(key: id))
        {
            return "food";
        }

        ItemDefinition rule = definitions.Items[id];
        return rule.Storage.HasValue && rule.Slot is null or "belt" or "backpack" ? "containers" : "clothing";
    }

    /// <summary>Gets the index of the item's category in the configured priority, or its length when absent.</summary>
    internal static int Rank(RunDefinitions definitions, InventoryItem item)
    {
        ImmutableArray<string> priority = definitions.Camp.Jobs.Hauling.Priority;
        int index = priority.IndexOf(item: Category(definitions: definitions, item: item),
                equalityComparer: StringComparer.Ordinal);
        return index < 0 ? priority.Length : index;
    }

    /// <summary>
    /// Gets the source's unclaimed items at any depth, ordered by category rank, then ID. It resolves the reservations
    /// once for all items, by the rule of <see cref="Claimed(RunInventory, CampPeopleState, long)"/>.
    /// </summary>
    internal static ImmutableArray<InventoryItem> Available(RunInventory inventory, RunDefinitions definitions,
            CampPeopleState people, string sourceId)
    {
        return Available(inventory: inventory, definitions: definitions, claims: Claims(inventory: inventory,
                people: people), sourceId: sourceId);
    }

    /// <summary>Gets the source's unclaimed items like the other overload, for resolved reservations.</summary>
    internal static ImmutableArray<InventoryItem> Available(RunInventory inventory, RunDefinitions definitions,
            (HashSet<long> reserved, HashSet<long> holding) claims, string sourceId)
    {
        return [.. At(inventory: inventory, sourceId: sourceId)
                .Where(predicate: item => !Claimed(inventory: inventory, claims: claims, itemId: item.Id))
                .OrderBy(keySelector: item => Rank(definitions: definitions, item: item))
                .ThenBy(keySelector: item => item.Id)];
    }

    /// <summary>Gets every item at any depth of the source, in ascending ID.</summary>
    internal static ImmutableArray<InventoryItem> At(RunInventory inventory, string sourceId)
    {
        return inventory.LootOf(id: sourceId);
    }

    /// <summary>
    /// Is true when the item, one of its ancestors or one of its descendants holds a reservation, so another carrier
    /// leaves it alone.
    /// </summary>
    internal static bool Claimed(RunInventory inventory, CampPeopleState people, long itemId)
    {
        return Claimed(inventory: inventory, claims: Claims(inventory: inventory, people: people), itemId: itemId);
    }

    /// <summary>
    /// Resolves the reservations: the reserved item IDs, and the IDs of these items and of every container around them.
    /// </summary>
    internal static (HashSet<long> reserved, HashSet<long> holding) Claims(RunInventory inventory,
            CampPeopleState people)
    {
        if (people.Reservations.IsDefaultOrEmpty)
        {
            return ([], []);
        }

        HashSet<long> reserved = [.. people.Reservations.Select(selector: row => row.ItemId)];
        return (reserved, [.. reserved.Select(selector: id => inventory.PathTo(itemId: id)).OfType<ItemPath>()
                .SelectMany(selector: path => path.Items).Select(selector: item => item.Id)]);
    }

    /// <summary>Answers <see cref="Claimed(RunInventory, CampPeopleState, long)"/> for resolved reservations.</summary>
    internal static bool Claimed(RunInventory inventory, (HashSet<long> reserved, HashSet<long> holding) claims,
            long itemId)
    {
        return claims.reserved.Count > 0 && (claims.holding.Contains(item: itemId)
                || inventory.PathTo(itemId: itemId) is { } path
                        && path.Items.Any(predicate: step => claims.reserved.Contains(item: step.Id)));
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
    /// minted or deleted. Without the check of a move the caller must check the result.
    /// </summary>
    internal static LootPickup? Take(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, long itemId, ImmutableHashSet<long> cargo, bool check = true)
    {
        if (inventory.PathTo(itemId: itemId) is not { } path
                || path.Root is not (Ground or CorpseEquipment))
        {
            return null;
        }

        (RunInventory merged, ImmutableArray<long> received) = MergeIntoCargo(inventory: inventory,
                definitions: definitions, population: population, survivorId: survivorId, item: path.Item,
                cargo: cargo);
        if (merged.Find(itemId: itemId) is null)
        {
            return new LootPickup(inventory: merged, received: received, whole: true);
        }

        RunInventory? moved = RunCombatRefill.FreeCarriedCell(inventory: merged, definitions: definitions,
                survivorId: survivorId, itemId: itemId) is { } cell ? RunItemTransfer.Move(inventory: merged,
                        expected: merged.PathTo(itemId: itemId), destination: cell) : null;
        if (moved is not null && (!check || RunInventoryRules.IsValid(inventory: moved, definitions: definitions,
                population: population)))
        {
            return new LootPickup(inventory: moved, received: received.Add(item: itemId), whole: true);
        }

        return received.IsEmpty ? null : new LootPickup(inventory: merged, received: received, whole: false);
    }

    /// <summary>
    /// Simulates pickups of the candidates in the given order on the bundle inventory: it stops once the load is
    /// full, keeps each candidate that would leave its source whole and skips one that does not fit. The kept items
    /// are what the survivor would actually carry (AC-25). A pickup only adds to what the survivor carries, so an item
    /// at a forbidden place stays there. When the inventory is valid after the last pickup, it was valid after each
    /// one. So one check is enough, and only a refused plan is made again with a check of each pickup.
    /// </summary>
    internal static ImmutableArray<InventoryItem> Plan(CampBundle bundle, RunDefinitions definitions,
            string survivorId, ImmutableArray<InventoryItem> candidates, ImmutableHashSet<long> cargo)
    {
        (ImmutableArray<InventoryItem> kept, RunInventory filled) = Pickups(bundle: bundle, definitions: definitions,
                survivorId: survivorId, candidates: candidates, cargo: cargo, check: false);
        return ReferenceEquals(objA: filled, objB: bundle.Inventory) || RunInventoryRules.IsValid(inventory: filled,
                definitions: definitions, population: bundle.Population) ? kept : Pickups(bundle: bundle,
                        definitions: definitions, survivorId: survivorId, candidates: candidates, cargo: cargo,
                        check: true).kept;
    }

    /// <summary>
    /// Picks the survivor's reserved items at its source in the given order while its load is below the return
    /// threshold: each pickup appends its received IDs to the cargo (distinct), an item that is gone or does not fit
    /// stays where it is, and every reservation the survivor holds is released afterwards. The same bundle comes back
    /// when nothing changes.
    /// </summary>
    internal static (CampBundle bundle, ImmutableArray<long> cargo) Collect(CampBundle bundle,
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

        CampPeopleState people = bundle.Camp.People.Release(survivorId: survivorId);
        CampBundle result = ReferenceEquals(objA: inventory, objB: bundle.Inventory) ? bundle
                : bundle.WithInventory(inventory: inventory);
        result = ReferenceEquals(objA: people, objB: bundle.Camp.People) ? result
                : result.WithCamp(camp: result.Camp.WithPeople(people: people));
        return (result, carried.Count == cargo.Length ? cargo : [.. carried]);
    }

    /// <summary>
    /// Picks the candidates one after the other until the load is full, and gives the items that left their source
    /// whole and the inventory after them.
    /// </summary>
    private static (ImmutableArray<InventoryItem> kept, RunInventory filled) Pickups(CampBundle bundle,
            RunDefinitions definitions, string survivorId, ImmutableArray<InventoryItem> candidates,
            ImmutableHashSet<long> cargo, bool check)
    {
        RunInventory inventory = bundle.Inventory;
        ImmutableArray<InventoryItem>.Builder kept = ImmutableArray.CreateBuilder<InventoryItem>();
        foreach (InventoryItem candidate in candidates)
        {
            if (Full(inventory: inventory, definitions: definitions, survivorId: survivorId))
            {
                break;
            }

            if (Take(inventory: inventory, definitions: definitions, population: bundle.Population,
                    survivorId: survivorId, itemId: candidate.Id, cargo: cargo, check: check)
                    is { Whole: true } pickup)
            {
                inventory = pickup.Inventory;
                cargo = cargo.Union(other: pickup.Received);
                kept.Add(item: candidate);
            }
        }

        return (kept.ToImmutable(), inventory);
    }

    private static (RunInventory inventory, ImmutableArray<long> received) MergeIntoCargo(RunInventory inventory,
            RunDefinitions definitions, RunPopulation population, string survivorId, InventoryItem item,
            ImmutableHashSet<long> cargo)
    {
        ItemDefinition rule = definitions.Items[item.DefinitionId];
        if (rule.MaxStack <= 1 || item.StorageGrid.HasValue || cargo.IsEmpty)
        {
            return (inventory, []);
        }

        RunInventory merged = inventory;
        ImmutableArray<long>.Builder received = ImmutableArray.CreateBuilder<long>();
        foreach (InventoryItem stack in inventory.CarriedBy(survivorId: survivorId)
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
}

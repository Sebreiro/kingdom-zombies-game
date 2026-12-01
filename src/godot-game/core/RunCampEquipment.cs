using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>
/// Pure NPC equipment rules (07-15, R11, NPC-04): the DT-07 ranking of hand weapons by role, protection by DT-05
/// reduction and storage by grid area, the planned changes of one decision, and their container-preserving execution.
/// Every transfer is a delivered RunItemTransfer or RunStash operation checked with IsValid; nothing is created or
/// deleted and nothing here publishes.
/// </summary>
internal static class RunCampEquipment
{
    /// <summary>
    /// Plans one decision's changes: hands first, then protection slots, then storage slots, each in
    /// <see cref="RunDefinitions.EquipmentSlots"/> order. Candidates are the survivor's equipped items, its carried
    /// storage items outside the cargo and, with <paramref name="includeStash"/>, items in direct stash cells (a stash
    /// container only while it holds nothing); a change is planned only when strictly better than the slot's item, and
    /// a candidate used by an earlier change is not reused.
    /// </summary>
    internal static ImmutableArray<Change> Plan(RunInventory inventory, RunDefinitions definitions,
            RunPopulation.Survivor survivor, ImmutableHashSet<long> cargo, bool includeStash)
    {
        RunInventory.Item[] candidates = Candidates(inventory: inventory, survivorId: survivor.Id, cargo: cargo,
                includeStash: includeStash);
        var used = new HashSet<long>();
        ImmutableArray<Change>.Builder changes = ImmutableArray.CreateBuilder<Change>();
        changes.AddRange(items: Hands(inventory: inventory, definitions: definitions, survivor: survivor,
                candidates: candidates, used: used));
        foreach (bool protection in new[] { true, false })
        {
            foreach (string slot in RunDefinitions.EquipmentSlots.Where(predicate: slot =>
                    !RunCombatRefill.Hands.Contains(item: slot, equalityComparer: StringComparer.Ordinal)))
            {
                if (Body(inventory: inventory, definitions: definitions, survivorId: survivor.Id, slot: slot,
                        candidates: candidates, used: used, protection: protection) is { } change)
                {
                    changes.Add(item: change);
                }
            }
        }

        return changes.ToImmutable();
    }

    /// <summary>
    /// Applies each planned change atomically and skips one whose candidate is no longer valid: the slot's old item
    /// (and a non-arrow item opposite a planned bow) goes to the stash when <paramref name="atStash"/>, otherwise
    /// into carried storage; the new item moves in; the direct contents of an old container sent to the stash move
    /// into the new carried storage in ascending ID or stay inside it; a protection or storage change is kept only
    /// below the Severe load; a step that fails IsValid leaves the slot as it was.
    /// </summary>
    internal static RunInventory Execute(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunPopulation.Survivor survivor, ImmutableArray<Change> plan, ImmutableHashSet<long> cargo, bool atStash)
    {
        foreach (Change change in plan)
        {
            if (Valid(inventory: inventory, survivorId: survivor.Id, change: change, cargo: cargo, atStash: atStash)
                    && Apply(inventory: inventory, definitions: definitions, population: population,
                            survivorId: survivor.Id, change: change, atStash: atStash) is { } applied)
            {
                inventory = applied;
            }
        }

        return inventory;
    }

    /// <summary>
    /// Lists the role's essential groups the survivor lacks, built exactly as 07-14's Roles.Essentials and
    /// Roles.Missing: RequiredItems in authored order, combat weapons with reach in one melee group, combat weapons
    /// without reach in one ranged group, every other item its own group; a group is missing when no carried item of
    /// it has Quantity at least 1 and a null or positive Condition.
    /// </summary>
    internal static ImmutableArray<ImmutableArray<string>> MissingEssentials(RunInventory inventory,
            RunDefinitions definitions, RunPopulation.Survivor survivor)
    {
        if (!definitions.Camp.Jobs.TryGetRole(id: survivor.Role, role: out RunCampDefinitions.Role? role))
        {
            return [];
        }

        var groups = new List<List<string>>();
        List<string>? melee = null;
        List<string>? ranged = null;
        foreach (string id in role.RequiredItems)
        {
            List<string> group = !definitions.Combat.Weapons.TryGetValue(key: id,
                    value: out RunCombatDefinitions.Attack? attack) ? Open(groups: groups)
                    : attack.Reach is null ? ranged ??= Open(groups: groups) : melee ??= Open(groups: groups);
            group.Add(item: id);
        }

        ImmutableArray<RunInventory.Item> carried = inventory.CarriedBy(survivorId: survivor.Id);
        return [.. groups.Where(predicate: group => !carried.Any(predicate: item => RunCombatRefill.Usable(item: item)
                && group.Contains(value: item.DefinitionId, comparer: StringComparer.Ordinal)))
                .Select(selector: group => group.ToImmutableArray())];
    }

    /// <summary>Is true when every missing group has a usable item in a direct stash cell.</summary>
    internal static bool StashSupplies(RunInventory inventory, ImmutableArray<ImmutableArray<string>> missing)
    {
        return missing.All(predicate: group => inventory.Items.Any(predicate: item =>
                item.Location is RunInventory.StashCell && RunCombatRefill.Usable(item: item)
                        && group.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal)));
    }

    /// <summary>Lists, in ascending ID, the broken items (Condition 0) in the survivor's carried storage.</summary>
    internal static ImmutableArray<long> Broken(RunInventory inventory, string survivorId,
            ImmutableHashSet<long> cargo)
    {
        return [.. inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                item.Location is RunInventory.ContainerCell && item.Condition == 0 && !cargo.Contains(item: item.Id))
                .Select(selector: item => item.Id).Order()];
    }

    /// <summary>
    /// Deposits the broken items in the survivor's carried storage outside the cargo into the stash, in ascending ID;
    /// an item that does not fit stays carried, so nothing is deleted.
    /// </summary>
    internal static RunInventory DepositBroken(RunInventory inventory, RunDefinitions definitions,
            RunPopulation population, string survivorId, ImmutableHashSet<long> cargo)
    {
        foreach (long id in Broken(inventory: inventory, survivorId: survivorId, cargo: cargo))
        {
            if (inventory.PathTo(itemId: id) is { } path && Checked(inventory: RunStash.Deposit(inventory: inventory,
                    definitions: definitions, expected: path), definitions: definitions, population: population)
                    is { } deposited)
            {
                inventory = deposited;
            }
        }

        return inventory;
    }

    private static RunInventory.Item[] Candidates(RunInventory inventory, string survivorId,
            ImmutableHashSet<long> cargo, bool includeStash)
    {
        var filled = inventory.Items.Select(selector: item => item.Location).OfType<RunInventory.ContainerCell>()
                .Select(selector: cell => cell.ContainerId).ToHashSet();
        IEnumerable<RunInventory.Item> carried = inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                item.Location is RunInventory.Equipment || !cargo.Contains(item: item.Id));
        IEnumerable<RunInventory.Item> stash = includeStash ? inventory.Items.Where(predicate: item =>
                item.Location is RunInventory.StashCell && !filled.Contains(item: item.Id)) : [];
        return [.. carried.Concat(second: stash).OrderBy(keySelector: item => item.Id)];
    }

    private static IEnumerable<Change> Hands(RunInventory inventory, RunDefinitions definitions,
            RunPopulation.Survivor survivor, RunInventory.Item[] candidates, HashSet<long> used)
    {
        RunCampDefinitions.Equipment equipment = definitions.Camp.Jobs.Equipment;
        if (RunCampSupplies.BowRole(definitions: definitions, role: survivor.Role))
        {
            return BowHand(inventory: inventory, survivorId: survivor.Id, preference: equipment.BowPreference,
                    candidates: candidates, used: used);
        }

        return RunCampSupplies.MeleeRole(definitions: definitions, role: survivor.Role)
                ? MeleeHands(inventory: inventory, definitions: definitions, survivorId: survivor.Id,
                        preference: equipment.MeleePreference, candidates: candidates, used: used)
                : [];
    }

    private static IEnumerable<Change> BowHand(RunInventory inventory, string survivorId,
            ImmutableArray<string> preference, RunInventory.Item[] candidates, HashSet<long> used)
    {
        RunInventory.Item? best = Ranked(items: candidates.Where(predicate: item => RunCombatRefill.IsBow(item: item)
                && RunCombatRefill.Usable(item: item) && Ranks(preference: preference, item: item)),
                preference: preference).FirstOrDefault();
        RunInventory.Item?[] held = [.. RunCombatRefill.Hands.Select(selector: hand => inventory.Equipped(
                survivorId: survivorId, slot: hand))];
        int index = Array.FindIndex(array: held, match: item => item is not null && RunCombatRefill.IsBow(item: item));
        if (index < 0)
        {
            int arrows = Array.FindIndex(array: held, match: item => item is not null && RunCombatRefill.IsArrow(
                    item: item));
            index = arrows >= 0 ? 1 - arrows : Math.Max(val1: 0, val2: Array.FindIndex(array: held,
                    match: item => item is null));
        }

        if (best is null || !Better(candidate: best, current: held[index], preference: preference))
        {
            return [];
        }

        used.Add(item: best.Id);
        return [new Change(slot: RunCombatRefill.Hands[index], itemId: best.Id)];
    }

    private static List<Change> MeleeHands(RunInventory inventory, RunDefinitions definitions, string survivorId,
            ImmutableArray<string> preference, RunInventory.Item[] candidates, HashSet<long> used)
    {
        RunInventory.Item[] desired = [.. Ranked(items: candidates.Where(predicate: item => Suitable(item: item,
                definitions: definitions, preference: preference)), preference: preference).Take(count: 2)];
        var changes = new List<Change>();
        var taken = desired.Where(predicate: item => RunCombatRefill.InHand(item: item)
                && item.Location is RunInventory.Equipment held
                && StringComparer.Ordinal.Equals(x: held.SurvivorId, y: survivorId)).Select(selector: item => item.Id)
                .ToHashSet();
        var remaining = new Queue<RunInventory.Item>(collection: desired.Where(predicate: item =>
                !taken.Contains(item: item.Id)));
        foreach (string hand in RunCombatRefill.Hands)
        {
            RunInventory.Item? current = inventory.Equipped(survivorId: survivorId, slot: hand);
            if (current is not null && taken.Contains(item: current.Id) || remaining.Count == 0)
            {
                continue;
            }

            RunInventory.Item next = remaining.Dequeue();
            bool suitable = current is not null && Suitable(item: current, definitions: definitions,
                    preference: preference);
            if (!suitable || Better(candidate: next, current: current, preference: preference))
            {
                used.Add(item: next.Id);
                changes.Add(item: new Change(slot: hand, itemId: next.Id));
            }
        }

        return changes;
    }

    private static Change? Body(RunInventory inventory, RunDefinitions definitions, string survivorId, string slot,
            RunInventory.Item[] candidates, HashSet<long> used, bool protection)
    {
        RunInventory.Item[] fitting = [.. candidates.Where(predicate: item => !used.Contains(item: item.Id)
                && StringComparer.Ordinal.Equals(x: definitions.Items[item.DefinitionId].Slot, y: slot))];
        bool armored = fitting.Any(predicate: item => definitions.Combat.ArmorByItem.ContainsKey(
                key: item.DefinitionId));
        if (protection != armored || !protection && !fitting.Any(predicate: item => item.StorageGrid.HasValue))
        {
            return null;
        }

        RunInventory.Item? current = inventory.Equipped(survivorId: survivorId, slot: slot);
        RunInventory.Item? best = fitting.OrderByDescending(keySelector: item => Score(item: item,
                definitions: definitions, protection: protection))
                .ThenByDescending(keySelector: item => item.Condition ?? 0).ThenBy(keySelector: item => item.Id)
                .FirstOrDefault();
        if (best is null || best.Id == current?.Id)
        {
            return null;
        }

        decimal score = Score(item: best, definitions: definitions, protection: protection);
        decimal held = current is null ? 0 : Score(item: current, definitions: definitions, protection: protection);
        bool better = score > held || score == held && current is not null && score > 0
                && StringComparer.Ordinal.Equals(x: best.DefinitionId, y: current.DefinitionId)
                && (best.Condition ?? 0) > (current.Condition ?? 0);
        if (!better)
        {
            return null;
        }

        used.Add(item: best.Id);
        return new Change(slot: slot, itemId: best.Id);
    }

    private static decimal Score(RunInventory.Item item, RunDefinitions definitions, bool protection)
    {
        if (protection)
        {
            return item.Condition == 0 || !definitions.Combat.ArmorByItem.TryGetValue(key: item.DefinitionId,
                    value: out RunCombatDefinitions.Armor? armor) ? 0 : armor.Reduction;
        }

        return item.StorageGrid is { } grid ? (decimal)grid.Width * grid.Height : 0;
    }

    private static IEnumerable<RunInventory.Item> Ranked(IEnumerable<RunInventory.Item> items,
            ImmutableArray<string> preference)
    {
        return items.OrderBy(keySelector: item => Rank(preference: preference, definitionId: item.DefinitionId))
                .ThenByDescending(keySelector: item => item.Condition ?? 0).ThenBy(keySelector: item => item.Id);
    }

    private static bool Better(RunInventory.Item candidate, RunInventory.Item? current,
            ImmutableArray<string> preference)
    {
        if (current is null || !RunCombatRefill.Usable(item: current) || !Ranks(preference: preference, item: current))
        {
            return true;
        }

        int rank = Rank(preference: preference, definitionId: candidate.DefinitionId);
        int held = Rank(preference: preference, definitionId: current.DefinitionId);
        return rank < held || rank == held && (candidate.Condition ?? 0) > (current.Condition ?? 0);
    }

    private static bool Suitable(RunInventory.Item item, RunDefinitions definitions, ImmutableArray<string> preference)
    {
        return RunCombatRefill.Melee(item: item, definitions: definitions) && Ranks(preference: preference, item: item);
    }

    private static bool Ranks(ImmutableArray<string> preference, RunInventory.Item item)
    {
        return preference.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal);
    }

    private static int Rank(ImmutableArray<string> preference, string definitionId)
    {
        int index = preference.IndexOf(item: definitionId, startIndex: 0, count: preference.Length,
                equalityComparer: StringComparer.Ordinal);
        return index < 0 ? int.MaxValue : index;
    }

    private static bool Valid(RunInventory inventory, string survivorId, Change change, ImmutableHashSet<long> cargo,
            bool atStash)
    {
        if (inventory.Find(itemId: change.ItemId) is not { } item || cargo.Contains(item: item.Id)
                || inventory.PathTo(itemId: item.Id) is not { } path)
        {
            return false;
        }

        if (path.IsCarriedBy(survivorId: survivorId))
        {
            return item.Location != new RunInventory.Equipment(survivorId: survivorId, slot: change.Slot);
        }

        return atStash && item.Location is RunInventory.StashCell && !inventory.Items.Any(predicate: other =>
                other.Location is RunInventory.ContainerCell cell && cell.ContainerId == item.Id);
    }

    private static RunInventory? Apply(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, Change change, bool atStash)
    {
        if (inventory.Find(itemId: change.ItemId) is not { } item)
        {
            return null;
        }

        bool hand = RunCombatRefill.Hands.Contains(item: change.Slot, equalityComparer: StringComparer.Ordinal);
        string? opposite = hand ? RunCombatRefill.Hands.First(predicate: slot => !StringComparer.Ordinal.Equals(
                x: slot, y: change.Slot)) : null;
        RunInventory? work = inventory;
        if (opposite is not null && RunCombatRefill.IsBow(item: item)
                && inventory.Equipped(survivorId: survivorId, slot: opposite) is { } other
                && !RunCombatRefill.IsArrow(item: other) && other.Id != item.Id)
        {
            work = Remove(inventory: inventory, definitions: definitions, population: population,
                    survivorId: survivorId, itemId: other.Id, atStash: atStash);
        }

        RunInventory.Item? old = work?.Equipped(survivorId: survivorId, slot: change.Slot);
        if (work is not null && old is not null)
        {
            work = Remove(inventory: work, definitions: definitions, population: population, survivorId: survivorId,
                    itemId: old.Id, atStash: atStash);
        }

        work = work is null ? null : Checked(inventory: RunItemTransfer.Move(inventory: work,
                expected: work.PathTo(itemId: item.Id), destination: new RunInventory.Equipment(
                        survivorId: survivorId, slot: change.Slot)), definitions: definitions, population: population);
        if (work is null)
        {
            return null;
        }

        if (atStash && old?.StorageGrid is not null)
        {
            work = Unpack(inventory: work, definitions: definitions, population: population, survivorId: survivorId,
                    containerId: old.Id, into: item.Id);
        }

        return hand || RunLocomotion.Load(inventory: work, definitions: definitions, survivorId: survivorId).Weight
                < definitions.Locomotion.Load.Severe ? work : null;
    }

    private static RunInventory? Remove(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, long itemId, bool atStash)
    {
        return atStash ? inventory.PathTo(itemId: itemId) is { } path ? Checked(inventory: RunStash.Deposit(
                inventory: inventory, definitions: definitions, expected: path), definitions: definitions,
                population: population) : null
                : RunCombatRefill.Stow(inventory: inventory, definitions: definitions, population: population,
                        survivorId: survivorId, itemId: itemId);
    }

    private static RunInventory Unpack(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, long containerId, long into)
    {
        long[] contents = [.. inventory.Items.Where(predicate: item => item.Location is RunInventory.ContainerCell cell
                && cell.ContainerId == containerId).Select(selector: item => item.Id).Order()];
        foreach (long id in contents)
        {
            RunInventory.ContainerCell? cell = inventory.Find(itemId: into) is { } target
                    && inventory.Find(itemId: id) is { } content ? RunCombatRefill.CellIn(inventory: inventory,
                            definitions: definitions, container: target, item: content) : null;
            cell ??= RunCombatRefill.FreeCarriedCell(inventory: inventory, definitions: definitions,
                    survivorId: survivorId, itemId: id);
            if (cell is not null && Checked(inventory: RunItemTransfer.Move(inventory: inventory,
                    expected: inventory.PathTo(itemId: id), destination: cell), definitions: definitions,
                    population: population) is { } moved)
            {
                inventory = moved;
            }
        }

        return inventory;
    }

    private static List<string> Open(List<List<string>> groups)
    {
        var group = new List<string>();
        groups.Add(item: group);
        return group;
    }

    private static RunInventory? Checked(RunInventory? inventory, RunDefinitions definitions, RunPopulation population)
    {
        return inventory is not null && RunInventoryRules.IsValid(inventory: inventory, definitions: definitions,
                population: population) ? inventory : null;
    }

    /// <summary>One planned equipment change: the slot and the item that moves into it.</summary>
    internal sealed record Change
    {
        /// <summary>Creates a change.</summary>
        internal Change(string slot, long itemId)
        {
            Slot = slot;
            ItemId = itemId;
        }

        /// <summary>Gets the equipment slot.</summary>
        internal string Slot { get; }

        /// <summary>Gets the item that moves into the slot.</summary>
        internal long ItemId { get; }
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Pure NPC equipment rules (07-15, R11, NPC-04): the DT-07 ranking of hand weapons by role, protection by DT-05
/// reduction and storage by grid area, and the planned changes of one decision. A role that needs a tool and is no
/// guard gets one tool into a hand. Their container-preserving execution lives in
/// <see cref="CampEquipmentTransfers"/>; nothing here moves, creates, deletes or publishes an item. The stash supply
/// check tries a visit on the candidate it is given and keeps nothing of the result.
/// </summary>
internal static class RunCampEquipment
{
    /// <summary>
    /// Plans one decision's changes: hands first, then protection slots, then storage slots, each in
    /// <see cref="RunDefinitions.EquipmentSlots"/> order. Candidates are the survivor's equipped items, its carried
    /// storage items outside the cargo and, with <paramref name="includeStash"/>, items in direct stash cells (a stash
    /// container only while it holds nothing); a change is planned only when strictly better than the slot's item, and
    /// a candidate used by an earlier change is not reused. The hands of a bow role get a bow, those of a role that
    /// defends get melee weapons, and every other role with required items gets one tool into a hand.
    /// </summary>
    internal static ImmutableArray<EquipmentChange> Plan(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, ImmutableHashSet<long> cargo, bool includeStash)
    {
        InventoryItem[] candidates = Candidates(inventory: inventory, survivorId: survivor.Id, cargo: cargo,
                includeStash: includeStash);
        var used = new HashSet<long>();
        ImmutableArray<EquipmentChange>.Builder changes = ImmutableArray.CreateBuilder<EquipmentChange>();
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
    /// Lists the role's essential groups the survivor lacks through the single essentials derivation
    /// <see cref="RoleEssentials.Missing"/> (07-14, D-07): Upkeep's Equipment hook and Roles' Waiting decision read
    /// the same groups.
    /// </summary>
    internal static ImmutableArray<ImmutableArray<string>> MissingEssentials(RunInventory inventory,
            RunDefinitions definitions, RunSurvivor survivor)
    {
        return RoleEssentials.Missing(inventory: inventory, definitions: definitions, survivor: survivor);
    }

    /// <summary>
    /// Is true when a stash visit can end the wait for the missing groups: the one supply check that Roles' Waiting
    /// decision and Upkeep's Equipment hook both read. Every missing group needs a usable item in a direct stash cell
    /// (<see cref="RoleEssentials.Supplies"/>). Away from the stash the stock alone decides, so the survivor walks
    /// there. At the stash the survivor must also be able to take an item: a trial of the visit
    /// (<see cref="CampEquipmentTransfers.Fetch"/>, then the reserve top-up that brings arrows) must leave fewer
    /// groups missing. A survivor whose visit would hand over nothing waits for equipment; it does not start the
    /// same visit again on every step. The trial publishes nothing.
    /// </summary>
    internal static bool StashSupplies(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo, ImmutableArray<ImmutableArray<string>> missing)
    {
        if (!RoleEssentials.Supplies(inventory: bundle.Inventory, missing: missing))
        {
            return false;
        }

        if (!RunCampSupplies.AtStash(world: bundle.World, survivor: survivor))
        {
            return true;
        }

        RunInventory visited = RunCampSupplies.TopUp(inventory: CampEquipmentTransfers.Fetch(
                inventory: bundle.Inventory, definitions: definitions, population: bundle.Population,
                survivor: survivor, cargo: cargo, atStash: true), definitions: definitions,
                population: bundle.Population, survivor: survivor, cargo: cargo);
        return RoleEssentials.Missing(inventory: visited, definitions: definitions, survivor: survivor).Length
                < missing.Length;
    }

    /// <summary>The item slot of a hand item: the inventory rules accept it in the left and the right hand.</summary>
    private const string HandSlot = "either-logical-hand";

    private static InventoryItem[] Candidates(RunInventory inventory, string survivorId,
            ImmutableHashSet<long> cargo, bool includeStash)
    {
        var filled = inventory.Items.Select(selector: item => item.Location).OfType<ContainerCell>()
                .Select(selector: cell => cell.ContainerId).ToHashSet();
        IEnumerable<InventoryItem> carried = inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                item.Location is Equipment || !cargo.Contains(item: item.Id));
        IEnumerable<InventoryItem> stash = includeStash ? inventory.Items.Where(predicate: item =>
                item.Location is StashCell && !filled.Contains(item: item.Id)) : [];
        return [.. carried.Concat(second: stash).OrderBy(keySelector: item => item.Id)];
    }

    private static IEnumerable<EquipmentChange> Hands(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, InventoryItem[] candidates, HashSet<long> used)
    {
        EquipmentPolicy equipment = definitions.Camp.Jobs.Equipment;
        if (RunCampSupplies.BowRole(definitions: definitions, role: survivor.Role))
        {
            return BowHand(inventory: inventory, survivorId: survivor.Id, preference: equipment.BowPreference,
                    candidates: candidates, used: used);
        }

        return RunCampSupplies.MeleeRole(definitions: definitions, role: survivor.Role)
                ? MeleeHands(inventory: inventory, definitions: definitions, survivorId: survivor.Id,
                        preference: equipment.MeleePreference, candidates: candidates, used: used)
                : ToolHand(inventory: inventory, definitions: definitions, survivor: survivor,
                        candidates: candidates, used: used);
    }

    private static IEnumerable<EquipmentChange> BowHand(RunInventory inventory, string survivorId,
            ImmutableArray<string> preference, InventoryItem[] candidates, HashSet<long> used)
    {
        InventoryItem? best = Ranked(items: candidates.Where(predicate: item => RunCombatRefill.IsBow(item: item)
                && RunCombatRefill.Usable(item: item) && Ranks(preference: preference, item: item)),
                preference: preference).FirstOrDefault();
        InventoryItem?[] held = [.. RunCombatRefill.Hands.Select(selector: hand => inventory.Equipped(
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
        return [new EquipmentChange(slot: RunCombatRefill.Hands[index], itemId: best.Id)];
    }

    private static List<EquipmentChange> MeleeHands(RunInventory inventory, RunDefinitions definitions,
            string survivorId, ImmutableArray<string> preference, InventoryItem[] candidates, HashSet<long> used)
    {
        InventoryItem[] desired = [.. Ranked(items: candidates.Where(predicate: item => Suitable(item: item,
                definitions: definitions, preference: preference)), preference: preference).Take(count: 2)];
        var changes = new List<EquipmentChange>();
        var taken = desired.Where(predicate: item => RunCombatRefill.InHand(item: item)
                && item.Location is Equipment held
                && StringComparer.Ordinal.Equals(x: held.SurvivorId, y: survivorId)).Select(selector: item => item.Id)
                .ToHashSet();
        var remaining = new Queue<InventoryItem>(collection: desired.Where(predicate: item =>
                !taken.Contains(item: item.Id)));
        foreach (string hand in RunCombatRefill.Hands)
        {
            InventoryItem? current = inventory.Equipped(survivorId: survivorId, slot: hand);
            if (current is not null && taken.Contains(item: current.Id) || remaining.Count == 0)
            {
                continue;
            }

            InventoryItem next = remaining.Dequeue();
            bool suitable = current is not null && Suitable(item: current, definitions: definitions,
                    preference: preference);
            if (!suitable || Better(candidate: next, current: current, preference: preference))
            {
                used.Add(item: next.Id);
                changes.Add(item: new EquipmentChange(slot: hand, itemId: next.Id));
            }
        }

        return changes;
    }

    /// <summary>
    /// Plans one tool into a hand for a role that needs items and is neither a bow role nor a guard. The need is the
    /// DT-07 required items of the survivor's role that a hand can hold; a role without such an item gets nothing, so
    /// a required item of another slot never plans a hand change. Nothing is planned while a hand holds a usable item
    /// of the need, so a held tool is never changed for a better one. The tool is a usable candidate of the need: a
    /// carried one before one in a stash cell, then the higher condition, then the lower item ID. It goes into the
    /// hand whose content the survivor can spare best (<see cref="Spare"/>), the left hand on a tie. The transfer
    /// sends the old item of that hand, and a bow in the other hand, to the stash or stows them.
    /// </summary>
    private static List<EquipmentChange> ToolHand(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, InventoryItem[] candidates, HashSet<long> used)
    {
        ImmutableArray<string> need = definitions.Camp.Jobs.TryGetRole(id: survivor.Role, role: out JobRole? role)
                ? [.. role.RequiredItems.Where(predicate: id => definitions.Items.TryGetValue(key: id,
                        value: out ItemDefinition? item) && item.Slot is HandSlot)] : [];
        if (need.IsEmpty)
        {
            return [];
        }

        InventoryItem?[] held = [.. RunCombatRefill.Hands.Select(selector: hand => inventory.Equipped(
                survivorId: survivor.Id, slot: hand))];
        InventoryItem? tool = candidates.Where(predicate: item => !used.Contains(item: item.Id)
                && RunCombatRefill.Usable(item: item) && Ranks(preference: need, item: item))
                .OrderBy(keySelector: item => item.Location is StashCell)
                .ThenByDescending(keySelector: item => item.Condition ?? 0).ThenBy(keySelector: item => item.Id)
                .FirstOrDefault();
        if (tool is null || held.Any(predicate: item => item is not null && RunCombatRefill.Usable(item: item)
                && Ranks(preference: need, item: item)))
        {
            return [];
        }

        int[] spare = [.. held.Select(selector: item => Spare(item: item, need: need))];
        used.Add(item: tool.Id);
        return [new EquipmentChange(slot: RunCombatRefill.Hands[Array.IndexOf(array: spare, value: spare.Min())],
                itemId: tool.Id)];
    }

    /// <summary>
    /// Ranks what a hand holds by how well the survivor can spare it for a tool; the lowest rank gives way. 0 is a
    /// broken item of the need, so a dead tool leaves the hand when the new one comes. 1 is any other broken item.
    /// 2 is a bow: no tool may be held beside a bow, so the bow has to go in any case. 3 is an empty hand. 4 is
    /// arrows, which are of no use without a bow. 5 is every other usable item.
    /// </summary>
    private static int Spare(InventoryItem? item, ImmutableArray<string> need)
    {
        if (item is null)
        {
            return 3;
        }

        if (!RunCombatRefill.Usable(item: item))
        {
            return Ranks(preference: need, item: item) ? 0 : 1;
        }

        return RunCombatRefill.IsBow(item: item) ? 2 : RunCombatRefill.IsArrow(item: item) ? 4 : 5;
    }

    private static EquipmentChange? Body(RunInventory inventory, RunDefinitions definitions, string survivorId,
            string slot, InventoryItem[] candidates, HashSet<long> used, bool protection)
    {
        InventoryItem[] fitting = [.. candidates.Where(predicate: item => !used.Contains(item: item.Id)
                && StringComparer.Ordinal.Equals(x: definitions.Items[item.DefinitionId].Slot, y: slot))];
        bool armored = fitting.Any(predicate: item => definitions.Combat.ArmorByItem.ContainsKey(
                key: item.DefinitionId));
        if (protection != armored || !protection && !fitting.Any(predicate: item => item.StorageGrid.HasValue))
        {
            return null;
        }

        InventoryItem? current = inventory.Equipped(survivorId: survivorId, slot: slot);
        InventoryItem? best = fitting.OrderByDescending(keySelector: item => Score(item: item,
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
        return new EquipmentChange(slot: slot, itemId: best.Id);
    }

    private static decimal Score(InventoryItem item, RunDefinitions definitions, bool protection)
    {
        if (protection)
        {
            return item.Condition == 0 || !definitions.Combat.ArmorByItem.TryGetValue(key: item.DefinitionId,
                    value: out ArmorDefinition? armor) ? 0 : armor.Reduction;
        }

        return item.StorageGrid is { } grid ? (decimal)grid.Width * grid.Height : 0;
    }

    private static IEnumerable<InventoryItem> Ranked(IEnumerable<InventoryItem> items,
            ImmutableArray<string> preference)
    {
        return items.OrderBy(keySelector: item => Rank(preference: preference, definitionId: item.DefinitionId))
                .ThenByDescending(keySelector: item => item.Condition ?? 0).ThenBy(keySelector: item => item.Id);
    }

    private static bool Better(InventoryItem candidate, InventoryItem? current,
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

    private static bool Suitable(InventoryItem item, RunDefinitions definitions, ImmutableArray<string> preference)
    {
        return RunCombatRefill.Melee(item: item, definitions: definitions) && Ranks(preference: preference, item: item);
    }

    private static bool Ranks(ImmutableArray<string> preference, InventoryItem item)
    {
        return preference.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal);
    }

    private static int Rank(ImmutableArray<string> preference, string definitionId)
    {
        int index = preference.IndexOf(item: definitionId, startIndex: 0, count: preference.Length,
                equalityComparer: StringComparer.Ordinal);
        return index < 0 ? int.MaxValue : index;
    }
}

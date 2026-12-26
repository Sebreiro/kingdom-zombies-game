using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Executes the planned NPC equipment changes of <see cref="RunCampEquipment"/> and deposits broken carried items,
/// keeping every container and its contents. Every transfer is a delivered RunItemTransfer or RunStash operation
/// checked with IsValid; nothing is created or deleted and nothing here publishes.
/// </summary>
internal static class CampEquipmentTransfers
{
    /// <summary>
    /// Runs one equipment visit of the survivor: the changes of <see cref="RunCampEquipment.Plan"/> through
    /// <see cref="Execute"/> and, at the stash, <see cref="DepositBroken"/>. The same instance comes back when
    /// nothing moves. So a decision can try the visit first and start it only when it would change something, and
    /// the action phase runs the very same visit.
    /// </summary>
    internal static RunInventory Fetch(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, ImmutableHashSet<long> cargo, bool atStash)
    {
        RunInventory fetched = Execute(inventory: inventory, definitions: definitions, population: population,
                survivor: survivor, plan: RunCampEquipment.Plan(inventory: inventory, definitions: definitions,
                        survivor: survivor, cargo: cargo, includeStash: atStash), cargo: cargo, atStash: atStash);
        return atStash ? DepositBroken(inventory: fetched, definitions: definitions, population: population,
                survivorId: survivor.Id, cargo: cargo) : fetched;
    }

    /// <summary>
    /// Is true when <see cref="Fetch"/> has something to try: a planned change or, at the stash, a broken item to
    /// deposit. It moves nothing and checks no transfer, so it is cheap enough for every step.
    /// </summary>
    internal static bool Planned(RunInventory inventory, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo, bool atStash)
    {
        return !RunCampEquipment.Plan(inventory: inventory, definitions: definitions, survivor: survivor,
                cargo: cargo, includeStash: atStash).IsEmpty || atStash && !Broken(inventory: inventory,
                        survivorId: survivor.Id, cargo: cargo).IsEmpty;
    }

    /// <summary>
    /// Is true when <see cref="Fetch"/> would change the inventory: the decision tries the visit that the action phase
    /// will run. A plan whose changes the transfer refuses is worth no decision, so nobody starts a collection that
    /// moves nothing.
    /// </summary>
    internal static bool Worth(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo, bool atStash)
    {
        return !ReferenceEquals(objA: Fetch(inventory: bundle.Inventory, definitions: definitions,
                population: bundle.Population, survivor: survivor, cargo: cargo, atStash: atStash),
                objB: bundle.Inventory);
    }

    /// <summary>
    /// Applies each planned change atomically and skips one whose candidate is no longer valid: the slot's old item
    /// goes to the stash when <paramref name="atStash"/>, otherwise into carried storage, and so does an item in the
    /// other hand that the hand rule refuses beside the new one (<see cref="Clash"/>); the new item moves in; the
    /// direct contents of an old container sent to the stash move into the new carried storage in ascending ID or
    /// stay inside it; a protection or storage change is kept only below the Severe load; a step that fails IsValid
    /// leaves the slot as it was.
    /// </summary>
    internal static RunInventory Execute(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, ImmutableArray<EquipmentChange> plan, ImmutableHashSet<long> cargo,
            bool atStash)
    {
        foreach (EquipmentChange change in plan)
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
    /// Lists, in ascending ID, the broken items (Condition 0) outside the cargo in the survivor's hands and in its
    /// carried storage. A broken item in a hand is dead weight like one in a bag, so a second dead tool does not
    /// stay in the hand for the rest of the run. Worn broken armor is not listed: only a better piece replaces it.
    /// </summary>
    internal static ImmutableArray<long> Broken(RunInventory inventory, string survivorId,
            ImmutableHashSet<long> cargo)
    {
        return [.. inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                (item.Location is ContainerCell || RunCombatRefill.InHand(item: item)) && item.Condition == 0
                        && !cargo.Contains(item: item.Id)).Select(selector: item => item.Id).Order()];
    }

    /// <summary>
    /// Deposits the broken items of <see cref="Broken"/> into the stash, in ascending ID; an item that does not fit
    /// stays where it is, so nothing is deleted.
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

    private static bool Valid(RunInventory inventory, string survivorId, EquipmentChange change,
            ImmutableHashSet<long> cargo, bool atStash)
    {
        if (inventory.Find(itemId: change.ItemId) is not { } item || cargo.Contains(item: item.Id)
                || inventory.PathTo(itemId: item.Id) is not { } path)
        {
            return false;
        }

        if (path.IsCarriedBy(survivorId: survivorId))
        {
            return item.Location != new Equipment(survivorId: survivorId, slot: change.Slot);
        }

        return atStash && item.Location is StashCell && !inventory.Items.Any(predicate: other =>
                other.Location is ContainerCell cell && cell.ContainerId == item.Id);
    }

    /// <summary>
    /// Tries one change and gives the inventory after it, or null when it is refused. Away from the stash a change
    /// moves only carried items, so the carried weight stays the same: a protection or storage change of a survivor
    /// at the Severe load is refused before anything is tried.
    /// </summary>
    private static RunInventory? Apply(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, EquipmentChange change, bool atStash)
    {
        if (inventory.Find(itemId: change.ItemId) is not { } item)
        {
            return null;
        }

        bool hand = RunCombatRefill.Hands.Contains(item: change.Slot, equalityComparer: StringComparer.Ordinal);
        if (!hand && !atStash && RunLocomotion.Load(inventory: inventory, definitions: definitions,
                survivorId: survivorId).Weight >= definitions.Locomotion.Load.Severe)
        {
            return null;
        }

        string? opposite = hand ? RunCombatRefill.Hands.First(predicate: slot => !StringComparer.Ordinal.Equals(
                x: slot, y: change.Slot)) : null;
        RunInventory? work = inventory;
        if (opposite is not null && inventory.Equipped(survivorId: survivorId, slot: opposite) is { } other
                && other.Id != item.Id && Clash(item: item, other: other))
        {
            work = Remove(inventory: inventory, definitions: definitions, population: population,
                    survivorId: survivorId, itemId: other.Id, atStash: atStash);
        }

        InventoryItem? old = work?.Equipped(survivorId: survivorId, slot: change.Slot);
        if (work is not null && old is not null)
        {
            work = Remove(inventory: work, definitions: definitions, population: population, survivorId: survivorId,
                    itemId: old.Id, atStash: atStash);
        }

        work = work is null ? null : Checked(inventory: RunItemTransfer.Move(inventory: work,
                expected: work.PathTo(itemId: item.Id), destination: new Equipment(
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

    /// <summary>
    /// Is true when the hand rule of the inventory refuses the two items side by side: a bow may only be held beside
    /// arrows. A planned bow sends away what is not arrows, and any other planned item but arrows sends a bow away,
    /// so no planned hand change is refused for the pair.
    /// </summary>
    private static bool Clash(InventoryItem item, InventoryItem other)
    {
        return RunCombatRefill.IsBow(item: item) ? !RunCombatRefill.IsArrow(item: other)
                : RunCombatRefill.IsBow(item: other) && !RunCombatRefill.IsArrow(item: item);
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
        long[] contents = [.. inventory.Items.Where(predicate: item => item.Location is ContainerCell cell
                && cell.ContainerId == containerId).Select(selector: item => item.Id).Order()];
        foreach (long id in contents)
        {
            ContainerCell? cell = inventory.Find(itemId: into) is { } target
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

    private static RunInventory? Checked(RunInventory? inventory, RunDefinitions definitions, RunPopulation population)
    {
        return inventory is not null && RunInventoryRules.IsValid(inventory: inventory, definitions: definitions,
                population: population) ? inventory : null;
    }
}

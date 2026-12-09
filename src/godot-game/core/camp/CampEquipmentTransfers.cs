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
    /// Applies each planned change atomically and skips one whose candidate is no longer valid: the slot's old item
    /// (and a non-arrow item opposite a planned bow) goes to the stash when <paramref name="atStash"/>, otherwise
    /// into carried storage; the new item moves in; the direct contents of an old container sent to the stash move
    /// into the new carried storage in ascending ID or stay inside it; a protection or storage change is kept only
    /// below the Severe load; a step that fails IsValid leaves the slot as it was.
    /// </summary>
    internal static RunInventory Execute(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunPopulation.Survivor survivor, ImmutableArray<EquipmentChange> plan, ImmutableHashSet<long> cargo,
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
            return item.Location != new RunInventory.Equipment(survivorId: survivorId, slot: change.Slot);
        }

        return atStash && item.Location is StashCell && !inventory.Items.Any(predicate: other =>
                other.Location is RunInventory.ContainerCell cell && cell.ContainerId == item.Id);
    }

    private static RunInventory? Apply(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, EquipmentChange change, bool atStash)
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

    private static RunInventory? Checked(RunInventory? inventory, RunDefinitions definitions, RunPopulation population)
    {
        return inventory is not null && RunInventoryRules.IsValid(inventory: inventory, definitions: definitions,
                population: population) ? inventory : null;
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Makes room for a workshop master that cannot take the goods of the workshop (specification 17.9, Workshop): its
/// pack is full of loot or food, or gear of another job fills its hands. The master first brings to the stash what is
/// in the way, with the haul return record of <see cref="StoreCarry.Deliver"/>, so nothing is lost. The least load that
/// helps goes first: gear of another job, then the pack without the food reserve, then the whole pack. When no load
/// helps, clothes or a bag of the stash with more room do.
/// <para>
/// Every help is tried on the inventory before the walk, together with the food that the stash gives the master back.
/// So the master never walks for a help that changes nothing, and the same walk never comes twice in a row. The stash
/// has no end of pages, so it never refuses a load for lack of room.
/// </para>
/// </summary>
internal static class CraftRoom
{
    /// <summary>
    /// Gives the walk to the stash after which <paramref name="fits"/> is true for the inventory, or null when nothing
    /// helps. The record of the survivor has no cargo, and the caller found that the goods do not fit now.
    /// </summary>
    internal static CampPolicyOutcome? Make(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity, Func<RunInventory, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(argument: bundle);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: fits);
        int tried = 0;
        ImmutableArray<long> last = [];
        foreach (ImmutableArray<long> load in Loads(inventory: bundle.Inventory, definitions: definitions,
                survivor: survivor, activity: activity))
        {
            if (load.Length > tried && fits(arg: Unloaded(bundle: bundle, definitions: definitions,
                    survivor: survivor, inventory: bundle.Inventory, load: load)))
            {
                return StoreCarry.Deliver(bundle: bundle, activity: activity, cargo: load);
            }

            (tried, last) = (load.Length, load);
        }

        return Dressed(bundle: bundle, definitions: definitions, survivor: survivor, activity: activity, load: last,
                fits: fits);
    }

    /// <summary>
    /// Lists the loads from the least to the most, each with everything of the one before it. A bag goes as a whole
    /// with what is in it. The food reserve is the largest stacks up to the number of items that a survivor keeps.
    /// </summary>
    private static ImmutableArray<ImmutableArray<long>> Loads(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, CampActivity activity)
    {
        ImmutableArray<long> gear = RoleDuty.Obsolete(inventory: inventory, definitions: definitions,
                survivor: survivor, activity: activity);
        InventoryItem[] pack = [.. inventory.CarriedBy(survivorId: survivor.Id).Where(predicate: item =>
                inventory.PathTo(itemId: item.Id) is { Items.Length: 2 })];
        var kept = new HashSet<long>();
        int food = 0;
        foreach (InventoryItem item in pack.Where(predicate: item => definitions.Food.ContainsKey(
                key: item.DefinitionId)).OrderByDescending(keySelector: item => item.Quantity)
                .ThenBy(keySelector: item => item.Id))
        {
            if (food < definitions.Camp.Food.NpcReserveItems)
            {
                _ = kept.Add(item: item.Id);
                food += item.Quantity;
            }
        }

        long[] all = [.. pack.Select(selector: item => item.Id).Union(second: gear).Order()];
        return [gear, [.. all.Where(predicate: id => gear.Contains(item: id) || !kept.Contains(item: id))], [.. all]];
    }

    /// <summary>
    /// Gives the inventory after the walk: the load lies in the stash, and the survivor took its food reserve there
    /// again. A thing that went with its bag is passed over, and a thing that the stash refuses stays carried.
    /// </summary>
    private static RunInventory Unloaded(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            RunInventory inventory, ImmutableArray<long> load)
    {
        foreach (long id in load)
        {
            if (inventory.PathTo(itemId: id) is { } path && path.IsCarriedBy(survivorId: survivor.Id)
                    && RunStash.Deposit(inventory: inventory, definitions: definitions, expected: path)
                            is { } deposited)
            {
                inventory = deposited;
            }
        }

        return RunCampSupplies.TopUp(inventory: inventory, definitions: definitions, population: bundle.Population,
                survivor: survivor, cargo: []);
    }

    /// <summary>
    /// Gives the walk for clothes or a bag: the equipment visit of <see cref="UpkeepDuty"/>, tried with the pack as it
    /// is and then with the whole pack unloaded, because the next step can bring the load away. Null when the stash has
    /// nothing better or it does not help. A visit changes the gear once, so it cannot repeat.
    /// </summary>
    private static CampPolicyOutcome? Dressed(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity, ImmutableArray<long> load, Func<RunInventory, bool> fits)
    {
        if (!CampEquipmentTransfers.Planned(inventory: bundle.Inventory, definitions: definitions, survivor: survivor,
                cargo: [], atStash: true))
        {
            return null;
        }

        RunInventory dressed = CampEquipmentTransfers.Fetch(inventory: bundle.Inventory, definitions: definitions,
                population: bundle.Population, survivor: survivor, cargo: [], atStash: true);
        bool helps = !ReferenceEquals(objA: dressed, objB: bundle.Inventory)
                && new[] { [], load }.Any(predicate: next => fits(arg: Unloaded(bundle: bundle,
                        definitions: definitions, survivor: survivor, inventory: dressed, load: next)));
        if (!helps)
        {
            return null;
        }

        return new CampPolicyOutcome(candidate: bundle, activity: new CampActivity(survivorId: survivor.Id,
                kind: CampActivityKind.CollectingEquipment, targetId: RunWorld.StashId, stage: 0, reason: null,
                cargo: [], decidedAt: activity.DecidedAt), targetX: RunCampSupplies.StashX(world: bundle.World),
                reachSubunits: RunCampSupplies.TripReach(world: bundle.World));
    }
}

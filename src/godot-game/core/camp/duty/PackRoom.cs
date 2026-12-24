using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Makes room for a survivor of any job that cannot take the goods of its job or its food (specification 17.9): what is
/// in the way goes to the stash, with the haul return record of <see cref="StoreCarry.Deliver"/>, so nothing is lost.
/// The least load that helps goes: the goods that its record lists already, then what <see cref="PackSpares"/> gives,
/// in its order. When no load helps, clothes or a bag of the stash with more room do. When nothing helps, the caller
/// decides what the survivor does.
/// <para>
/// Every help is tried on the inventory before the walk, together with the reserves that the stash gives the survivor
/// back. So a survivor never walks for a help that changes nothing, and the same walk never comes twice in a row. The
/// stash has no end of pages, so it never refuses a load for lack of room; a load that it would refuse does not help in
/// the trial, so nobody walks with it. Nobody walks for this at night or during an alarm: the shelter and the bell come
/// first.
/// </para>
/// </summary>
internal static class PackRoom
{
    /// <summary>
    /// Gives the walk to the stash after which <paramref name="fits"/> is true for the inventory, or null when nothing
    /// helps. The caller found that the goods do not fit now. The walk releases what the survivor reserved.
    /// </summary>
    internal static CampPolicyOutcome? Make(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity, Func<RunInventory, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(argument: bundle);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        ArgumentNullException.ThrowIfNull(argument: fits);
        if (bundle.Camp.Clock.Night || bundle.Camp.Works.Alarm is not null)
        {
            return null;
        }

        CampBundle released = bundle.WithCamp(camp: bundle.Camp.WithPeople(people: bundle.Camp.People.Release(
                survivorId: survivor.Id)));
        ImmutableArray<long> load = [.. activity.Cargo.Order()];
        int tried = 0;
        foreach (ImmutableArray<long> next in PackSpares.Of(inventory: bundle.Inventory, definitions: definitions,
                survivor: survivor, cargo: RunCampSupplies.Cargo(activity: activity)).Insert(index: 0, item: []))
        {
            load = [.. load.Concat(second: next).Order()];
            if (load.Length > tried && fits(arg: Unloaded(bundle: bundle, definitions: definitions,
                    survivor: survivor, inventory: bundle.Inventory, load: load)))
            {
                return StoreCarry.Deliver(bundle: released, activity: activity, cargo: load);
            }

            tried = load.Length;
        }

        return Dressed(bundle: released, definitions: definitions, survivor: survivor, activity: activity, load: load,
                fits: fits);
    }

    /// <summary>
    /// Gives the inventory after the walk: the load lies in the stash, and a survivor that keeps reserves took them
    /// there again. A thing that the stash refuses stays carried.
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

        return UpkeepDuty.Waits(definitions: definitions, survivor: survivor, activity: null) ? inventory
                : RunCampSupplies.TopUp(inventory: inventory, definitions: definitions,
                        population: bundle.Population, survivor: survivor, cargo: []);
    }

    /// <summary>
    /// Gives the walk for clothes or a bag: the equipment visit of <see cref="UpkeepDuty"/>, tried with the pack as it
    /// is and then with the largest load gone, because the next step can bring the load away. Null when the stash has
    /// nothing better, when it does not help, and for an unemployed survivor, which takes no gear from the stash
    /// (creator decision D-26). A visit changes the gear once, so it cannot repeat.
    /// </summary>
    private static CampPolicyOutcome? Dressed(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity, ImmutableArray<long> load, Func<RunInventory, bool> fits)
    {
        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        if (UpkeepDuty.Waits(definitions: definitions, survivor: survivor, activity: null)
                || !CampEquipmentTransfers.Planned(inventory: bundle.Inventory, definitions: definitions,
                        survivor: survivor, cargo: cargo, atStash: true))
        {
            return null;
        }

        RunInventory dressed = CampEquipmentTransfers.Fetch(inventory: bundle.Inventory, definitions: definitions,
                population: bundle.Population, survivor: survivor, cargo: cargo, atStash: true);
        bool helps = !ReferenceEquals(objA: dressed, objB: bundle.Inventory)
                && new[] { [], load }.Any(predicate: next => fits(arg: Unloaded(bundle: bundle,
                        definitions: definitions, survivor: survivor, inventory: dressed, load: next)));
        if (!helps)
        {
            return null;
        }

        return new CampPolicyOutcome(candidate: bundle, activity: new CampActivity(survivorId: survivor.Id,
                kind: CampActivityKind.CollectingEquipment, targetId: RunWorld.StashId, stage: 0, reason: null,
                cargo: activity.Cargo, decidedAt: activity.DecidedAt),
                targetX: RunCampSupplies.StashX(world: bundle.World),
                reachSubunits: RunCampSupplies.TripReach(world: bundle.World));
    }
}

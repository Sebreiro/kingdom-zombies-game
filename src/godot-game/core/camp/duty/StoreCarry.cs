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
/// The carry from the store of a building to the stash: it turns goods of a store into real carried items and brings
/// a carry to the stash. It knows no store and no building. The caller lowers its store by the amount that was
/// placed, in the same bundle that gets the new items, so goods are never in two places and never lost.
/// </summary>
internal static class StoreCarry
{
    /// <summary>
    /// Makes up to <paramref name="quantity"/> units of the item real in the carried storage of the survivor. Only
    /// the stacks of its cargo are filled up, never a stack of its own. When not all fits, the largest amount that
    /// fits is placed: a smaller amount never needs more room, so halving finds it. Gives the new inventory, the
    /// cargo with the new item ids in ascending order, and the amount placed. When nothing fits it gives the
    /// inventory of the bundle, the cargo as it was, and 0. The bundle is not changed: the caller decides.
    /// </summary>
    internal static (RunInventory inventory, ImmutableArray<long> cargo, int placed) Place(CampBundle bundle,
            RunDefinitions definitions, string survivorId, string definitionId, int quantity,
            ImmutableArray<long> cargo)
    {
        ArgumentNullException.ThrowIfNull(argument: bundle);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        RunInventory inventory = bundle.Inventory;
        int placed = 0;
        int refused = quantity;
        for (int amount = quantity; amount > placed; amount = placed + (refused - placed) / 2)
        {
            if (Fitting(bundle: bundle, definitions: definitions, survivorId: survivorId, definitionId: definitionId,
                    quantity: amount, cargo: cargo) is { } filled)
            {
                inventory = filled;
                placed = amount;
            }
            else
            {
                refused = amount;
            }
        }

        return (inventory, [.. cargo, .. inventory.Items.Select(selector: item => item.Id)
                .Where(predicate: id => id >= bundle.Inventory.NextItemId).Order()], placed);
    }

    /// <summary>
    /// Gives the haul return record: the survivor walks to the stash with the cargo as a hauler does. Afterwards
    /// <see cref="HaulDuty"/> owns the record by day and <see cref="ShelterDuty"/> at night, for every job. The
    /// product load of the workshop calls it. The wood of the sawmill does not: its record must be one that a player
    /// can tell from a loot haul.
    /// </summary>
    internal static CampPolicyOutcome Deliver(CampBundle bundle, CampActivity activity, ImmutableArray<long> cargo)
    {
        ArgumentNullException.ThrowIfNull(argument: bundle);
        ArgumentNullException.ThrowIfNull(argument: activity);
        return Walking(bundle: bundle, activity: new CampActivity(survivorId: activity.SurvivorId,
                kind: CampActivityKind.Hauling, targetId: RunWorld.StashId, stage: 1, reason: null, cargo: cargo,
                decidedAt: activity.DecidedAt));
    }

    /// <summary>
    /// Continues a record that brings goods to the stash, whatever its kind: it keeps the record and walks on, puts
    /// the cargo down within reach of the stash, and ends as Idle there or when there is no cargo. What the stash
    /// refuses stays carried and listed on the Idle record, and <see cref="HaulDuty"/> brings it by day and
    /// <see cref="ShelterDuty"/> at night. It has no rule for the time of day, because the night and the alarm are
    /// decided before it. <see cref="SawDuty"/> calls it for the wood of a lumberjack.
    /// </summary>
    internal static CampPolicyOutcome Carry(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        CampBundle bundle = context.Candidate;
        CampActivity left = activity;
        if (!activity.Cargo.IsEmpty)
        {
            if (!RunCampSupplies.AtStash(world: bundle.World, survivor: survivor))
            {
                return Walking(bundle: bundle, activity: activity);
            }

            (bundle, left) = RunCampPolicy.Deposit(candidate: bundle, definitions: context.Interval.Definitions,
                    activity: activity);
        }

        return new CampPolicyOutcome(candidate: bundle, activity: new CampActivity(survivorId: left.SurvivorId,
                kind: CampActivityKind.Idle, targetId: null, stage: 0, reason: null, cargo: left.Cargo,
                decidedAt: left.DecidedAt), targetX: null, reachSubunits: 0);
    }

    /// <summary>
    /// Tries to place exactly this amount; null when it does not fit. A stack count or an item id that is too large
    /// to count does not fit either.
    /// </summary>
    private static RunInventory? Fitting(CampBundle bundle, RunDefinitions definitions, string survivorId,
            string definitionId, int quantity, ImmutableArray<long> cargo)
    {
        try
        {
            return RunStash.PlaceNewCarried(inventory: bundle.Inventory, definitions: definitions,
                    population: bundle.Population, survivorId: survivorId, definitionId: definitionId,
                    quantity: quantity, topUp: cargo);
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    /// <summary>Gives the outcome that walks to the stash with this record.</summary>
    private static CampPolicyOutcome Walking(CampBundle bundle, CampActivity activity)
    {
        return new CampPolicyOutcome(candidate: bundle, activity: activity,
                targetX: RunCampSupplies.StashX(world: bundle.World),
                reachSubunits: RunCampSupplies.TripReach(world: bundle.World));
    }
}

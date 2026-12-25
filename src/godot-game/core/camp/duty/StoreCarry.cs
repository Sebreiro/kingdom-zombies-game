using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The carry from the store of a building to the stash: it turns goods of a store into real carried items and brings
/// a carry to the stash. The store always shrinks in the same bundle that gets the new items, so goods are never in
/// two places and never lost. <see cref="Products"/> does that for the bench of a workshop. <see cref="Place"/>
/// knows no store: there the caller lowers its store by the amount that was placed.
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
    /// Loads the finished recipes of the workshop, the oldest first, and gives the way to the stash with them; null
    /// when there is none or nothing fits. One finished recipe becomes items as a whole or stays on the bench, and
    /// the bench loses it only in the bundle that holds the items. A single product that does not fit the pack
    /// travels in a free hand. What does not fit is passed over, so a smaller product behind it still goes. Every
    /// item has full condition, because <see cref="RunStash"/> makes it, and nothing is drawn by chance. The caller
    /// checks the reach and the permission of the spot, and that the record has no cargo.
    /// </summary>
    internal static CampPolicyOutcome? Products(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity, CampStructure workshop)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: workshop);
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        var bench = WorkshopBench.Of(state: bundle.Camp.Works, siteId: workshop.Id);
        ImmutableArray<long> cargo = [];
        int index = 0;
        while (index < bench.Products.Length)
        {
            if (Loaded(bundle: bundle, definitions: definitions, survivorId: survivor.Id,
                    finished: bench.Products[index], cargo: cargo) is { } load)
            {
                (bundle, cargo) = (bundle.WithInventory(inventory: load.inventory), load.cargo);
                bench = bench.Taken(index: index);
            }
            else
            {
                index++;
            }
        }

        return cargo.IsEmpty ? null : Deliver(bundle: bundle.WithCamp(camp: bundle.Camp.WithWorks(
                works: WorkshopBench.Put(state: bundle.Camp.Works, bench: bench))), activity: activity, cargo: cargo);
    }

    /// <summary>
    /// Gives the haul return record: the survivor walks to the stash with the cargo as a hauler does. Afterwards
    /// <see cref="HaulDuty"/> owns the record by day and <see cref="ShelterDuty"/> at night, for every job. The
    /// product load of the workshop and the walk that makes room call it, the second one with the stage of
    /// <see cref="RoomWalk"/>. The wood of the sawmill does not: its record must be one that a player can tell from a
    /// loot haul.
    /// </summary>
    internal static CampPolicyOutcome Deliver(CampBundle bundle, CampActivity activity, ImmutableArray<long> cargo,
            int stage = 1)
    {
        ArgumentNullException.ThrowIfNull(argument: bundle);
        ArgumentNullException.ThrowIfNull(argument: activity);
        return Walking(bundle: bundle, activity: new CampActivity(survivorId: activity.SurvivorId,
                kind: CampActivityKind.Hauling, targetId: RunWorld.StashId, stage: stage, reason: null, cargo: cargo,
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
    /// Orders things for the way into the stash: what lies inside another one goes before it, else the lower id. So
    /// clothes or a bag are empty when they go, and the stash counts what was in them.
    /// </summary>
    internal static ImmutableArray<long> InsideFirst(RunInventory inventory, ImmutableArray<long> items)
    {
        return [.. items.OrderByDescending(keySelector: id => Depth(inventory: inventory, itemId: id))
                .ThenBy(keySelector: id => id)];
    }

    /// <summary>Gets in how many containers the item lies, plus one; 0 for an item that is gone.</summary>
    internal static int Depth(RunInventory inventory, long itemId)
    {
        return inventory.PathTo(itemId: itemId)?.Items.Length ?? 0;
    }

    /// <summary>
    /// Tries to place exactly this amount in the carried storage, topping up only stacks of the cargo; null when it
    /// does not fit. A stack count or an item id that is too large to count does not fit either.
    /// </summary>
    internal static RunInventory? Fitting(CampBundle bundle, RunDefinitions definitions, string survivorId,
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

    /// <summary>
    /// Makes one finished recipe real: its whole quantity in the pack, else a single item in a free hand, the first
    /// free one of <see cref="RunCombatRefill.Hands"/>. Gives the inventory and the cargo with the new ids; null when
    /// it does not fit as a whole.
    /// </summary>
    private static (RunInventory inventory, ImmutableArray<long> cargo)? Loaded(CampBundle bundle,
            RunDefinitions definitions, string survivorId, FinishedRecipe finished, ImmutableArray<long> cargo)
    {
        (RunInventory packed, ImmutableArray<long> listed, int placed) = Place(bundle: bundle,
                definitions: definitions, survivorId: survivorId, definitionId: finished.ProductId,
                quantity: finished.Quantity, cargo: cargo);
        if (placed == finished.Quantity)
        {
            return (packed, listed);
        }

        RunInventory? held = finished.Quantity != 1 ? null : RunCombatRefill.Hands
                .Select(selector: hand => RunStash.EquipNew(inventory: bundle.Inventory, definitions: definitions,
                        population: bundle.Population, survivorId: survivorId, slot: hand,
                        definitionId: finished.ProductId))
                .FirstOrDefault(predicate: equipped => equipped is not null);
        return held is null ? null : (held, cargo.Add(item: bundle.Inventory.NextItemId));
    }

    /// <summary>Gives the outcome that walks to the stash with this record.</summary>
    private static CampPolicyOutcome Walking(CampBundle bundle, CampActivity activity)
    {
        return new CampPolicyOutcome(candidate: bundle, activity: activity,
                targetX: RunCampSupplies.StashX(world: bundle.World),
                reachSubunits: RunCampSupplies.TripReach(world: bundle.World));
    }
}

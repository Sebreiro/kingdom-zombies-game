using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Is the one way in which the goods of a camp worker go into the stash. The stash decides what it takes
/// (<see cref="RunStash.Deposit"/>), also for a thing of an older save whose size has changed: a worker keeps what the
/// stash refuses and goes on with its job.
/// </summary>
internal static class CampDeposit
{
    /// <summary>
    /// Deposits the cargo the survivor still carries into the stash, stack-first, only within stash reach: items go
    /// in ascending ID order, but what lies inside another cargo item goes before it. A deposited or no-longer-carried
    /// ID leaves the cargo and an unfit item stays carried and listed. The same instances come back when nothing
    /// changes.
    /// </summary>
    internal static (CampBundle candidate, CampActivity activity) Deposit(CampBundle candidate,
            RunDefinitions definitions, CampActivity activity)
    {
        RunSurvivor? survivor = candidate.Population.Survivors.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.Id, y: activity.SurvivorId));
        if (survivor is null || !RunCampSupplies.AtStash(world: candidate.World, survivor: survivor))
        {
            return (candidate, activity);
        }

        RunInventory inventory = candidate.Inventory;
        ImmutableArray<long>.Builder kept = ImmutableArray.CreateBuilder<long>();
        foreach (long id in StoreCarry.InsideFirst(inventory: inventory, items: activity.Cargo))
        {
            ItemPath? path = inventory.PathTo(itemId: id);
            if (path is null || !path.IsCarriedBy(survivorId: survivor.Id))
            {
                continue;
            }

            RunInventory? deposited = RunStash.Deposit(inventory: inventory, definitions: definitions, expected: path);
            if (deposited is null)
            {
                kept.Add(item: id);
            }
            else
            {
                inventory = deposited;
            }
        }

        CampActivity next = kept.Count == activity.Cargo.Length ? activity : new CampActivity(
                survivorId: activity.SurvivorId, kind: activity.Kind, targetId: activity.TargetId,
                stage: activity.Stage, reason: activity.Reason, cargo: [.. kept.Order()],
                decidedAt: activity.DecidedAt);
        return (ReferenceEquals(objA: inventory, objB: candidate.Inventory) ? candidate
                : candidate.WithInventory(inventory: inventory), next);
    }
}

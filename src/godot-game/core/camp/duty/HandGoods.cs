using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The rule for goods that travel in a hand (specification 17.9, Bell): a product that is too large for the pack, for
/// example a bow. The survivor keeps them there also in danger and during an alarm, takes no weapon into its hands,
/// and never strikes or shoots with the goods. It fights only with a melee weapon of its own that its other hand holds
/// already. Without one it stays out of the fight and brings the goods to the stash. That holds for every job, also
/// for a survivor that just got a guard job.
/// </summary>
internal static class HandGoods
{
    /// <summary>
    /// Is true when the survivor can take part in a fight: no hand holds goods of its record, or the other hand holds a
    /// usable melee weapon that is no goods. Beside goods the fists do not count, and a bow does not, because it needs
    /// both hands.
    /// </summary>
    internal static bool Fights(RunInventory inventory, RunDefinitions definitions, string survivorId,
            CampActivity? activity)
    {
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ImmutableHashSet<long> goods = RunCampSupplies.Cargo(activity: activity);
        return !RunCombatRefill.Holds(inventory: inventory, survivorId: survivorId, items: goods)
                || RunCombatRefill.Hands.Any(predicate: hand => inventory.Equipped(survivorId: survivorId, slot: hand)
                        is { } held && !goods.Contains(item: held.Id)
                        && RunCombatRefill.Melee(item: held, definitions: definitions));
    }

    /// <summary>
    /// Is true when the survivor gets away from a near hostile while there is a way out: its job is no guard job, or it
    /// cannot take part in a fight because of the goods in its hand (<see cref="Fights"/>), whatever its job is. The
    /// safety rules ask this in place of the job alone, and a Fleeing record belongs to such a survivor
    /// (<see cref="RecordOwner"/>). A guard that has put the goods down fights again, and at the stash
    /// it puts them down at once (<see cref="PutDown"/>).
    /// </summary>
    internal static bool Flees(RunInventory inventory, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity? activity)
    {
        ArgumentNullException.ThrowIfNull(argument: survivor);
        return RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role)
                || !Fights(inventory: inventory, definitions: definitions, survivorId: survivor.Id,
                        activity: activity);
    }

    /// <summary>
    /// Puts the goods of a guard down before it decides: it is at the stash, a hostile is within its danger range, and
    /// the goods in its hand keep it out of the fight (<see cref="Fights"/>). All goods of its record go into the
    /// stash, so it defends in the same step and does not run past the stash with them. That holds also when a flight
    /// led the guard to the stash. The same bundle comes back for every other survivor, and when the stash refuses the
    /// goods: then the guard still flees.
    /// </summary>
    internal static CampBundle PutDown(CampPolicyContext context, RunSurvivor survivor)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        if (bundle.Camp.People.ActivityOf(survivorId: survivor.Id) is not { } activity
                || RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role)
                || !RunCampSafety.Threatened(world: bundle.World, survivor: survivor)
                || Fights(inventory: bundle.Inventory, definitions: definitions, survivorId: survivor.Id,
                        activity: activity))
        {
            return bundle;
        }

        (CampBundle free, CampActivity left) = RunCampPolicy.Deposit(candidate: bundle, definitions: definitions,
                activity: activity);
        return ReferenceEquals(objA: left, objB: activity) ? bundle : free.WithCamp(camp: free.Camp.WithPeople(
                people: free.Camp.People.WithActivity(activity: left)));
    }

    /// <summary>
    /// Decides a survivor that the bell calls and that cannot fight because of the goods in its hand: its work ends
    /// with the reservations released, and it walks to the stash and puts the goods down there. With empty hands it
    /// answers the bell at its next decision. While the way is not permitted, or when the stash has no room, it waits
    /// with the goods. Null when a hostile is within the danger range and there is a way out: then the flight of the
    /// safety rules decides, as it does without an alarm.
    /// </summary>
    internal static CampBundle? Away(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        CampBundle bundle = context.Candidate;
        RunWorld world = bundle.World;
        if (RunCampSafety.Threatened(world: world, survivor: survivor) && RunCampSafety.Escape(world: world,
                x: RunCampSafety.ContactX(world: world, survivor: survivor)) is not null)
        {
            return null;
        }

        RunCamp camp = bundle.Camp.WithPeople(people: bundle.Camp.People.Release(survivorId: survivor.Id));
        CampPolicyContext released = context with
        {
            Candidate = ReferenceEquals(objA: camp, objB: bundle.Camp) ? bundle : bundle.WithCamp(camp: camp),
        };
        return RunCampPolicy.Apply(context: released, survivor: survivor, outcome: StoreCarry.Carry(context: released,
                survivor: survivor, activity: new CampActivity(survivorId: activity.SurvivorId,
                        kind: CampActivityKind.Hauling, targetId: RunWorld.StashId, stage: 1, reason: null,
                        cargo: activity.Cargo, decidedAt: activity.DecidedAt)));
    }
}

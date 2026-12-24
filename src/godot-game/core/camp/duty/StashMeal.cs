using System.Collections.Immutable;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Says whether a walk to the stash for food helps a survivor, and makes the room for it. The trial is the very call
/// that takes the food at the stash, and only its answer is kept (<see cref="CampTrials"/>). So nobody walks to food
/// that its full pack cannot take, and nobody stands at the stash for it for ever.
/// </summary>
internal static class StashMeal
{
    /// <summary>Is true when the stash has food and the survivor has room for one item of it now.</summary>
    internal static bool Fits(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        return context.Interval.Trials.Ask(context: context, survivor: survivor, activity: activity,
                question: "one meal", trial: () => Taken(context: context, inventory: context.Candidate.Inventory,
                        survivorId: survivor.Id, cargo: RunCampSupplies.Cargo(activity: activity)));
    }

    /// <summary>
    /// Makes room for a meal (<see cref="PackRoom"/>) for a hungry survivor without food whose pack takes none: the
    /// walk to the stash with what is in the way, and at the stash the deposit in the same step. The food rule asks
    /// this on every step before the duties, so no other work turns the survivor round on the way. Null when the stash
    /// has no food, when nothing helps and while the walk is not permitted: then the survivor goes on with its work.
    /// </summary>
    internal static CampPolicyOutcome? Room(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        if (RunCampSupplies.StashFood(inventory: bundle.Inventory, definitions: definitions) < 1)
        {
            return null;
        }

        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        CampPolicyOutcome? walk = PackRoom.Plan(context: context, survivor: survivor, activity: activity,
                goods: "a meal", fits: inventory => RunCampSupplies.MealItem(inventory: inventory,
                        definitions: definitions, survivorId: survivor.Id, cargo: cargo) is not null
                        || Taken(context: context, inventory: inventory, survivorId: survivor.Id, cargo: cargo)).Walk;
        return walk is { Activity.Kind: CampActivityKind.Hauling }
                && RunCampSupplies.AtStash(world: bundle.World, survivor: survivor)
                ? StoreCarry.Carry(context: context with { Candidate = walk.Candidate }, survivor: survivor,
                        activity: walk.Activity) : walk;
    }

    /// <summary>Is true when one item of food moves from the stash into the pack on this inventory.</summary>
    private static bool Taken(CampPolicyContext context, RunInventory inventory, string survivorId,
            ImmutableHashSet<long> cargo)
    {
        RunDefinitions definitions = context.Interval.Definitions;
        return RunCampSupplies.Withdraw(inventory: inventory, definitions: definitions,
                population: context.Candidate.Population, survivorId: survivorId,
                definitionIds: [.. definitions.Food.Keys], quantity: 1, cargo: cargo).moved > 0;
    }
}

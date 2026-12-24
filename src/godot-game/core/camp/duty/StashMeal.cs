using System.Collections.Immutable;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Says whether a walk to the stash for food helps a survivor, and makes the room for it. The trial is the very call
/// that takes the food at the stash, and its result is not kept. So nobody walks to food that its full pack cannot
/// take, and nobody stands at the stash for it for ever.
/// </summary>
internal static class StashMeal
{
    /// <summary>Is true when the stash has food and the survivor has room for one item of it now.</summary>
    internal static bool Fits(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, ImmutableHashSet<long> cargo)
    {
        return RunCampSupplies.Withdraw(inventory: inventory, definitions: definitions, population: population,
                survivorId: survivorId, definitionIds: [.. definitions.Food.Keys], quantity: 1, cargo: cargo).moved > 0;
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
        if (RunCampSupplies.StashFood(inventory: bundle.Inventory, definitions: definitions) < 1
                || RunCampSafety.Permit(camp: bundle.Camp, world: bundle.World, fromX: RunCampSafety.ContactX(
                        world: bundle.World, survivor: survivor), toX: RunCampSupplies.StashX(world: bundle.World))
                        is not null)
        {
            return null;
        }

        CampPolicyOutcome? walk = PackRoom.Make(bundle: bundle, definitions: definitions, survivor: survivor,
                activity: activity, fits: inventory => RunCampSupplies.MealItem(inventory: inventory,
                        definitions: definitions, survivorId: survivor.Id, cargo: []) is not null
                        || Fits(inventory: inventory, definitions: definitions, population: bundle.Population,
                                survivorId: survivor.Id, cargo: []));
        return walk is { Activity.Kind: CampActivityKind.Hauling }
                && RunCampSupplies.AtStash(world: bundle.World, survivor: survivor)
                ? StoreCarry.Carry(context: context with { Candidate = walk.Candidate }, survivor: survivor,
                        activity: walk.Activity) : walk;
    }
}

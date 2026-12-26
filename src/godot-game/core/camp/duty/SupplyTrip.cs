using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Says what a food or arrow trip to the stash is for. <see cref="UpkeepDuty"/> starts these trips and ends them.
/// </summary>
internal static class SupplyTrip
{
    /// <summary>
    /// Is true for a D-26 meal trip: RestockingFood at Stage 1, and every food trip of an unemployed survivor. So a
    /// survivor that loses its job on a reserve trip takes one meal at most.
    /// </summary>
    internal static bool ForMeal(RunDefinitions definitions, RunSurvivor survivor, CampActivity? activity)
    {
        return activity is { Kind: CampActivityKind.RestockingFood } && (activity.Stage == 1
                || StringComparer.Ordinal.Equals(x: survivor.Role, y: definitions.InitialRole));
    }

    /// <summary>
    /// Is true while the purpose of the trip remains: the reserve is below its target or the survivor is hungry, and
    /// the stash has what it needs. A meal trip counts only the hunger.
    /// </summary>
    internal static bool Helps(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity)
    {
        ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
        return activity.Kind == CampActivityKind.RestockingFood
                ? (!ForMeal(definitions: definitions, survivor: survivor, activity: activity)
                        && RunCampSupplies.ReserveFood(inventory: bundle.Inventory, definitions: definitions,
                                survivorId: survivor.Id, cargo: cargo) < definitions.Camp.Food.NpcReserveItems
                        || RunCampSupplies.Hungry(survivor: survivor, definitions: definitions))
                        && RunCampSupplies.StashFood(inventory: bundle.Inventory, definitions: definitions) > 0
                : RunCampSupplies.CarriedArrows(inventory: bundle.Inventory, survivorId: survivor.Id, cargo: cargo)
                        < RunCampSupplies.ArrowTarget(definitions: definitions, role: survivor.Role)
                        && RunStash.StashQuantity(inventory: bundle.Inventory,
                                definitionId: RunCombatRefill.ArrowItem) > 0;
    }
}

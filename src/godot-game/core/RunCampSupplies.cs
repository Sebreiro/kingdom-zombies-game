using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

/// <summary>
/// Pure survivor supply rules for camp NPCs (07-15, R12): DT-08 hunger, the meal choice and the reserve food and
/// arrow top-ups at the stash. Every function reads Core state and returns a candidate; nothing here publishes.
/// </summary>
internal static class RunCampSupplies
{
    /// <summary>
    /// Is true when Health is at or below the DT-08 health fraction of the maximum, or Stamina at or below the
    /// stamina fraction of the maximum (at-or-below-either, exact decimals).
    /// </summary>
    internal static bool Hungry(RunPopulation.Survivor survivor, RunDefinitions definitions)
    {
        RunCampDefinitions.FoodSettings food = definitions.Camp.Food;
        return survivor.Health <= food.NpcHealthThreshold * definitions.MaximumHealth
                || survivor.Stamina <= food.NpcStaminaThreshold * definitions.MaximumStamina;
    }

    /// <summary>Gets the activity's cargo item IDs as a set; a missing activity has none.</summary>
    internal static ImmutableHashSet<long> Cargo(RunCampPeople.Activity? activity)
    {
        return activity is null || activity.Cargo.IsDefaultOrEmpty ? [] : [.. activity.Cargo];
    }

    /// <summary>
    /// Chooses the carried food item the survivor eats next: a reserve stack outside its cargo before a cargo stack,
    /// then the lowest item ID; null when it carries no food.
    /// </summary>
    internal static RunInventory.Item? MealItem(RunInventory inventory, RunDefinitions definitions, string survivorId,
            ImmutableHashSet<long> cargo)
    {
        return inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: item => item.Quantity >= 1 && definitions.Food.ContainsKey(key: item.DefinitionId))
                .OrderBy(keySelector: item => cargo.Contains(item: item.Id))
                .ThenBy(keySelector: item => item.Id).FirstOrDefault();
    }
}

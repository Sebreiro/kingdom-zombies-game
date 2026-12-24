using System.Collections.Immutable;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Says whether a walk to the stash for food helps a survivor. The trial is the very call that takes the food at the
/// stash, and its result is not kept. So nobody walks to food that its full pack cannot take, and nobody stands at the
/// stash for it for ever.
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
}

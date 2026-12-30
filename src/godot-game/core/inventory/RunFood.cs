using System;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Inventory;

/// <summary>Prepares one carried food consumption and the survivor's matching vitals change.</summary>
internal static class RunFood
{
    /// <summary>
    /// Prepares one meal from the survivor's carried food. The single <c>Survivor.FoodAvailableAt</c> records when
    /// the survivor may eat next (B-10): an NPC meal passes the DT-08 NPC cooldown in
    /// <paramref name="cooldownMilliseconds"/>, a controlled meal passes nothing and keeps the player cooldown, and a
    /// control change never rewrites the stored value. A survivor that is down cannot eat.
    /// </summary>
    internal static FoodStatus Prepare(RunPublication current, RunSurvivor survivor,
            FoodRequest request, out RunInventory? inventory, out RunSurvivor? fed,
            decimal? cooldownMilliseconds = null)
    {
        inventory = null;
        fed = null;
        if (survivor.IsDown(now: current.ElapsedMilliseconds))
        {
            return FoodStatus.Rejected;
        }

        RunDefinitions definitions = current.Definitions;
        ItemPath expected = request.Expected;
        if (expected.Items.IsDefaultOrEmpty || !expected.IsCarriedBy(survivorId: survivor.Id)
                || !definitions.Food.TryGetValue(key: expected.Item.DefinitionId, value: out FoodNutrition? nutrition))
        {
            return FoodStatus.InvalidFood;
        }

        if (request.QuickSlot is { } slot && RunQuickReferences.Resolve(inventory: current.Inventory,
                definitions: definitions, survivorId: survivor.Id, slot: slot)?.Item.Id != expected.Item.Id)
        {
            return FoodStatus.StaleFood;
        }

        if (survivor.FoodAvailableAt is { } ready && current.ElapsedMilliseconds < ready)
        {
            return FoodStatus.Cooldown;
        }

        inventory = RunQuickReferences.SpendCarriedFood(inventory: current.Inventory, definitions: definitions,
                survivorId: survivor.Id, expected: expected);
        if (inventory is null)
        {
            return FoodStatus.StaleFood;
        }

        fed = survivor with
        {
            Health = Math.Min(val1: definitions.MaximumHealth, val2: survivor.Health + nutrition.Health),
            Stamina = Math.Min(val1: definitions.MaximumStamina, val2: survivor.Stamina + nutrition.Stamina),
            FoodAvailableAt = current.ElapsedMilliseconds + (cooldownMilliseconds ?? definitions.Vitals.FoodCooldown),
            EatAt = current.ElapsedMilliseconds,
        };
        return FoodStatus.Consumed;
    }
}

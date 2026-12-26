using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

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
    internal static bool Hungry(RunSurvivor survivor, RunDefinitions definitions)
    {
        FoodSettings food = definitions.Camp.Food;
        return survivor.Health <= food.NpcHealthThreshold * definitions.MaximumHealth
                || survivor.Stamina <= food.NpcStaminaThreshold * definitions.MaximumStamina;
    }

    /// <summary>Gets the activity's cargo item IDs as a set; a missing activity has none.</summary>
    internal static ImmutableHashSet<long> Cargo(CampActivity? activity)
    {
        return activity is null || activity.Cargo.IsDefaultOrEmpty ? [] : [.. activity.Cargo];
    }

    /// <summary>
    /// Chooses the carried food item the survivor eats next: a reserve stack outside its cargo before a cargo stack,
    /// then the lowest item ID; null when it carries no food.
    /// </summary>
    internal static InventoryItem? MealItem(RunInventory inventory, RunDefinitions definitions, string survivorId,
            ImmutableHashSet<long> cargo)
    {
        return inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: item => item.Quantity >= 1 && definitions.Food.ContainsKey(key: item.DefinitionId))
                .OrderBy(keySelector: item => cargo.Contains(item: item.Id))
                .ThenBy(keySelector: item => item.Id).FirstOrDefault();
    }

    /// <summary>Is true when the DT-07 role requires an item of the configured bow preference.</summary>
    internal static bool BowRole(RunDefinitions definitions, string role)
    {
        EquipmentPolicy equipment = definitions.Camp.Jobs.Equipment;
        return definitions.Camp.Jobs.TryGetRole(id: role, role: out JobRole? found)
                && found.RequiredItems.Any(predicate: id => equipment.BowPreference.Contains(item: id,
                        equalityComparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// Is true when the DT-07 role defends, requires items and every one is in the melee preference. Only a role
    /// whose work list has <c>defend</c> is armed like a guard. A job whose tool is also a melee weapon is not.
    /// </summary>
    internal static bool MeleeRole(RunDefinitions definitions, string role)
    {
        EquipmentPolicy equipment = definitions.Camp.Jobs.Equipment;
        return !RunCampSafety.IsCivilian(definitions: definitions, role: role)
                && definitions.Camp.Jobs.TryGetRole(id: role, role: out JobRole? found)
                && !found.RequiredItems.IsEmpty && found.RequiredItems.All(predicate: id =>
                        equipment.MeleePreference.Contains(item: id, equalityComparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// Gets the role's arrow reserve including the hand stack: 0 unless a bow role, the hunter reserve for a civilian
    /// bow role and the archer reserve for a bow role that defends; derived from DT-07, never from a role ID.
    /// </summary>
    internal static int ArrowTarget(RunDefinitions definitions, string role)
    {
        EquipmentPolicy equipment = definitions.Camp.Jobs.Equipment;
        return !BowRole(definitions: definitions, role: role) ? 0
                : RunCampSafety.IsCivilian(definitions: definitions, role: role) ? equipment.HunterArrowReserve
                        : equipment.ArcherArrowReserve;
    }

    /// <summary>Counts the carried food outside the cargo.</summary>
    internal static int ReserveFood(RunInventory inventory, RunDefinitions definitions, string survivorId,
            ImmutableHashSet<long> cargo)
    {
        return inventory.CarriedBy(survivorId: survivorId).Where(predicate: item => !cargo.Contains(item: item.Id)
                && definitions.Food.ContainsKey(key: item.DefinitionId)).Sum(selector: item => item.Quantity);
    }

    /// <summary>Counts the carried arrows outside the cargo, in the hands and in storage.</summary>
    internal static int CarriedArrows(RunInventory inventory, string survivorId, ImmutableHashSet<long> cargo)
    {
        return inventory.CarriedBy(survivorId: survivorId).Where(predicate: item => !cargo.Contains(item: item.Id)
                && RunCombatRefill.IsArrow(item: item)).Sum(selector: item => item.Quantity);
    }

    /// <summary>Counts the food in direct stash cells.</summary>
    internal static int StashFood(RunInventory inventory, RunDefinitions definitions)
    {
        return definitions.Food.Keys.Sum(selector: id => RunStash.StashQuantity(inventory: inventory,
                definitionId: id));
    }

    /// <summary>
    /// Is true after 5 s of calm (DT-07 restock rule): the delivered safe-rest clock RestStartedAt is set and at least
    /// the restock interval old, and FlinchAt is null or at least as old. Rest restarts on any hostile within 12 u and
    /// any stamina spend, and FlinchAt marks hits from beyond 12 u; this is the single calm authority.
    /// </summary>
    internal static bool Calm(RunSurvivor survivor, RunDefinitions definitions, long now)
    {
        decimal calm = definitions.Camp.Jobs.Equipment.RestockCalmMilliseconds;
        return survivor.RestStartedAt is { } rest && now - rest >= calm
                && (survivor.FlinchAt is not { } flinch || now - flinch >= calm);
    }

    /// <summary>
    /// Gets the stash anchor's contact x, or the main building's x when no stash anchor exists (the stash stands at
    /// the main building): the one stash position every duty walks to (07-29 1B-IN-03).
    /// </summary>
    internal static long StashX(RunWorld world)
    {
        foreach (WorldAnchor anchor in world.Anchors)
        {
            if (anchor.Kind == WorldAccess.Stash && StringComparer.Ordinal.Equals(x: anchor.Id,
                    y: RunWorld.StashId))
            {
                return anchor.Contact.X;
            }
        }

        return world.MainBuilding.X;
    }

    /// <summary>
    /// Is true when the survivor's contact reaches the stash anchor (the research A6 rule): the one stash-reach test
    /// of every duty (07-29 1B-IN-03).
    /// </summary>
    internal static bool AtStash(RunWorld world, RunSurvivor survivor)
    {
        return world.Reachable(actor: world.ActorContact(survivor: survivor), kind: WorldAccess.Stash,
                id: RunWorld.StashId);
    }

    /// <summary>Gets the walking reach of a stash trip: one unit inside the stash reach.</summary>
    internal static long TripReach(RunWorld world)
    {
        return (world.Settings.StashUnits - 1) * RunWorld.SubunitsPerUnit;
    }

    /// <summary>
    /// Withdraws up to <paramref name="quantity"/> units of the definitions from direct stash stacks in ascending item
    /// ID: arrows first fill an empty arrow hand beside a held bow, then merge into carried non-cargo stacks, then
    /// move or split into free carried cells. Every step passes IsValid and it stops at the first placement that does
    /// not fit, so capacity limits the reserve; returns the inventory and the moved quantity.
    /// </summary>
    internal static (RunInventory inventory, int moved) Withdraw(RunInventory inventory, RunDefinitions definitions,
            RunPopulation population, string survivorId, ImmutableArray<string> definitionIds, int quantity,
            ImmutableHashSet<long> cargo)
    {
        int moved = 0;
        while (moved < quantity && inventory.Items.Where(predicate: item => item.Location is StashCell
                && definitionIds.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal))
                .OrderBy(keySelector: item => item.Id).FirstOrDefault() is { } source)
        {
            (RunInventory placed, int count)? step = Place(inventory: inventory, definitions: definitions,
                    population: population, survivorId: survivorId, source: source,
                    take: Math.Min(val1: quantity - moved, val2: source.Quantity), cargo: cargo);
            if (step is not { } done)
            {
                break;
            }

            (inventory, moved) = (done.placed, moved + done.count);
        }

        return (inventory, moved);
    }

    /// <summary>
    /// Tops the survivor's reserves up at the stash: food (every DT-08 food definition) up to the NPC reserve, then
    /// arrows up to <see cref="ArrowTarget"/>, both within capacity; the same instance comes back when nothing moves.
    /// </summary>
    internal static RunInventory TopUp(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, ImmutableHashSet<long> cargo)
    {
        int food = definitions.Camp.Food.NpcReserveItems - ReserveFood(inventory: inventory, definitions: definitions,
                survivorId: survivor.Id, cargo: cargo);
        if (food > 0)
        {
            (inventory, _) = Withdraw(inventory: inventory, definitions: definitions, population: population,
                    survivorId: survivor.Id, definitionIds: [.. definitions.Food.Keys], quantity: food, cargo: cargo);
        }

        int arrows = ArrowTarget(definitions: definitions, role: survivor.Role) - CarriedArrows(inventory: inventory,
                survivorId: survivor.Id, cargo: cargo);
        if (arrows > 0)
        {
            (inventory, _) = Withdraw(inventory: inventory, definitions: definitions, population: population,
                    survivorId: survivor.Id, definitionIds: [RunCombatRefill.ArrowItem], quantity: arrows,
                    cargo: cargo);
        }

        return inventory;
    }

    private static (RunInventory placed, int count)? Place(RunInventory inventory, RunDefinitions definitions,
            RunPopulation population, string survivorId, InventoryItem source, int take,
            ImmutableHashSet<long> cargo)
    {
        if (RunCombatRefill.IsArrow(item: source) && ArrowHand(inventory: inventory, survivorId: survivorId,
                cargo: cargo) is { } hand && Transfer(inventory: inventory, source: source, take: take,
                        destination: new Equipment(survivorId: survivorId, slot: hand))
                is { } held && Valid(inventory: held, definitions: definitions, population: population))
        {
            return (held, take);
        }

        InventoryItem[] targets = [.. inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: item => Mergeable(item: item, source: source, definitions: definitions, cargo: cargo))
                .OrderBy(keySelector: item => item.Id)];
        foreach (InventoryItem target in targets)
        {
            RunInventory? merged = RunItemTransfer.Merge(inventory: inventory, definitions: definitions,
                    expectedSource: inventory.PathTo(itemId: source.Id),
                    expectedDestination: inventory.PathTo(itemId: target.Id),
                    amount: take < source.Quantity ? take : null);
            if (merged is not null && Valid(inventory: merged, definitions: definitions, population: population))
            {
                return (merged, (merged.Find(itemId: target.Id)?.Quantity ?? target.Quantity) - target.Quantity);
            }
        }

        return RunCombatRefill.FreeCarriedCell(inventory: inventory, definitions: definitions, survivorId: survivorId,
                itemId: source.Id) is { } cell && Transfer(inventory: inventory, source: source, take: take,
                        destination: cell) is { } stored
                && Valid(inventory: stored, definitions: definitions, population: population) ? (stored, take) : null;
    }

    private static bool Mergeable(InventoryItem item, InventoryItem source, RunDefinitions definitions,
            ImmutableHashSet<long> cargo)
    {
        return !cargo.Contains(item: item.Id) && !item.StorageGrid.HasValue && item.Condition == source.Condition
                && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: source.DefinitionId)
                && item.Quantity < definitions.Items[item.DefinitionId].MaxStack;
    }

    /// <summary>Finds the empty hand beside an own bow. A bow of the cargo gets no arrows.</summary>
    private static string? ArrowHand(RunInventory inventory, string survivorId, ImmutableHashSet<long> cargo)
    {
        foreach (string hand in RunCombatRefill.Hands)
        {
            string other = RunCombatRefill.Hands.Single(predicate: slot => !StringComparer.Ordinal.Equals(x: slot,
                    y: hand));
            if (inventory.Equipped(survivorId: survivorId, slot: other) is { } bow && RunCombatRefill.IsBow(item: bow)
                    && !cargo.Contains(item: bow.Id)
                    && inventory.Equipped(survivorId: survivorId, slot: hand) is null)
            {
                return hand;
            }
        }

        return null;
    }

    private static RunInventory? Transfer(RunInventory inventory, InventoryItem source, int take,
            InventoryLocation destination)
    {
        ItemPath? path = inventory.PathTo(itemId: source.Id);
        return take >= source.Quantity
                ? RunItemTransfer.Move(inventory: inventory, expected: path, destination: destination)
                : RunItemTransfer.Split(inventory: inventory, expected: path, quantity: take, destination: destination);
    }

    private static bool Valid(RunInventory inventory, RunDefinitions definitions, RunPopulation population)
    {
        return RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population);
    }
}

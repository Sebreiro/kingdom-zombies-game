using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The borrowing rule of the bell (specification 17.9, Bell). A survivor that answers the bell takes a weapon from
/// the stash only when that weapon does more damage than the best weapon it carries; equal damage is not more.
/// It looks first for a free melee weapon of the alarm settings, in their order, and else for the bow of the
/// settings with arrows. With nothing better it fights with what it has, a tool or the fists. Which weapons may
/// be borrowed and how many arrows go with the bow is content of the alarm settings, and the damage is content
/// of the combat settings; no number and no item of the rule is named here.
/// <para>
/// The survivor keeps what it holds. To free a hand it puts the thing into its own carried storage, never into the
/// stash and never on the ground. A bow cannot be held beside a tool or a melee weapon, so the other thing is
/// stowed first. When there is no room to keep everything, nothing is taken. Goods that the survivor carries for
/// the camp are never touched. No item is made or lost.
/// </para>
/// </summary>
internal static class AlarmBorrow
{
    /// <summary>
    /// Chooses the stash weapon that the survivor would take now, or null. It changes nothing. The candidates are
    /// the melee weapons of the alarm settings in their order, then the bow. A candidate is taken when its damage
    /// is above the best damage the survivor carries outside its cargo, a usable item of it lies in a direct stash
    /// cell (the best condition first, then the lowest id), the stash holds an arrow when it is the bow, and the
    /// survivor has room to keep what its hands hold. A carried bow counts as a weapon only with a carried arrow.
    /// </summary>
    internal static InventoryItem? Choose(RunInventory inventory, RunDefinitions definitions,
            RunPopulation population, RunSurvivor survivor, ImmutableHashSet<long> cargo)
    {
        AlarmSettings settings = definitions.Camp.Buildings.Alarm;
        decimal best = Best(inventory: inventory, definitions: definitions, survivor: survivor, cargo: cargo);
        return settings.BorrowMelee.Add(item: settings.BorrowBow)
                .Select(selector: id => Offer(inventory: inventory, definitions: definitions,
                        population: population, survivor: survivor, definitionId: id, best: best))
                .FirstOrDefault(predicate: weapon => weapon is not null);
    }

    /// <summary>
    /// Takes the chosen weapon at the stash and gives the inventory after it, or null when nothing may change. The
    /// hands are freed by stowing, the weapon moves into an empty hand, and with the bow come arrows from the
    /// stash, up to the number of the alarm settings. A bow without an arrow is not taken. The caller checks that
    /// the survivor stands at the stash.
    /// </summary>
    internal static RunInventory? Take(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, InventoryItem weapon, ImmutableHashSet<long> cargo)
    {
        AlarmSettings settings = definitions.Camp.Buildings.Alarm;
        bool bow = StringComparer.Ordinal.Equals(x: weapon.DefinitionId, y: settings.BorrowBow);
        if (Freed(inventory: inventory, definitions: definitions, population: population, survivor: survivor,
                bow: bow) is not { } freed || EmptyHand(inventory: freed, survivorId: survivor.Id) is not { } hand)
        {
            return null;
        }

        RunInventory armed = CampEquipmentTransfers.Execute(inventory: freed, definitions: definitions,
                population: population, survivor: survivor,
                plan: [new EquipmentChange(slot: hand, itemId: weapon.Id)], cargo: cargo, atStash: true);
        if (armed.Equipped(survivorId: survivor.Id, slot: hand)?.Id != weapon.Id)
        {
            return null;
        }

        if (!bow)
        {
            return armed;
        }

        (RunInventory supplied, int arrows) = RunCampSupplies.Withdraw(inventory: armed, definitions: definitions,
                population: population, survivorId: survivor.Id, definitionIds: [RunCombatRefill.ArrowItem],
                quantity: settings.BorrowedArrows, cargo: cargo);
        return arrows > 0 ? supplied : null;
    }

    /// <summary>
    /// Gives the best damage the survivor carries outside its cargo: the highest damage of its usable weapons,
    /// where the bow of the settings counts only when it also carries an arrow, or the damage of the fists when it
    /// carries no such weapon.
    /// </summary>
    private static decimal Best(RunInventory inventory, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo)
    {
        string bow = definitions.Camp.Buildings.Alarm.BorrowBow;
        bool arrows = RunCampSupplies.CarriedArrows(inventory: inventory, survivorId: survivor.Id, cargo: cargo) > 0;
        return inventory.CarriedBy(survivorId: survivor.Id)
                .Where(predicate: item => !cargo.Contains(item: item.Id) && RunCombatRefill.Usable(item: item)
                        && definitions.Combat.Weapons.ContainsKey(key: item.DefinitionId)
                        && (arrows || !StringComparer.Ordinal.Equals(x: item.DefinitionId, y: bow)))
                .Select(selector: item => definitions.Combat.Weapons[item.DefinitionId].Damage)
                .DefaultIfEmpty(defaultValue: definitions.Combat.Fists.Damage).Max();
    }

    /// <summary>
    /// Gives the free stash item of one candidate, or null when the candidate does not pass: it has no attack row,
    /// its damage is not above the best carried, no usable item of it lies in a direct stash cell, the stash holds
    /// no arrow for the bow, or the survivor has no room to keep what its hands hold.
    /// </summary>
    private static InventoryItem? Offer(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, string definitionId, decimal best)
    {
        bool bow = StringComparer.Ordinal.Equals(x: definitionId, y: definitions.Camp.Buildings.Alarm.BorrowBow);
        if (!definitions.Combat.Weapons.TryGetValue(key: definitionId, value: out AttackDefinition? attack)
                || attack.Damage <= best
                || (bow && RunStash.StashQuantity(inventory: inventory, definitionId: RunCombatRefill.ArrowItem) <= 0))
        {
            return null;
        }

        InventoryItem? free = inventory.Items
                .Where(predicate: item => item.Location is StashCell && RunCombatRefill.Usable(item: item)
                        && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: definitionId))
                .OrderByDescending(keySelector: item => item.Condition ?? decimal.MaxValue)
                .ThenBy(keySelector: item => item.Id).FirstOrDefault();
        return free is not null && Freed(inventory: inventory, definitions: definitions, population: population,
                survivor: survivor, bow: bow) is not null ? free : null;
    }

    /// <summary>
    /// Frees the hands for the weapon by stowing into the carried storage, and gives the inventory, or null when
    /// something does not fit. For the bow every hand item but arrows is stowed. For a melee weapon a held bow is
    /// stowed; then, when no hand is empty, the hand item with the lowest damage is stowed (an item that is no
    /// usable weapon counts as 0, the left hand first when equal). Afterwards a hand is empty. The room test of
    /// the choice and the take both run this one method, so they cannot differ.
    /// </summary>
    private static RunInventory? Freed(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, bool bow)
    {
        string settingsBow = definitions.Camp.Buildings.Alarm.BorrowBow;
        RunInventory? work = inventory;
        foreach (string hand in RunCombatRefill.Hands)
        {
            if (work?.Equipped(survivorId: survivor.Id, slot: hand) is { } held && (bow
                    ? !RunCombatRefill.IsArrow(item: held)
                    : RunCombatRefill.IsBow(item: held)
                            || StringComparer.Ordinal.Equals(x: held.DefinitionId, y: settingsBow)))
            {
                work = RunCombatRefill.Stow(inventory: work, definitions: definitions, population: population,
                        survivorId: survivor.Id, itemId: held.Id);
            }
        }

        if (work is null || EmptyHand(inventory: work, survivorId: survivor.Id) is not null)
        {
            return work;
        }

        InventoryItem spare = RunCombatRefill.Hands
                .Select(selector: hand => work.Equipped(survivorId: survivor.Id, slot: hand))
                .OfType<InventoryItem>()
                .OrderBy(keySelector: item => Damage(definitions: definitions, item: item)).First();
        return RunCombatRefill.Stow(inventory: work, definitions: definitions, population: population,
                survivorId: survivor.Id, itemId: spare.Id);
    }

    private static string? EmptyHand(RunInventory inventory, string survivorId)
    {
        return RunCombatRefill.Hands.FirstOrDefault(predicate: hand =>
                inventory.Equipped(survivorId: survivorId, slot: hand) is null);
    }

    private static decimal Damage(RunDefinitions definitions, InventoryItem item)
    {
        return RunCombatRefill.Usable(item: item) && definitions.Combat.Weapons.TryGetValue(
                key: item.DefinitionId, value: out AttackDefinition? attack) ? attack.Damage : 0;
    }
}

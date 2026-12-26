using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The weapon rule of the bell (specification 17.9, Bell). In an alarm a survivor fights with the strongest weapon
/// it has. <see cref="Draw"/> brings its own strongest weapon from the carried storage into a hand: nothing is
/// borrowed and nothing is owed. <see cref="Choose"/> and <see cref="Take"/> borrow from the stash only what is
/// stronger than everything the survivor carries; equal damage is not more.
/// <para>
/// A survivor with a bow of its own and no arrow borrows arrows for it, before any weapon. Else it takes a free melee
/// weapon of the alarm settings, in their order, and else the bow of the settings with arrows. It never takes a
/// second weapon of a kind that it carries in a usable state. With nothing better it fights with what it has, a tool
/// or the fists. Which weapons may be borrowed and how many arrows go with a bow is content of the alarm settings,
/// and the damage is content of the combat settings; no number and no item of the rule is named here. A weapon
/// without a reach is one that shoots arrows.
/// </para>
/// <para>
/// The survivor keeps what it holds. To free a hand it puts the thing into its own carried storage, never into the
/// stash and never on the ground. A bow cannot be held beside a tool or a melee weapon, so the other thing is
/// stowed first. When there is no room to keep everything, nothing is taken. Goods that the survivor carries for
/// the camp are never touched: while a hand holds goods, no weapon is drawn and none is borrowed. No item is made or
/// lost.
/// </para>
/// </summary>
internal static class AlarmBorrow
{
    /// <summary>
    /// Brings the strongest weapon the survivor can fight with into a hand, when it lies in the carried storage and
    /// does more damage than everything the hands can strike with. A weapon that finds no room for what the hands
    /// hold is passed over for the next strongest. A drawn bow gets carried arrows into the other hand. The same
    /// instance comes back when nothing moves, also when the hands could not attack after the draw. Each draw raises
    /// the damage of the hands, so there is no loop.
    /// </summary>
    internal static RunInventory Draw(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, ImmutableHashSet<long> cargo)
    {
        if (RunCombatRefill.Holds(inventory: inventory, survivorId: survivor.Id, items: cargo))
        {
            return inventory;
        }

        InventoryItem[] ready = Ready(inventory: inventory, definitions: definitions, survivor: survivor,
                cargo: cargo);
        decimal held = Strongest(definitions: definitions, weapons: ready.Where(predicate: RunCombatRefill.InHand));
        RunInventory? drawn = ready.Where(predicate: item => !RunCombatRefill.InHand(item: item)
                && Damage(definitions: definitions, item: item) > held)
                .OrderByDescending(keySelector: item => Damage(definitions: definitions, item: item))
                .ThenByDescending(keySelector: item => item.Condition ?? decimal.MaxValue)
                .ThenBy(keySelector: item => item.Id)
                .Select(selector: item => Armed(inventory: inventory, definitions: definitions,
                        population: population, survivor: survivor, weapon: item, cargo: cargo))
                .FirstOrDefault(predicate: armed => armed is not null);
        if (drawn is null)
        {
            return inventory;
        }

        RunInventory loaded = RunCombatRefill.Refill(inventory: drawn, definitions: definitions,
                population: population, survivorId: survivor.Id, excluded: cargo) ?? drawn;
        return RunCombatRefill.Ready(inventory: loaded, definitions: definitions, survivorId: survivor.Id)
                ? loaded : inventory;
    }

    /// <summary>
    /// Chooses the weapon that a visit to the stash would make ready now, or null. It changes nothing. First the own
    /// bow of a survivor without arrows, when the stash holds an arrow. Then the melee weapons of the alarm settings
    /// in their order, then the bow. A stash candidate is taken when the survivor carries no usable weapon of its
    /// kind, a usable item of it lies in a direct stash cell (the best condition first, then the lowest id) and the
    /// stash holds an arrow when it is the bow. Every candidate must do more damage than the best weapon the survivor
    /// carries outside its cargo, and the survivor must have room to keep what its hands hold.
    /// </summary>
    internal static InventoryItem? Choose(RunInventory inventory, RunDefinitions definitions,
            RunPopulation population, RunSurvivor survivor, ImmutableHashSet<long> cargo)
    {
        if (RunCombatRefill.Holds(inventory: inventory, survivorId: survivor.Id, items: cargo))
        {
            return null;
        }

        AlarmSettings settings = definitions.Camp.Buildings.Alarm;
        decimal best = Strongest(definitions: definitions, weapons: Ready(inventory: inventory,
                definitions: definitions, survivor: survivor, cargo: cargo));
        InventoryItem[] own = [.. Own(inventory: inventory, definitions: definitions, survivor: survivor,
                cargo: cargo)];
        return own.Where(predicate: item => Shoots(definitions: definitions, item: item))
                .OrderByDescending(keySelector: RunCombatRefill.InHand)
                .ThenByDescending(keySelector: item => item.Condition ?? decimal.MaxValue)
                .ThenBy(keySelector: item => item.Id)
                .Concat(second: settings.BorrowMelee.Add(item: settings.BorrowBow)
                        .Where(predicate: id => !own.Any(predicate: item => StringComparer.Ordinal.Equals(
                                x: item.DefinitionId, y: id)))
                        .Select(selector: id => Free(inventory: inventory, definitionId: id))
                        .OfType<InventoryItem>())
                .FirstOrDefault(predicate: weapon => Damage(definitions: definitions, item: weapon) > best
                        && (!Shoots(definitions: definitions, item: weapon) || RunStash.StashQuantity(
                                inventory: inventory, definitionId: RunCombatRefill.ArrowItem) > 0)
                        && (RunCombatRefill.InHand(item: weapon) || Freed(inventory: inventory,
                                definitions: definitions, population: population, survivor: survivor,
                                weapon: weapon) is not null));
    }

    /// <summary>
    /// Makes the chosen weapon ready at the stash and gives the inventory after it, or null when nothing may change.
    /// The hands are freed by stowing and the weapon moves into an empty hand, from the stash or from the carried
    /// storage; an own bow that is in a hand stays there. With a bow come arrows from the stash, up to the number of
    /// the alarm settings, and without an arrow nothing is taken. The caller checks that the survivor stands at the
    /// stash.
    /// </summary>
    internal static RunInventory? Take(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, InventoryItem weapon, ImmutableHashSet<long> cargo)
    {
        RunInventory? armed = Armed(inventory: inventory, definitions: definitions, population: population,
                survivor: survivor, weapon: weapon, cargo: cargo);
        if (armed is null || !Shoots(definitions: definitions, item: weapon))
        {
            return armed;
        }

        (RunInventory supplied, int arrows) = RunCampSupplies.Withdraw(inventory: armed, definitions: definitions,
                population: population, survivorId: survivor.Id, definitionIds: [RunCombatRefill.ArrowItem],
                quantity: definitions.Camp.Buildings.Alarm.BorrowedArrows, cargo: cargo);
        return arrows > 0 ? supplied : null;
    }

    /// <summary>
    /// Puts the weapon into a hand: as it is when a hand holds it already, else into the hand that
    /// <see cref="Freed"/> empties. Null when the hands cannot be freed or the weapon does not get there.
    /// </summary>
    private static RunInventory? Armed(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, InventoryItem weapon, ImmutableHashSet<long> cargo)
    {
        if (RunCombatRefill.InHand(item: weapon))
        {
            return inventory;
        }

        if (Freed(inventory: inventory, definitions: definitions, population: population, survivor: survivor,
                weapon: weapon) is not { } freed || EmptyHand(inventory: freed, survivorId: survivor.Id)
                        is not { } hand)
        {
            return null;
        }

        RunInventory armed = CampEquipmentTransfers.Execute(inventory: freed, definitions: definitions,
                population: population, survivor: survivor,
                plan: [new EquipmentChange(slot: hand, itemId: weapon.Id)], cargo: cargo,
                atStash: weapon.Location is StashCell);
        return armed.Equipped(survivorId: survivor.Id, slot: hand)?.Id == weapon.Id ? armed : null;
    }

    /// <summary>Lists the usable weapons the survivor carries outside its cargo, in the hands and in storage.</summary>
    private static IEnumerable<InventoryItem> Own(RunInventory inventory, RunDefinitions definitions,
            RunSurvivor survivor, ImmutableHashSet<long> cargo)
    {
        return inventory.CarriedBy(survivorId: survivor.Id).Where(predicate: item => !cargo.Contains(item: item.Id)
                && RunCombatRefill.Usable(item: item)
                && definitions.Combat.Weapons.ContainsKey(key: item.DefinitionId));
    }

    /// <summary>
    /// Lists the own weapons that the survivor can fight with now: a bow counts only when it also carries an arrow.
    /// </summary>
    private static InventoryItem[] Ready(RunInventory inventory, RunDefinitions definitions, RunSurvivor survivor,
            ImmutableHashSet<long> cargo)
    {
        bool arrows = RunCampSupplies.CarriedArrows(inventory: inventory, survivorId: survivor.Id, cargo: cargo) > 0;
        return [.. Own(inventory: inventory, definitions: definitions, survivor: survivor, cargo: cargo)
                .Where(predicate: item => arrows || !Shoots(definitions: definitions, item: item))];
    }

    /// <summary>Gives the highest damage of the weapons, or the damage of the fists when there is none.</summary>
    private static decimal Strongest(RunDefinitions definitions, IEnumerable<InventoryItem> weapons)
    {
        return weapons.Select(selector: item => Damage(definitions: definitions, item: item))
                .DefaultIfEmpty(defaultValue: definitions.Combat.Fists.Damage).Max();
    }

    /// <summary>
    /// Finds the usable item of the kind in a direct stash cell with the best condition, then the lowest id.
    /// </summary>
    private static InventoryItem? Free(RunInventory inventory, string definitionId)
    {
        return inventory.Items.Where(predicate: item => item.Location is StashCell
                && RunCombatRefill.Usable(item: item)
                && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: definitionId))
                .OrderByDescending(keySelector: item => item.Condition ?? decimal.MaxValue)
                .ThenBy(keySelector: item => item.Id).FirstOrDefault();
    }

    /// <summary>
    /// Frees the hands for a weapon that is not in a hand, by stowing into the carried storage, and gives the
    /// inventory, or null when something does not fit. For a bow every hand item but arrows is stowed. For a melee
    /// weapon a held bow is stowed; then, when no hand is empty, the hand item with the lowest damage is stowed (an
    /// item that is no usable weapon counts as 0, the left hand first when equal). Afterwards a hand is empty. The
    /// room test of the choice and the take both run this one method, so they cannot differ.
    /// </summary>
    private static RunInventory? Freed(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, InventoryItem weapon)
    {
        bool bow = Shoots(definitions: definitions, item: weapon);
        RunInventory? work = inventory;
        foreach (string hand in RunCombatRefill.Hands)
        {
            if (work?.Equipped(survivorId: survivor.Id, slot: hand) is { } held && (bow
                    ? !RunCombatRefill.IsArrow(item: held) : Shoots(definitions: definitions, item: held)))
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

    /// <summary>Is true for a weapon that shoots arrows: a combat weapon without a reach.</summary>
    private static bool Shoots(RunDefinitions definitions, InventoryItem item)
    {
        return definitions.Combat.Weapons.TryGetValue(key: item.DefinitionId, value: out AttackDefinition? attack)
                && attack.Reach is null;
    }

    private static decimal Damage(RunDefinitions definitions, InventoryItem item)
    {
        return RunCombatRefill.Usable(item: item) && definitions.Combat.Weapons.TryGetValue(
                key: item.DefinitionId, value: out AttackDefinition? attack) ? attack.Damage : 0;
    }
}

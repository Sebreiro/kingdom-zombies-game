using System;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The rules of a shield in a hand. A shield is an item with a row in the shield table, and it works while its
/// durability is above 0. A survivor that a player leads holds it up while the player asks for it. A character
/// without a player holds a shield that works up while a living enemy is within the raise range of the shield, and
/// that is read from the current people, so nothing is stored for it. A raised shield stops an arrow or a spit that
/// comes from the front, for stamina and durability. A raised shield is never saved.
/// </summary>
internal static class RunShields
{
    /// <summary>Gets the rule of a held thing that is a shield and works, or null for everything else.</summary>
    internal static ShieldDefinition? Usable(RunCombatDefinitions rules, InventoryItem? held)
    {
        return held is { Condition: > 0 } && rules.ShieldByItem.TryGetValue(key: held.DefinitionId,
                value: out ShieldDefinition? rule) ? rule : null;
    }

    /// <summary>
    /// Raises or lowers the shield of one hand of a survivor that a player leads; lowering without a hand lowers both.
    /// Raising costs nothing and closes an open bag. It needs a shield that works in that hand: a broken one answers
    /// <see cref="CombatStatus.BrokenWeapon"/>, every other thing and a free hand <see cref="CombatStatus.HandsBusy"/>,
    /// and a survivor that is down or inside a building
    /// <see cref="CombatStatus.Rejected"/>. Lowering is always accepted.
    /// </summary>
    internal static (CombatStatus status, RunSurvivor? survivor) Hold(RunPublication current, RunSurvivor survivor,
            CombatHand? hand, bool raised)
    {
        if (!raised)
        {
            return (CombatStatus.Accepted, survivor with
            {
                LeftShield = hand is CombatHand.Right ? survivor.LeftShield : null,
                RightShield = hand is CombatHand.Left ? survivor.RightShield : null,
            });
        }

        if (hand is not (CombatHand.Left or CombatHand.Right) || survivor.Health <= 0 || survivor.InsideId is not null
                || survivor.IsDown(now: current.ElapsedMilliseconds))
        {
            return (CombatStatus.Rejected, null);
        }

        RunCombatDefinitions rules = current.Definitions.Combat;
        InventoryItem? held = current.Inventory.Equipped(survivorId: survivor.Id, slot: Slot(hand: hand));
        if (held is null || Usable(rules: rules, held: held) is null)
        {
            return (held is { Condition: 0 } && rules.ShieldByItem.ContainsKey(key: held.DefinitionId)
                    ? CombatStatus.BrokenWeapon : CombatStatus.HandsBusy, null);
        }

        RunSurvivor ready = RunPosture.WithBag(survivor: survivor, open: false, now: current.ElapsedMilliseconds);
        return (CombatStatus.Accepted, hand is CombatHand.Left ? ready with { LeftShield = held.Id }
                : ready with { RightShield = held.Id });
    }

    /// <summary>
    /// Gets which shields a character holds up now, from the things in its two hands. Nobody holds one up who is dead
    /// or inside a building. A survivor with a player holds up the shield that the player raised, as long as it is
    /// in that hand and works.
    /// Everybody else holds a shield that works up while a living enemy outside a building is at most the raise range
    /// of that shield away, measured along the ground; what the other hand does changes nothing. Only a character
    /// with a shield that works costs a look at the others. With the time <paramref name="now"/> nobody holds one up
    /// who is down.
    /// </summary>
    internal static (bool left, bool right) Raised(RunPopulation population, RunCombatDefinitions rules,
            RunSurvivor survivor, InventoryItem? left, InventoryItem? right, decimal? now)
    {
        ShieldDefinition? leftRule = Usable(rules: rules, held: left);
        ShieldDefinition? rightRule = Usable(rules: rules, held: right);
        if ((leftRule is null && rightRule is null) || survivor.Health <= 0 || survivor.InsideId is not null
                || survivor.ActsAt > now)
        {
            return (false, false);
        }

        if (population.Leased(survivorId: survivor.Id))
        {
            return (leftRule is not null && survivor.LeftShield == left?.Id,
                    rightRule is not null && survivor.RightShield == right?.Id);
        }

        decimal? enemy = NearestEnemy(population: population, survivor: survivor);
        return (enemy <= leftRule?.RaiseRange, enemy <= rightRule?.RaiseRange);
    }

    /// <summary>
    /// Gets which shields a character holds up; it looks up the two hands itself. Without a time it does not ask
    /// whether the character is down.
    /// </summary>
    internal static (bool left, bool right) Raised(RunPopulation population, RunInventory inventory,
            RunCombatDefinitions rules, RunSurvivor survivor, decimal? now = null)
    {
        return Raised(population: population, rules: rules, survivor: survivor,
                left: inventory.Equipped(survivorId: survivor.Id, slot: Slot(hand: CombatHand.Left)),
                right: inventory.Equipped(survivorId: survivor.Id, slot: Slot(hand: CombatHand.Right)), now: now);
    }

    /// <summary>
    /// Lowers the shields that a player no longer holds up: of a survivor that died, went inside a building or lost
    /// its player, and of a hand whose shield left it or broke. A survivor that is down lowered them when it fell. The
    /// same population when nothing changes.
    /// </summary>
    internal static RunPopulation Settle(RunPopulation population, RunInventory inventory, RunCombatDefinitions rules)
    {
        foreach (RunSurvivor survivor in population.Survivors)
        {
            if (!survivor.ShieldUp)
            {
                continue;
            }

            (bool left, bool right) = !population.Leased(survivorId: survivor.Id) ? (false, false)
                    : Raised(population: population, inventory: inventory, rules: rules, survivor: survivor);
            population = population.Replace(previous: survivor, current: survivor with
            {
                LeftShield = left ? survivor.LeftShield : null,
                RightShield = right ? survivor.RightShield : null,
            });
        }

        return population;
    }

    /// <summary>
    /// Stops a projectile that is about to hit a character, and is true when it did. The frame has the people at the
    /// time of the contact. A stop needs a raised shield, a projectile that flies against the side the character
    /// faces, and the stamina of the stop: the stamina of the shield row times the action cost of the carried load,
    /// as for a strike. The shield of the right hand takes the stop while it is up, else the one of the left hand.
    /// The stop takes the wear of the shield row from that shield, and a shield that breaks comes down at once. A
    /// projectile from behind or straight from above is not stopped, and neither is one that the stamina does not pay
    /// for. Who shot does not matter.
    /// </summary>
    internal static bool Stop(ProjectileFrame frame, ProjectileContact contact, RunPublication current)
    {
        RunSurvivor? target = null;
        foreach (RunSurvivor row in frame.Population.Survivors)
        {
            if (StringComparer.Ordinal.Equals(x: row.Id, y: contact.TargetId))
            {
                target = row;
                break;
            }
        }

        if (target is null || contact.Arrow.Path.VelocityAt(now: contact.At).x * target.Facing >= 0)
        {
            return false;
        }

        RunCombatDefinitions rules = current.Definitions.Combat;
        InventoryItem? left = frame.Inventory.Equipped(survivorId: target.Id, slot: Slot(hand: CombatHand.Left));
        InventoryItem? right = frame.Inventory.Equipped(survivorId: target.Id, slot: Slot(hand: CombatHand.Right));
        (bool leftUp, bool rightUp) = Raised(population: frame.Population, rules: rules, survivor: target, left: left,
                right: right, now: current.ElapsedMilliseconds);
        InventoryItem? shield = rightUp ? right : leftUp ? left : null;
        if (shield is null || Usable(rules: rules, held: shield) is not { } rule)
        {
            return false;
        }

        LocomotionBurden load = RunLocomotion.Load(inventory: frame.Inventory, definitions: current.Definitions,
                survivorId: target.Id);
        if (RunVitals.Spend(survivor: target, amount: rule.Stamina * load.ActionCost, now: contact.At)
                is not { } paid)
        {
            return false;
        }

        frame.Inventory = RunDamage.Wear(inventory: frame.Inventory, item: shield, amount: rule.Wear);
        bool broke = frame.Inventory.Find(itemId: shield.Id) is { Condition: 0 };
        frame.Population = frame.Population.Replace(previous: target, current: !broke ? paid : paid with
        {
            LeftShield = rightUp ? paid.LeftShield : null,
            RightShield = rightUp ? null : paid.RightShield,
        });
        return true;
    }

    private static string Slot(CombatHand? hand)
    {
        return hand is CombatHand.Left ? "left-hand" : "right-hand";
    }

    /// <summary>
    /// Gets the distance along the ground to the nearest living enemy that is outside a building, or null when there
    /// is none.
    /// </summary>
    private static decimal? NearestEnemy(RunPopulation population, RunSurvivor survivor)
    {
        decimal? nearest = null;
        foreach (RunSurvivor other in population.Survivors)
        {
            if (other.Hostile == survivor.Hostile || other.Health <= 0 || other.InsideId is not null)
            {
                continue;
            }

            decimal distance = Math.Abs(value: other.PositionSubunitsExact - survivor.PositionSubunitsExact);
            if (nearest is null || distance < nearest)
            {
                nearest = distance;
            }
        }

        return nearest;
    }
}

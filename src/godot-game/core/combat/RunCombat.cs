using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>Prepares one attack from current posture, held equipment and opposing targets.</summary>
internal static class RunCombat
{
    internal static (CombatStatus status, CombatCandidate? candidate) Prepare(RunPublication current,
            RunSurvivor attacker, CombatAim? aim)
    {
        InventoryItem? left = current.Inventory.Equipped(survivorId: attacker.Id, slot: "left-hand");
        InventoryItem? right = current.Inventory.Equipped(survivorId: attacker.Id, slot: "right-hand");
        if (left is { DefinitionId: "IT-07" })
        {
            return PrepareBow(current: current, attacker: attacker, bow: left, ammo: right, aim: aim);
        }

        if (right is { DefinitionId: "IT-07" })
        {
            return PrepareBow(current: current, attacker: attacker, bow: right, ammo: left, aim: aim);
        }

        if (aim is { Valid: false })
        {
            return (CombatStatus.InvalidAim, null);
        }

        if (CoolingDown(current: current, attacker: attacker))
        {
            return (CombatStatus.Cooldown, null);
        }

        ImmutableArray<Strike> strikes = Strikes(definitions: current.Definitions.Combat, left: left,
                right: right);
        if (strikes.IsEmpty)
        {
            return (left is { Condition: 0 } && right is { Condition: 0 }
                    ? CombatStatus.BrokenWeapon : CombatStatus.HandsBusy, null);
        }

        decimal cost = strikes.Sum(selector: strike => strike.Rule.Stamina);
        decimal interval = strikes.Max(selector: strike => strike.Rule.Interval);
        RunSurvivor? paid = Pay(current: current, attacker: attacker, cost: cost, interval: interval);
        if (paid is null)
        {
            return (CombatStatus.InsufficientStamina, null);
        }

        return (CombatStatus.Accepted, StrikeTargets(current: current, original: attacker, attacker: paid,
                strikes: strikes));
    }

    internal static (decimal x, decimal y) Contact(RunWorld world, RunSurvivor survivor)
    {
        return (world.Origin.X + survivor.PositionSubunitsExact,
                world.Origin.Y + world.GroundContactSubunits + survivor.HeightSubunits);
    }

    internal static CombatBowView? ViewBow(RunInventory inventory, RunSurvivor survivor, CombatAim aim)
    {
        if (!aim.Valid)
        {
            return null;
        }

        InventoryItem? left = inventory.Equipped(survivorId: survivor.Id, slot: "left-hand");
        InventoryItem? right = inventory.Equipped(survivorId: survivor.Id, slot: "right-hand");
        InventoryItem? bow = left is { DefinitionId: "IT-07" } ? left
                : right is { DefinitionId: "IT-07" } ? right : null;
        InventoryItem? ammo = ReferenceEquals(objA: left, objB: bow) ? right : left;
        return bow is null ? null : new CombatBowView(aim: aim, bowId: bow.Id,
                readyArrows: ammo is { DefinitionId: "IT-02" } ? ammo.Quantity : 0, usable: bow.Condition > 0);
    }

    private static (CombatStatus status, CombatCandidate? candidate) PrepareBow(RunPublication current,
            RunSurvivor attacker, InventoryItem bow, InventoryItem? ammo, CombatAim? aim)
    {
        if (bow.Condition is not > 0)
        {
            return (CombatStatus.BrokenWeapon, null);
        }

        if (ammo is null)
        {
            return (CombatStatus.EmptyAmmo, null);
        }

        if (ammo.DefinitionId is not "IT-02")
        {
            return (CombatStatus.IncompatibleHands, null);
        }

        if (aim is not { Valid: true })
        {
            return (CombatStatus.InvalidAim, null);
        }

        if (CoolingDown(current: current, attacker: attacker))
        {
            return (CombatStatus.Cooldown, null);
        }

        if (current.Combat.LastArrowId == long.MaxValue)
        {
            return (CombatStatus.Rejected, null);
        }

        AttackDefinition rule = current.Definitions.Combat.Weapons[bow.DefinitionId];
        ProjectileArrow? arrow = RunProjectiles.Launch(current: current, shooter: attacker, aim: aim,
                damage: rule.Damage);
        if (arrow is null)
        {
            return (CombatStatus.InvalidAim, null);
        }

        RunSurvivor? paid = Pay(current: current, attacker: attacker, cost: rule.Stamina,
                interval: rule.Interval, aim: aim);
        if (paid is null)
        {
            return (CombatStatus.InsufficientStamina, null);
        }

        RunInventory? spent = RunItemTransfer.RemoveOne(inventory: current.Inventory,
                expected: current.Inventory.PathTo(itemId: ammo.Id));
        return spent is null ? (CombatStatus.Rejected, null) : (CombatStatus.Accepted, new CombatCandidate(
                population: current.Population.Replace(previous: attacker, current: paid),
                inventory: RunDamage.Wear(inventory: spent, item: bow, amount: current.Definitions.Combat.BowWear),
                state: current.Combat.WithArrow(arrow: arrow), hits: [], arrowId: arrow.Id));
    }

    private static bool CoolingDown(RunPublication current, RunSurvivor attacker)
    {
        return attacker.AttackAvailableAt is { } ready && current.ElapsedMilliseconds < ready;
    }

    private static RunSurvivor? Pay(RunPublication current,
            RunSurvivor attacker, decimal cost, decimal interval, CombatAim? aim = null)
    {
        RunLocomotion.Burden load = RunLocomotion.Load(inventory: current.Inventory, definitions: current.Definitions,
                survivorId: attacker.Id);
        RunSurvivor? paid = RunVitals.Spend(survivor: attacker, amount: cost * load.ActionCost,
                now: current.ElapsedMilliseconds);
        return paid is null ? null : paid with
        {
            AttackAvailableAt = current.ElapsedMilliseconds + interval,
            StrikeAt = current.ElapsedMilliseconds,
            StrikeAim = aim,
        };
    }

    private static ImmutableArray<Strike> Strikes(RunCombatDefinitions definitions, InventoryItem? left,
            InventoryItem? right)
    {
        ImmutableArray<Strike>.Builder result = ImmutableArray.CreateBuilder<Strike>();
        foreach (InventoryItem? hand in new[] { left, right })
        {
            if (hand is { Condition: > 0 } && definitions.Weapons.TryGetValue(key: hand.DefinitionId,
                    value: out AttackDefinition? weapon) && weapon.Reach.HasValue)
            {
                result.Add(item: new Strike(rule: weapon, item: hand));
            }
        }

        if (result.Count == 0 && (left is null || right is null))
        {
            result.Add(item: new Strike(rule: definitions.Fists, item: null));
        }

        return result.ToImmutable();
    }

    private static CombatCandidate StrikeTargets(RunPublication current, RunSurvivor original,
            RunSurvivor attacker, ImmutableArray<Strike> strikes)
    {
        RunPopulation population = current.Population.Replace(previous: original, current: attacker);
        RunInventory inventory = current.Inventory;
        RunCombatDefinitions rules = current.Definitions.Combat;
        ImmutableArray<DamageHit>.Builder hits = ImmutableArray.CreateBuilder<DamageHit>();
        foreach (Strike strike in strikes)
        {
            RunSurvivor? target = PickTarget(world: current.World, population: population,
                    attacker: attacker, reach: strike.Rule.Reach.GetValueOrDefault());
            if (target is null)
            {
                continue;
            }

            (inventory, RunSurvivor wounded, DamageHit? receipt) = RunDamage.Apply(
                    inventory: inventory, definitions: rules, survivor: target, sourceId: attacker.Id,
                    sourceHostile: attacker.Hostile, raw: strike.Rule.Damage, at: current.ElapsedMilliseconds);
            if (receipt is not null)
            {
                population = population.Replace(previous: target, current: wounded);
                hits.Add(item: receipt);
                if (receipt.Raw > 0 && strike.Item is { } weapon)
                {
                    inventory = RunDamage.Wear(inventory: inventory, item: weapon, amount: rules.MeleeWear);
                }
            }
        }

        ImmutableArray<DamageHit> applied = hits.ToImmutable();
        return new CombatCandidate(population: population, inventory: inventory,
                state: current.Combat.WithHits(hits: applied), hits: applied);
    }

    private static RunSurvivor? PickTarget(RunWorld world, RunPopulation population,
            RunSurvivor attacker, decimal reach)
    {
        (decimal x, decimal y) origin = Contact(world: world, survivor: attacker);
        return population.Survivors.Where(predicate: target => target.Health > 0 && target.Hostile != attacker.Hostile)
                .Select(selector: target =>
                {
                    (decimal x, decimal y) contact = Contact(world: world, survivor: target);
                    decimal x = contact.x - origin.x;
                    decimal y = contact.y - origin.y;
                    return (target, contact, ahead: x * attacker.Facing >= 0, distance: x * x + y * y);
                })
                .Where(predicate: target => target.ahead && target.distance <= reach * reach
                        && !world.Blockers.Any(predicate: blocker => RunWorldGeometry.FirstContact(start: origin,
                                end: target.contact, bounds: (blocker.Minimum.X, blocker.Minimum.Y,
                                        blocker.Maximum.X, blocker.Maximum.Y)).HasValue))
                .OrderBy(keySelector: target => target.distance)
                .ThenBy(keySelector: target => target.target.Id, comparer: StringComparer.Ordinal)
                .Select(selector: target => target.target).FirstOrDefault();
    }

    private sealed class Strike
    {
        internal Strike(AttackDefinition rule, InventoryItem? item)
        {
            Rule = rule;
            Item = item;
        }

        internal AttackDefinition Rule { get; }
        internal InventoryItem? Item { get; }
    }
}

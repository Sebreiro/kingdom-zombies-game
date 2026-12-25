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
    /// <summary>
    /// Prepares the attack of the held weapon. An aim turns the attacker to its side before the strike picks its
    /// targets. An accepted attack ends a running draw and closes an open bag. A survivor inside a building is out of
    /// the fight: it can be hit by nobody, and its own attack is rejected here at no cost. No strike is made with a
    /// held thing of <paramref name="goods"/>, the things that the survivor only carries.
    /// </summary>
    internal static (CombatStatus status, CombatCandidate? candidate) Prepare(RunPublication current,
            RunSurvivor attacker, CombatAim? aim, ImmutableHashSet<long>? goods = null)
    {
        if (attacker.InsideId is not null)
        {
            return (CombatStatus.Rejected, null);
        }

        if (RunBowDraw.Held(inventory: current.Inventory, survivorId: attacker.Id) is { } hands)
        {
            return PrepareBow(current: current, attacker: attacker, bow: hands.bow, ammo: hands.other, aim: aim);
        }

        InventoryItem? left = current.Inventory.Equipped(survivorId: attacker.Id, slot: "left-hand");
        InventoryItem? right = current.Inventory.Equipped(survivorId: attacker.Id, slot: "right-hand");
        if (aim is { Valid: false })
        {
            return (CombatStatus.InvalidAim, null);
        }

        if (CoolingDown(current: current, attacker: attacker))
        {
            return (CombatStatus.Cooldown, null);
        }

        ImmutableArray<Strike> strikes = Strikes(definitions: current.Definitions.Combat, left: left,
                right: right, goods: goods ?? []);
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

        RunSurvivor turned = aim is null ? paid : TurnToAim(world: current.World, survivor: paid, aim: aim);
        return (CombatStatus.Accepted, StrikeTargets(current: current, original: attacker, attacker: turned,
                strikes: strikes));
    }

    /// <summary>Turns a survivor to the side of a valid aim; an aim straight above or below keeps its side.</summary>
    internal static RunSurvivor TurnToAim(RunWorld world, RunSurvivor survivor, CombatAim aim)
    {
        return RunLocomotion.Turn(survivor: survivor, side: Math.Sign(value: (decimal)aim.X
                - Contact(world: world, survivor: survivor).x));
    }

    internal static (decimal x, decimal y) Contact(RunWorld world, RunSurvivor survivor)
    {
        return (world.Origin.X + survivor.PositionSubunitsExact,
                world.Origin.Y + world.GroundContactSubunits + survivor.HeightSubunits);
    }

    internal static CombatBowView? ViewBow(RunInventory inventory, RunSurvivor survivor, CombatAim aim)
    {
        return !aim.Valid || RunBowDraw.Held(inventory: inventory, survivorId: survivor.Id) is not { } hands ? null
                : new CombatBowView(aim: aim, bowId: hands.bow.Id,
                        readyArrows: hands.other is { DefinitionId: "IT-02" } ammo ? ammo.Quantity : 0,
                        usable: hands.bow.Condition > 0);
    }

    /// <summary>
    /// Prepares one shot. A survivor under player control shoots straight at the aim with the speed its own draw
    /// reached; every other survivor shoots at full draw along the arc that passes the aim.
    /// </summary>
    private static (CombatStatus status, CombatCandidate? candidate) PrepareBow(RunPublication current,
            RunSurvivor attacker, InventoryItem bow, InventoryItem? ammo, CombatAim? aim)
    {
        CombatStatus ready = RunBowDraw.Readiness(bow: bow, other: ammo);
        if (ready != CombatStatus.Accepted || ammo is null)
        {
            return (ready, null);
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
        decimal? drawn = current.Population.Leased(survivorId: attacker.Id)
                ? RunBowDraw.SpeedShare(rule: current.Definitions.Combat.Draw, survivor: attacker,
                        now: current.ElapsedMilliseconds) : null;
        ProjectileArrow? arrow = RunProjectiles.Launch(current: current, shooter: attacker, aim: aim,
                damage: rule.Damage, drawn: drawn);
        if (arrow is null)
        {
            return (CombatStatus.InvalidAim, null);
        }

        RunSurvivor? paid = Pay(current: current, attacker: attacker, cost: rule.Stamina,
                interval: rule.Interval, aim: drawn.HasValue ? aim : RunProjectiles.Sight(arrow: arrow));
        if (paid is null)
        {
            return (CombatStatus.InsufficientStamina, null);
        }

        RunInventory? spent = RunItemTransfer.RemoveOne(inventory: current.Inventory,
                expected: current.Inventory.PathTo(itemId: ammo.Id));
        return spent is null ? (CombatStatus.Rejected, null) : (CombatStatus.Accepted, new CombatCandidate(
                population: current.Population.Replace(previous: attacker, current: TurnToAim(world: current.World,
                        survivor: paid, aim: aim)),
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
        LocomotionBurden load = RunLocomotion.Load(inventory: current.Inventory, definitions: current.Definitions,
                survivorId: attacker.Id);
        RunSurvivor? paid = RunVitals.Spend(survivor: attacker, amount: cost * load.ActionCost,
                now: current.ElapsedMilliseconds);
        return paid is null ? null : RunPosture.WithBag(survivor: paid, open: false,
                now: current.ElapsedMilliseconds) with
        {
            Draw = null,
            AttackAvailableAt = current.ElapsedMilliseconds + interval,
            StrikeAt = current.ElapsedMilliseconds,
            StrikeAim = aim,
            Strikes = aim is null ? unchecked(attacker.Strikes + 1) : attacker.Strikes,
        };
    }

    private static ImmutableArray<Strike> Strikes(RunCombatDefinitions definitions, InventoryItem? left,
            InventoryItem? right, ImmutableHashSet<long> goods)
    {
        ImmutableArray<Strike>.Builder result = ImmutableArray.CreateBuilder<Strike>();
        foreach (InventoryItem? hand in new[] { left, right })
        {
            if (hand is { Condition: > 0 } && !goods.Contains(item: hand.Id) && definitions.Weapons.TryGetValue(
                    key: hand.DefinitionId, value: out AttackDefinition? weapon) && weapon.Reach.HasValue)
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
        return population.Survivors.Where(predicate: target => target.Health > 0 && target.InsideId is null
                && target.Hostile != attacker.Hostile)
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

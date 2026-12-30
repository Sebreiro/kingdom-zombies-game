using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Content;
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
    /// held thing of <paramref name="goods"/>, the things that the survivor only carries. With a
    /// <paramref name="hand"/> only that hand acts, with what it holds and after its own interval; without one the
    /// whole body attacks.
    /// </summary>
    internal static (CombatStatus status, CombatCandidate? candidate) Prepare(RunPublication current,
            RunSurvivor attacker, CombatAim? aim, ImmutableHashSet<long>? goods = null, CombatHand? hand = null)
    {
        if (attacker.InsideId is not null)
        {
            return (CombatStatus.Rejected, null);
        }

        if (RunHands.Bow(inventory: current.Inventory, survivorId: attacker.Id, hand: hand) is { } hands)
        {
            return PrepareBow(current: current, attacker: attacker, hands: hands, aim: aim, hand: hand);
        }

        if (aim is { Valid: false })
        {
            return (CombatStatus.InvalidAim, null);
        }

        (CombatStatus status, ImmutableArray<Strike> strikes, RunSurvivor? paid) = PayStrikes(current: current,
                attacker: attacker, goods: goods ?? [], hand: hand);
        if (paid is null)
        {
            return (status, null);
        }

        RunSurvivor turned = aim is null ? paid : TurnToAim(world: current.World, survivor: paid, aim: aim);
        return (CombatStatus.Accepted, StrikeTargets(current: current, original: attacker, attacker: turned,
                strikes: strikes));
    }

    /// <summary>
    /// Prepares one spit at the aim. It needs no hand and no item, wears nothing and has no weapon factor. The attacker
    /// pays stamina and time for it and turns to the aim. A refused spit costs nothing.
    /// </summary>
    internal static (CombatStatus status, CombatCandidate? candidate) PrepareSpit(RunPublication current,
            RunSurvivor attacker, CombatAim aim)
    {
        if (!aim.Valid)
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

        if (RunProjectiles.LaunchSpit(current: current, shooter: attacker, aim: aim) is not { } spit)
        {
            return (CombatStatus.InvalidAim, null);
        }

        SpitSettings rule = current.Definitions.Campaign.Zombies.Spit;
        return Pay(current: current, attacker: attacker, cost: rule.Stamina, interval: rule.Interval, aim: aim)
                is not { } paid ? (CombatStatus.InsufficientStamina, null) : (CombatStatus.Accepted,
                        new CombatCandidate(population: current.Population.Replace(previous: attacker,
                                current: TurnToAim(world: current.World, survivor: paid, aim: aim)),
                                inventory: current.Inventory, state: current.Combat.WithArrow(arrow: spit), hits: [],
                                arrowId: spit.Id));
    }

    /// <summary>
    /// Strikes once with every hand that can strike at one named target, which the caller found in reach. A bow
    /// counts as a hand that cannot strike. The attacker pays once and turns to the target. A person loses health
    /// here; for a structure, which only a hostile attacker can hit, the caller applies the returned raw damage. A
    /// missing, dead or allied target and a survivor inside a building are rejected, and that costs nothing.
    /// </summary>
    internal static (CombatStatus status, CombatCandidate? candidate, decimal structureDamage) StrikeAt(
            RunPublication current, RunSurvivor attacker, string targetId)
    {
        RunSurvivor? body = current.Population.Survivors.FirstOrDefault(predicate: row => row.Health > 0
                && row.InsideId is null && row.Hostile != attacker.Hostile
                && StringComparer.Ordinal.Equals(x: row.Id, y: targetId));
        WorldDefense? structure = body is null && attacker.Hostile
                ? RunCampSites.DefenseOf(world: current.World, id: targetId) : null;
        if (body is null && structure is not { Living: true })
        {
            return (CombatStatus.Rejected, null, 0);
        }

        (CombatStatus status, ImmutableArray<Strike> strikes, RunSurvivor? paid) = PayStrikes(current: current,
                attacker: attacker, goods: [], hand: null);
        if (paid is null)
        {
            return (status, null, 0);
        }

        decimal place = body is null ? structure.GetValueOrDefault().Contact.X
                : Contact(world: current.World, survivor: body).x;
        RunSurvivor turned = RunLocomotion.Turn(survivor: paid with { StruckId = targetId },
                side: Math.Sign(value: place - Contact(world: current.World, survivor: attacker).x));
        RunPopulation population = current.Population.Replace(previous: attacker, current: turned);
        RunInventory inventory = current.Inventory;
        ImmutableArray<DamageHit>.Builder hits = ImmutableArray.CreateBuilder<DamageHit>();
        foreach (Strike strike in strikes)
        {
            if (body is null)
            {
                inventory = WearHand(inventory: inventory, rules: current.Definitions.Combat, strike: strike);
                continue;
            }

            (inventory, RunSurvivor wounded) = Hit(current: current, inventory: inventory, attacker: turned,
                    target: body, strike: strike, hits: hits);
            population = population.Replace(previous: body, current: wounded);
            body = wounded;
        }

        ImmutableArray<DamageHit> applied = hits.ToImmutable();
        return (CombatStatus.Accepted, new CombatCandidate(population: population, inventory: inventory,
                state: current.Combat.WithHits(hits: applied), hits: applied),
                body is null ? strikes.Sum(selector: strike => strike.Damage) : 0);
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
    /// Gets the distance at which the survivor hits with every hand that would strike: the shortest reach among them.
    /// Null means that no hand can strike.
    /// </summary>
    internal static decimal? MeleeReach(RunDefinitions definitions, RunInventory inventory, RunSurvivor survivor)
    {
        return HandStrikes(definitions: definitions, inventory: inventory, survivor: survivor)
                .Min(selector: strike => strike.Rule.Reach);
    }

    /// <summary>
    /// Is true when the attacker has the stamina for one strike with every hand that would strike, with the load it
    /// carries. The load is only looked up when it decides.
    /// </summary>
    internal static bool CanPayStrike(RunPublication current, RunSurvivor attacker)
    {
        decimal cost = HandStrikes(definitions: current.Definitions, inventory: current.Inventory, survivor: attacker)
                .Sum(selector: strike => strike.Rule.Stamina);
        return attacker.Stamina >= cost * current.Definitions.Locomotion.Load.MaximumCost
                || attacker.Stamina >= cost * RunLocomotion.Load(inventory: current.Inventory,
                        definitions: current.Definitions, survivorId: attacker.Id).ActionCost;
    }

    /// <summary>
    /// Is true while the last attack of the survivor, or of one of its hands, still keeps the whole body from the
    /// next one.
    /// </summary>
    internal static bool CoolingDown(RunPublication current, RunSurvivor attacker)
    {
        return RunHands.Cooling(attacker: attacker, hand: null, now: current.ElapsedMilliseconds);
    }

    /// <summary>Is true when terrain between two contacts stops a strike from one to the other.</summary>
    internal static bool Obstructed(RunWorld world, (decimal x, decimal y) from, (decimal x, decimal y) to)
    {
        return world.Blockers.Any(predicate: blocker => RunWorldGeometry.FirstContact(start: from, end: to,
                bounds: (blocker.Minimum.X, blocker.Minimum.Y, blocker.Maximum.X, blocker.Maximum.Y)).HasValue);
    }

    /// <summary>
    /// Prepares one shot. A survivor under player control shoots straight at the aim with the speed its own draw
    /// reached; every other survivor shoots at full draw along the arc that passes the aim.
    /// </summary>
    private static (CombatStatus status, CombatCandidate? candidate) PrepareBow(RunPublication current,
            RunSurvivor attacker, (InventoryItem bow, InventoryItem? other) hands, CombatAim? aim, CombatHand? hand)
    {
        (InventoryItem bow, InventoryItem? ammo) = hands;
        CombatStatus ready = RunBowDraw.Readiness(bow: bow, other: ammo);
        if (ready != CombatStatus.Accepted || ammo is null)
        {
            return (ready, null);
        }

        if (aim is not { Valid: true })
        {
            return (CombatStatus.InvalidAim, null);
        }

        if (RunHands.Cooling(attacker: attacker, hand: hand, now: current.ElapsedMilliseconds, held: bow.Id))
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
                damage: rule.Damage * ActorProfile.Of(definitions: current.Definitions, survivor: attacker)
                        .WeaponFactor, drawn: drawn);
        if (arrow is null)
        {
            return (CombatStatus.InvalidAim, null);
        }

        RunSurvivor? paid = Pay(current: current, attacker: attacker, cost: rule.Stamina,
                interval: rule.Interval, aim: drawn.HasValue ? aim : RunProjectiles.Sight(arrow: arrow), hand: hand,
                item: bow.Id);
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

    /// <summary>
    /// Finds the strikes of the hands, or of the one <paramref name="hand"/>, and pays them once. No strike is made
    /// with a held thing of <paramref name="goods"/>. Without a paid attacker the status says why it cannot strike now.
    /// </summary>
    private static (CombatStatus status, ImmutableArray<Strike> strikes, RunSurvivor? paid) PayStrikes(
            RunPublication current, RunSurvivor attacker, ImmutableHashSet<long> goods, CombatHand? hand)
    {
        InventoryItem? left = current.Inventory.Equipped(survivorId: attacker.Id, slot: "left-hand");
        InventoryItem? right = current.Inventory.Equipped(survivorId: attacker.Id, slot: "right-hand");
        if (RunHands.Cooling(attacker: attacker, hand: hand, now: current.ElapsedMilliseconds,
                held: (hand is CombatHand.Left ? left : right)?.Id))
        {
            return (CombatStatus.Cooldown, [], null);
        }

        ImmutableArray<Strike> strikes = Strikes(definitions: current.Definitions.Combat, profile: ActorProfile.Of(
                definitions: current.Definitions, survivor: attacker), goods: goods, hands: hand switch
                {
                    CombatHand.Left => [left],
                    CombatHand.Right => [right],
                    _ => [left, right],
                });
        if (strikes.IsEmpty)
        {
            return (RunHands.Refusal(weapons: current.Definitions.Combat.Weapons, left: left, right: right,
                    hand: hand), strikes, null);
        }

        RunSurvivor? paid = Pay(current: current, attacker: attacker,
                cost: strikes.Sum(selector: strike => strike.Rule.Stamina),
                interval: strikes.Max(selector: strike => strike.Rule.Interval), hand: hand,
                item: hand is null ? null : strikes[0].Item?.Id);
        return (paid is null ? CombatStatus.InsufficientStamina : CombatStatus.Accepted, strikes, paid);
    }

    /// <summary>
    /// Takes the stamina of an attack and starts its interval; null when the attacker has too little stamina. The
    /// item is the weapon of an attack of one hand.
    /// </summary>
    private static RunSurvivor? Pay(RunPublication current, RunSurvivor attacker, decimal cost, decimal interval,
            CombatAim? aim = null, CombatHand? hand = null, long? item = null)
    {
        LocomotionBurden load = RunLocomotion.Load(inventory: current.Inventory, definitions: current.Definitions,
                survivorId: attacker.Id);
        RunSurvivor? paid = RunVitals.Spend(survivor: attacker, amount: cost * load.ActionCost,
                now: current.ElapsedMilliseconds);
        return paid is null ? null : RunHands.Struck(before: attacker, hand: hand, item: item,
                paid: RunPosture.WithBag(survivor: paid, open: false, now: current.ElapsedMilliseconds) with
                {
                    Draw = null,
                    AttackAvailableAt = current.ElapsedMilliseconds + interval,
                    StrikeAt = current.ElapsedMilliseconds,
                    StrikeAim = aim,
                    StruckId = null,
                    Strikes = aim is null ? unchecked(attacker.Strikes + 1) : attacker.Strikes,
                });
    }

    /// <summary>Lists the strikes of both hands of a survivor that holds nothing as its cargo.</summary>
    private static ImmutableArray<Strike> HandStrikes(RunDefinitions definitions, RunInventory inventory,
            RunSurvivor survivor)
    {
        return Strikes(definitions: definitions.Combat, profile: ActorProfile.Of(definitions: definitions,
                survivor: survivor), goods: [], hands: [inventory.Equipped(survivorId: survivor.Id,
                        slot: "left-hand"), inventory.Equipped(survivorId: survivor.Id, slot: "right-hand")]);
    }

    /// <summary>
    /// Lists the strikes of the given hands: one for each usable melee weapon, or one of the fists when no weapon
    /// strikes and one of the hands is empty.
    /// </summary>
    private static ImmutableArray<Strike> Strikes(RunCombatDefinitions definitions, ActorProfile profile,
            ImmutableHashSet<long> goods, ImmutableArray<InventoryItem?> hands)
    {
        ImmutableArray<Strike>.Builder result = ImmutableArray.CreateBuilder<Strike>();
        foreach (InventoryItem? hand in hands)
        {
            if (hand is { Condition: > 0 } && !goods.Contains(item: hand.Id) && definitions.Weapons.TryGetValue(
                    key: hand.DefinitionId, value: out AttackDefinition? weapon) && weapon.Reach.HasValue)
            {
                result.Add(item: new Strike(rule: weapon, damage: weapon.Damage * profile.WeaponFactor, item: hand));
            }
        }

        if (result.Count == 0 && hands.Contains(item: null))
        {
            result.Add(item: new Strike(rule: profile.Fists, damage: profile.Fists.Damage, item: null));
        }

        return result.ToImmutable();
    }

    private static CombatCandidate StrikeTargets(RunPublication current, RunSurvivor original,
            RunSurvivor attacker, ImmutableArray<Strike> strikes)
    {
        RunPopulation population = current.Population.Replace(previous: original, current: attacker);
        RunInventory inventory = current.Inventory;
        CombatState state = current.Combat;
        ImmutableArray<DamageHit>.Builder hits = ImmutableArray.CreateBuilder<DamageHit>();
        foreach (Strike strike in strikes)
        {
            decimal reach = strike.Rule.Reach.GetValueOrDefault();
            RunSurvivor? target = PickTarget(world: current.World, population: population,
                    attacker: attacker, reach: reach);
            if (target is null)
            {
                if (strike.Damage > 0 && PickPortal(current: current, attacker: attacker, reach: reach) is { } portal)
                {
                    state = state.WithPortalHit(hit: new PortalHit(portalId: portal, sourceId: attacker.Id,
                            sourceKind: DamageSourceKind.Survivor, damage: strike.Damage,
                            at: current.ElapsedMilliseconds));
                    inventory = WearHand(inventory: inventory, rules: current.Definitions.Combat, strike: strike);
                }

                continue;
            }

            (inventory, RunSurvivor wounded) = Hit(current: current, inventory: inventory, attacker: attacker,
                    target: target, strike: strike, hits: hits);
            population = population.Replace(previous: target, current: wounded);
        }

        ImmutableArray<DamageHit> applied = hits.ToImmutable();
        return new CombatCandidate(population: population, inventory: inventory,
                state: state.WithHits(hits: applied), hits: applied);
    }

    /// <summary>Applies one strike to a body: armor, health, the hit row and the wear of the striking hand.</summary>
    private static (RunInventory inventory, RunSurvivor target) Hit(RunPublication current, RunInventory inventory,
            RunSurvivor attacker, RunSurvivor target, Strike strike, ImmutableArray<DamageHit>.Builder hits)
    {
        RunCombatDefinitions rules = current.Definitions.Combat;
        (inventory, RunSurvivor wounded, DamageHit? receipt) = RunDamage.Apply(inventory: inventory,
                definitions: rules, survivor: target, sourceId: attacker.Id, sourceHostile: attacker.Hostile,
                raw: strike.Damage, at: current.ElapsedMilliseconds);
        if (receipt is null)
        {
            return (inventory, target);
        }

        hits.Add(item: receipt);
        return (WearHand(inventory: inventory, rules: rules, strike: strike), wounded);
    }

    /// <summary>Wears the weapon of a strike that did damage. Fists do not wear.</summary>
    private static RunInventory WearHand(RunInventory inventory, RunCombatDefinitions rules, Strike strike)
    {
        return strike.Damage > 0 && strike.Item is { } weapon
                ? RunDamage.Wear(inventory: inventory, item: weapon, amount: rules.MeleeWear) : inventory;
    }

    /// <summary>
    /// Finds the nearest living portal that a strike reaches when no body is in reach. The way is measured on the
    /// ground to the near face of the hit box, in the direction the attacker looks; an attacker inside the box touches
    /// it. A zombie never hits a portal.
    /// </summary>
    private static string? PickPortal(RunPublication current, RunSurvivor attacker, decimal reach)
    {
        if (attacker.Hostile)
        {
            return null;
        }

        (decimal x, decimal y) origin = Contact(world: current.World, survivor: attacker);
        return PortalDamage.Boxes(current: current)
                .Select(selector: portal => (portal.id, face: origin.x <= portal.bounds.left ? portal.bounds.left
                        : origin.x >= portal.bounds.right ? portal.bounds.right : origin.x,
                        side: origin.x <= portal.bounds.left ? 1 : origin.x >= portal.bounds.right ? -1 : 0))
                .Where(predicate: portal => portal.side != -attacker.Facing
                        && Math.Abs(value: portal.face - origin.x) <= reach
                        && !Obstructed(world: current.World, from: origin, to: (portal.face, origin.y)))
                .OrderBy(keySelector: portal => Math.Abs(value: portal.face - origin.x))
                .ThenBy(keySelector: portal => portal.id, comparer: StringComparer.Ordinal)
                .Select(selector: portal => portal.id).FirstOrDefault();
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
                        && !Obstructed(world: world, from: origin, to: target.contact))
                .OrderBy(keySelector: target => target.distance)
                .ThenBy(keySelector: target => target.target.Id, comparer: StringComparer.Ordinal)
                .Select(selector: target => target.target).FirstOrDefault();
    }

    private sealed class Strike
    {
        internal Strike(AttackDefinition rule, decimal damage, InventoryItem? item)
        {
            Rule = rule;
            Damage = damage;
            Item = item;
        }

        internal AttackDefinition Rule { get; }

        /// <summary>The raw damage: a held weapon acts with the factor of the body, fists do not.</summary>
        internal decimal Damage { get; }

        internal InventoryItem? Item { get; }
    }
}

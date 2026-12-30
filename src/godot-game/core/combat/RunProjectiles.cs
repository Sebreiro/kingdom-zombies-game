using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>Sweeps spent arrows and spit through the committed elapsed interval in first-contact order.</summary>
internal static class RunProjectiles
{
    /// <summary>
    /// The height above the feet contact where a character releases an arrow: 1.6 u. This is the shoulder of the
    /// standard body CH-01, 205 rig pixels at 128 pixels per unit, where the bow arm turns. Every body uses this one
    /// value, and a camp archer releases at it above its own post.
    /// </summary>
    internal const long ReleaseHeightSubunits = 1600;

    /// <summary>The height of the hit box of a structure above its contact: 2.5 u.</summary>
    internal const long DefenseHeightSubunits = 2500;

    /// <summary>The target of a terrain impact on the open ground, which has no blocker of its own.</summary>
    internal const string GroundId = "ground";

    /// <summary>
    /// Builds the arrow of a character shot. It leaves from the release point: the shooter feet contact, jump
    /// height included, raised by <see cref="ReleaseHeightSubunits"/>. A player points the bow at the aim and gives
    /// the share of the full speed that the draw reached. Everybody else shoots at full speed along the low arc that
    /// passes the aim. The result is null when the aim is the release point.
    /// </summary>
    internal static ProjectileArrow? Launch(RunPublication current, RunSurvivor shooter,
            CombatAim aim, decimal damage, decimal? drawn = null)
    {
        (decimal x, decimal y) origin = Release(world: current.World, shooter: shooter);
        ProjectileDefinition rule = current.Definitions.Combat.Arrow;
        (decimal x, decimal y)? launch = drawn is { } share
                ? ArrowLaunch.Straight(origin: origin, aim: Point(aim: aim), speed: rule.Speed * share)
                : ArrowLaunch.Arc(origin: origin, target: Point(aim: aim), speed: rule.Speed, gravity: rule.Gravity);
        if (launch is not { } velocity)
        {
            return null;
        }

        return new ProjectileArrow(id: checked(current.Combat.LastArrowId + 1), sourceId: shooter.Id,
                hostile: shooter.Hostile, damage: damage, launchedAt: current.ElapsedMilliseconds,
                expiresAt: current.ElapsedMilliseconds + rule.Lifetime, position: origin, velocity: velocity, aim: aim,
                gravity: rule.Gravity);
    }

    /// <summary>
    /// Builds the spit of a zombie. It leaves from the release point straight to the aim and does not fall. The result
    /// is null when the aim is the release point.
    /// </summary>
    internal static ProjectileArrow? LaunchSpit(RunPublication current, RunSurvivor shooter, CombatAim aim)
    {
        (decimal x, decimal y) origin = Release(world: current.World, shooter: shooter);
        SpitSettings rule = current.Definitions.Campaign.Zombies.Spit;
        return ArrowLaunch.Straight(origin: origin, aim: Point(aim: aim), speed: rule.Speed) is not { } velocity
                ? null : new ProjectileArrow(id: checked(current.Combat.LastArrowId + 1), sourceId: shooter.Id,
                        hostile: shooter.Hostile, damage: rule.Damage, launchedAt: current.ElapsedMilliseconds,
                        expiresAt: current.ElapsedMilliseconds + rule.Lifetime, position: origin, velocity: velocity,
                        aim: aim, type: ProjectileType.Spit);
    }

    /// <summary>
    /// Builds an intrinsic structural shot that spends and creates no item: a friendly arrow of kind Structure named
    /// by the guard slot, released from the origin with the common arrow speed and lifetime along the low arc that
    /// passes the aim, or null for a zero-length aim and after the last projectile number. Only the guards slot of
    /// the camp tick calls it.
    /// </summary>
    internal static ProjectileArrow? LaunchFrom(CombatState combat, RunDefinitions definitions, long now,
            string sourceId, (decimal x, decimal y) origin, CombatAim aim, decimal damage)
    {
        ArgumentNullException.ThrowIfNull(argument: combat);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ProjectileDefinition rule = definitions.Combat.Arrow;
        if (combat.LastArrowId == long.MaxValue || ArrowLaunch.Arc(origin: origin, target: Point(aim: aim),
                speed: rule.Speed, gravity: rule.Gravity) is not { } velocity)
        {
            return null;
        }

        return new ProjectileArrow(id: checked(combat.LastArrowId + 1), sourceId: sourceId, hostile: false,
                damage: damage, launchedAt: now, expiresAt: now + rule.Lifetime, position: origin, velocity: velocity,
                aim: aim, sourceKind: DamageSourceKind.Structure, gravity: rule.Gravity);
    }

    /// <summary>
    /// Gets the point a shooter looks at when an arrow leaves: as far from the release point as the aim, along the
    /// launch direction, so the drawn bow points where the arrow goes.
    /// </summary>
    internal static CombatAim Sight(ProjectileArrow arrow)
    {
        (decimal x, decimal y) aim = Point(aim: arrow.Aim);
        (decimal x, decimal y) = (aim.x - arrow.Position.x, aim.y - arrow.Position.y);
        decimal share = (decimal)(Math.Sqrt(d: (double)(x * x + y * y)) / Math.Sqrt(d: (double)(
                arrow.Velocity.x * arrow.Velocity.x + arrow.Velocity.y * arrow.Velocity.y)));
        return new CombatAim(x: (double)(arrow.Position.x + arrow.Velocity.x * share),
                y: (double)(arrow.Position.y + arrow.Velocity.y * share));
    }

    /// <summary>Gets the point where a character shot starts: the feet contact raised by the release height.</summary>
    internal static (decimal x, decimal y) Release(RunWorld world, RunSurvivor shooter)
    {
        (decimal x, decimal y) = RunCombat.Contact(world: world, survivor: shooter);
        return (x, y + ReleaseHeightSubunits);
    }

    internal static ProjectileFrame Advance(RunPublication current, long now,
            Func<ProjectileFrame, decimal, decimal, RunPopulation> advance,
            Func<RunSurvivor, (FoundationHeldIntent? intent, long generation, decimal? stopX)> control)
    {
        var frame = new ProjectileFrame(world: current.World, population: current.Population,
                inventory: current.Inventory, combat: current.Combat, loot: current.Loot);
        decimal cursor = current.ElapsedMilliseconds;
        if (now == current.ElapsedMilliseconds || (current.Combat.Arrows.IsEmpty && current.Combat.Impacts.IsEmpty
                && current.Combat.Marks.IsEmpty))
        {
            frame.Population = advance(arg1: frame, arg2: cursor, arg3: now);
            return frame;
        }

        var spent = new HashSet<long>();
        ImmutableArray<ProjectileImpact>.Builder impacts = ImmutableArray.CreateBuilder<ProjectileImpact>();
        ImmutableArray<ProjectileMark>.Builder marks = ImmutableArray.CreateBuilder<ProjectileMark>();
        Dictionary<(ProjectileKind kind, string id), decimal> health = Health(current: current);
        foreach (ProjectileContact contact in Contacts(current: current, now: now, control: control))
        {
            if (spent.Contains(item: contact.Arrow.Id) || !CanApply(frame: frame, contact: contact, health: health))
            {
                continue;
            }

            if (contact.At > cursor)
            {
                frame.Population = advance(arg1: frame, arg2: cursor, arg3: contact.At);
                cursor = contact.At;
            }

            if (contact.Kind == ProjectileKind.Survivor && RunShields.Stop(frame: frame, contact: contact,
                    current: current))
            {
                _ = spent.Add(item: contact.Arrow.Id);
                marks.Add(item: new ProjectileMark(contact: contact, stopped: true));
                continue;
            }

            ProjectileImpact? applied = Apply(frame: frame, contact: contact, rules: current.Definitions.Combat,
                    health: health);
            if (applied is { } impact)
            {
                _ = spent.Add(item: contact.Arrow.Id);
                impacts.Add(item: impact);
                marks.Add(item: new ProjectileMark(contact: contact));
                if (impact.Hit is { Lethal: true } hit)
                {
                    CommitDeath(frame: frame, hit: hit);
                }
            }
        }

        if (now > cursor)
        {
            frame.Population = advance(arg1: frame, arg2: cursor, arg3: now);
        }

        frame.Combat = frame.Combat.WithFlight(arrows: [.. current.Combat.Arrows.Where(predicate: arrow =>
                !spent.Contains(item: arrow.Id) && now < arrow.ExpiresAt)], impacts: impacts.ToImmutable(),
                marks: ProjectileMark.Follow(marks: current.Combat.Marks, added: marks.ToImmutable(), now: now));
        return frame;
    }

    /// <summary>
    /// Gets whether an arrow can contact living wildlife and living portals; only non-hostile arrows released by a
    /// survivor can, so tower and attachment arrows and the arrows of zombies pass both.
    /// </summary>
    internal static bool HitsWildlife(ProjectileArrow arrow)
    {
        return !arrow.Hostile && arrow.SourceKind == DamageSourceKind.Survivor;
    }

    /// <summary>A distance no arrow reaches: the side and depth of the open ground.</summary>
    private const decimal Unbounded = 1_000_000_000_000;

    private static (decimal x, decimal y) Point(CombatAim aim)
    {
        return ((decimal)aim.X, (decimal)aim.Y);
    }

    /// <summary>
    /// Gets the health of every animal and living portal at the start of a step. The contacts of the step lower it, so
    /// an arrow passes a target that an earlier one brought to 0.
    /// </summary>
    private static Dictionary<(ProjectileKind kind, string id), decimal> Health(RunPublication current)
    {
        var health = current.Camp.Resources.Animals.ToDictionary(
                keySelector: animal => (ProjectileKind.Wildlife, animal.Id), elementSelector: animal => animal.Health);
        foreach (CampaignPortal portal in current.Campaign.Portals.Where(predicate: portal =>
                portal.DestroyedAt is null))
        {
            health.Add(key: (ProjectileKind.Portal, portal.Id), value: portal.Health);
        }

        return health;
    }

    private static bool CanApply(ProjectileFrame frame, ProjectileContact contact,
            Dictionary<(ProjectileKind kind, string id), decimal> health)
    {
        return contact.Kind switch
        {
            ProjectileKind.Defense => frame.World.Defenses.Any(predicate: defense => defense.Living
                    && StringComparer.Ordinal.Equals(x: defense.Id, y: contact.TargetId)),
            ProjectileKind.Survivor => frame.Population.Survivors.Any(predicate: survivor => survivor.Health > 0
                    && StringComparer.Ordinal.Equals(x: survivor.Id, y: contact.TargetId)),
            ProjectileKind.Wildlife or ProjectileKind.Portal => health.TryGetValue(
                    key: (contact.Kind, contact.TargetId), value: out decimal remaining) && remaining > 0,
            _ => true,
        };
    }

    private static void CommitDeath(ProjectileFrame frame, DamageHit hit)
    {
        LootFrame death = RunDeathAndLoot.ApplyDeaths(world: frame.World, population: frame.Population,
                inventory: frame.Inventory, state: frame.Loot, hits: [hit]);
        frame.World = death.World;
        frame.Population = death.Population;
        frame.Inventory = death.Inventory;
        frame.Loot = death.Loot;
    }

    private static IEnumerable<ProjectileContact> Contacts(RunPublication current, long now,
            Func<RunSurvivor, (FoundationHeldIntent? intent, long generation, decimal? stopX)> control)
    {
        CombatState state = current.Combat;
        if (state.Arrows.IsEmpty)
        {
            return [];
        }

        var motion = new Dictionary<string, LocomotionMotion[]>(comparer: StringComparer.Ordinal);
        decimal until = Math.Min(val1: now, val2: state.Arrows.Max(selector: active => active.ExpiresAt));
        ImmutableArray<(string, ProjectileKind, (decimal, decimal, decimal, decimal))> open =
        [
            .. current.Camp.Resources.Animals.Select(selector: animal => (animal.Id, ProjectileKind.Wildlife,
                    CampWildlifeResources.Box(world: current.World, animal: animal))),
            .. PortalDamage.Boxes(current: current).Select(selector: portal => (portal.id, ProjectileKind.Portal,
                    portal.bounds)),
        ];
        return state.Arrows.SelectMany(selector: arrow => Trace(arrow: arrow, world: current.World,
                population: current.Population, open: open,
                previous: current.ElapsedMilliseconds, now: now,
                survivor: target =>
                {
                    if (!motion.TryGetValue(key: target.Id, value: out LocomotionMotion[]? slices))
                    {
                        (FoundationHeldIntent? intent, long generation, decimal? stopX) = control(arg: target);
                        slices = [.. RunLocomotion.Trace(survivor: target, definitions: current.Definitions,
                                inventory: current.Inventory, intent: intent, generation: generation,
                                previous: current.ElapsedMilliseconds, until: until, world: current.World,
                                stopX: stopX)];
                        motion.Add(key: target.Id, value: slices);
                    }

                    return RunTrajectoryContact.First(arrow: arrow, world: current.World, slices: slices,
                            tuning: current.Definitions.Locomotion, from: current.ElapsedMilliseconds, to: now);
                }))
                .OrderBy(keySelector: contact => contact.At)
                .ThenBy(keySelector: contact => contact.Arrow.Id)
                .ThenBy(keySelector: contact => contact.Kind)
                .ThenBy(keySelector: contact => contact.TargetId, comparer: StringComparer.Ordinal);
    }

    private static IEnumerable<ProjectileContact> Trace(ProjectileArrow arrow, RunWorld world, RunPopulation population,
            ImmutableArray<(string, ProjectileKind, (decimal, decimal, decimal, decimal))> open, long previous,
            long now, Func<RunSurvivor, decimal?> survivor)
    {
        decimal from = Math.Max(val1: previous, val2: arrow.LaunchedAt);
        decimal to = Math.Min(val1: now, val2: arrow.ExpiresAt);
        if (to < from)
        {
            yield break;
        }

        foreach ((string id, ProjectileKind kind, (decimal, decimal, decimal, decimal) bounds) in Boxes(arrow: arrow,
                world: world, open: open))
        {
            if (arrow.Path.Enters(bounds: bounds, from: from, to: to) is { } at)
            {
                yield return new ProjectileContact(arrow: arrow, targetId: id, kind: kind, at: at);
            }
        }

        foreach (RunSurvivor target in population.Survivors)
        {
            if (target.Health > 0 && target.InsideId is null && target.Hostile != arrow.Hostile
                    && survivor(arg: target) is { } at)
            {
                yield return new ProjectileContact(arrow: arrow, targetId: target.Id, kind: ProjectileKind.Survivor,
                        at: at);
            }
        }
    }

    /// <summary>
    /// Lists the standing boxes that stop an arrow: the open ground below the contact height, the terrain blockers,
    /// living defenses for a hostile arrow, and the animals and portals for an arrow that can hit them.
    /// </summary>
    private static IEnumerable<(string id, ProjectileKind kind, (decimal left, decimal bottom, decimal right,
            decimal top) bounds)> Boxes(ProjectileArrow arrow, RunWorld world,
                    ImmutableArray<(string, ProjectileKind, (decimal, decimal, decimal, decimal))> open)
    {
        yield return (GroundId, ProjectileKind.Terrain, (-Unbounded, -Unbounded, Unbounded,
                world.Origin.Y + world.GroundContactSubunits));
        foreach (WorldBlocker terrain in world.Blockers)
        {
            yield return (terrain.Id, ProjectileKind.Terrain, (terrain.Minimum.X, terrain.Minimum.Y,
                    terrain.Maximum.X, terrain.Maximum.Y));
        }

        foreach (WorldDefense defense in world.Defenses)
        {
            if (arrow.Hostile && defense.Living)
            {
                yield return (defense.Id, ProjectileKind.Defense, (defense.Contact.X - 250, defense.Contact.Y,
                        defense.Contact.X + 250, defense.Contact.Y + DefenseHeightSubunits));
            }
        }

        if (!HitsWildlife(arrow: arrow))
        {
            yield break;
        }

        foreach ((string, ProjectileKind, (decimal, decimal, decimal, decimal)) target in open)
        {
            yield return target;
        }
    }

    private static ProjectileImpact? Apply(ProjectileFrame frame, ProjectileContact contact, RunCombatDefinitions rules,
            Dictionary<(ProjectileKind kind, string id), decimal> health)
    {
        if (contact.Kind == ProjectileKind.Terrain)
        {
            return new ProjectileImpact(contact: contact, damage: 0);
        }

        if (contact.Kind is ProjectileKind.Wildlife or ProjectileKind.Portal)
        {
            decimal remaining = health[(contact.Kind, contact.TargetId)];
            decimal damage = Math.Min(val1: remaining, val2: contact.Arrow.Damage);
            health[(contact.Kind, contact.TargetId)] = remaining - damage;
            if (contact.Kind == ProjectileKind.Portal)
            {
                frame.Combat = frame.Combat.WithPortalHit(hit: new PortalHit(portalId: contact.TargetId,
                        sourceId: contact.Arrow.SourceId, sourceKind: contact.Arrow.SourceKind,
                        damage: contact.Arrow.Damage, at: contact.At));
            }

            return new ProjectileImpact(contact: contact, damage: damage);
        }

        if (contact.Kind == ProjectileKind.Defense)
        {
            WorldDefense defense = frame.World.Defenses.FirstOrDefault(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: contact.TargetId));
            if (!defense.Living)
            {
                return null;
            }

            decimal left = Math.Max(val1: 0, val2: defense.Health - contact.Arrow.Damage);
            frame.World = frame.World.WithDefenses(defenses: frame.World.Defenses.Replace(oldValue: defense,
                    newValue: defense with { Health = left, Living = left > 0 }));
            return new ProjectileImpact(contact: contact, damage: defense.Health - left);
        }

        RunSurvivor? target = frame.Population.Survivors.FirstOrDefault(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: contact.TargetId));
        if (target is null)
        {
            return null;
        }

        (RunInventory inventory, RunSurvivor survivor, DamageHit? receipt) = RunDamage.Apply(
                inventory: frame.Inventory, definitions: rules, survivor: target, sourceId: contact.Arrow.SourceId,
                sourceHostile: contact.Arrow.Hostile, raw: contact.Arrow.Damage, at: contact.At,
                sourceKind: contact.Arrow.SourceKind);
        if (receipt is null)
        {
            return null;
        }

        frame.Inventory = inventory;
        frame.Population = frame.Population.Replace(previous: target, current: Noted(before: target, after: survivor,
                contact: contact));
        return new ProjectileImpact(contact: contact, damage: receipt.Damage, hit: receipt);
    }

    /// <summary>
    /// Writes an arrow or a spit that took health into the hit record of the body. Neither of them moves anybody.
    /// </summary>
    private static RunSurvivor Noted(RunSurvivor before, RunSurvivor after, ProjectileContact contact)
    {
        if (after.Health >= before.Health)
        {
            return after;
        }

        int flight = Math.Sign(value: contact.Arrow.Path.VelocityAt(now: contact.At).x);
        return RunImpact.Noted(survivor: after, hit: new BodyHit(at: contact.At,
                by: contact.Arrow.Type == ProjectileType.Spit ? RunImpact.Spit : RunImpact.Arrow,
                side: flight == 0 ? before.Facing : -flight, effect: HitEffect.None, push: 0));
    }
}

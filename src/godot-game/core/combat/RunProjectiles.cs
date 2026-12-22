using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>Sweeps spent arrows through the committed elapsed interval in first-contact order.</summary>
internal static class RunProjectiles
{
    /// <summary>
    /// The height above the feet contact where a character releases an arrow: 1.6 u. This is the shoulder of the
    /// standard body CH-01, 205 rig pixels at 128 pixels per unit, where the bow arm turns. Every body uses this one
    /// value, and a camp archer releases at it above its own post.
    /// </summary>
    internal const long ReleaseHeightSubunits = 1600;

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
    /// Builds an intrinsic structural shot that spends and creates no item: a friendly arrow of kind Structure named
    /// by the guard slot, released from the origin with the common arrow speed and lifetime along the low arc that
    /// passes the aim, or null for a zero-length aim. Only the guards slot of the camp tick calls it.
    /// </summary>
    internal static ProjectileArrow? LaunchFrom(CombatState combat, RunDefinitions definitions, long now,
            string sourceId, (decimal x, decimal y) origin, CombatAim aim, decimal damage)
    {
        ArgumentNullException.ThrowIfNull(argument: combat);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ProjectileDefinition rule = definitions.Combat.Arrow;
        if (ArrowLaunch.Arc(origin: origin, target: Point(aim: aim), speed: rule.Speed, gravity: rule.Gravity)
                is not { } velocity)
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
        var wildlife = current.Camp.Resources.Animals.ToDictionary(
                keySelector: animal => animal.Id, elementSelector: animal => animal.Health,
                comparer: StringComparer.Ordinal);
        foreach (ProjectileContact contact in Contacts(current: current, now: now, control: control))
        {
            if (spent.Contains(item: contact.Arrow.Id) || !CanApply(frame: frame, contact: contact, wildlife: wildlife))
            {
                continue;
            }

            if (contact.At > cursor)
            {
                frame.Population = advance(arg1: frame, arg2: cursor, arg3: contact.At);
                cursor = contact.At;
            }

            ProjectileImpact? applied = Apply(frame: frame, contact: contact, rules: current.Definitions.Combat,
                    wildlife: wildlife);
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

        frame.Combat = current.Combat.WithFlight(arrows: [.. current.Combat.Arrows.Where(predicate: arrow =>
                !spent.Contains(item: arrow.Id) && now < arrow.ExpiresAt)], impacts: impacts.ToImmutable(),
                marks: ProjectileMark.Follow(marks: current.Combat.Marks, added: marks.ToImmutable(), now: now));
        return frame;
    }

    /// <summary>
    /// Gets whether an arrow can contact living wildlife; only non-hostile arrows released by a survivor can, so
    /// tower and attachment arrows pass animals.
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

    private static bool CanApply(ProjectileFrame frame, ProjectileContact contact, Dictionary<string, decimal> wildlife)
    {
        return contact.Kind switch
        {
            ProjectileKind.Defense => frame.World.Defenses.Any(predicate: defense => defense.Living
                    && StringComparer.Ordinal.Equals(x: defense.Id, y: contact.TargetId)),
            ProjectileKind.Survivor => frame.Population.Survivors.Any(predicate: survivor => survivor.Health > 0
                    && StringComparer.Ordinal.Equals(x: survivor.Id, y: contact.TargetId)),
            ProjectileKind.Wildlife => wildlife.TryGetValue(key: contact.TargetId, value: out decimal health)
                    && health > 0,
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
        return state.Arrows.SelectMany(selector: arrow => Trace(arrow: arrow, world: current.World,
                population: current.Population, animals: current.Camp.Resources.Animals,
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
            ImmutableArray<CampAnimal> animals, long previous, long now,
            Func<RunSurvivor, decimal?> survivor)
    {
        decimal from = Math.Max(val1: previous, val2: arrow.LaunchedAt);
        decimal to = Math.Min(val1: now, val2: arrow.ExpiresAt);
        if (to < from)
        {
            yield break;
        }

        foreach ((string id, ProjectileKind kind, (decimal, decimal, decimal, decimal) bounds) in Boxes(arrow: arrow,
                world: world, animals: animals))
        {
            if (arrow.Path.Enters(bounds: bounds, from: from, to: to) is { } at)
            {
                yield return new ProjectileContact(arrow: arrow, targetId: id, kind: kind, at: at);
            }
        }

        foreach (RunSurvivor target in population.Survivors)
        {
            if (target.Health > 0 && target.Hostile != arrow.Hostile
                    && survivor(arg: target) is { } at)
            {
                yield return new ProjectileContact(arrow: arrow, targetId: target.Id, kind: ProjectileKind.Survivor,
                        at: at);
            }
        }
    }

    /// <summary>
    /// Lists the standing boxes that stop an arrow: the open ground below the contact height, the terrain blockers,
    /// living defenses for a hostile arrow, and animals for an arrow that can hit wildlife.
    /// </summary>
    private static IEnumerable<(string id, ProjectileKind kind, (decimal left, decimal bottom, decimal right,
            decimal top) bounds)> Boxes(ProjectileArrow arrow, RunWorld world, ImmutableArray<CampAnimal> animals)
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
                        defense.Contact.X + 250, defense.Contact.Y + 2500));
            }
        }

        if (!HitsWildlife(arrow: arrow))
        {
            yield break;
        }

        foreach (CampAnimal animal in animals)
        {
            yield return (animal.Id, ProjectileKind.Wildlife, CampWildlifeResources.Box(world: world, animal: animal));
        }
    }

    private static ProjectileImpact? Apply(ProjectileFrame frame, ProjectileContact contact, RunCombatDefinitions rules,
            Dictionary<string, decimal> wildlife)
    {
        if (contact.Kind == ProjectileKind.Terrain)
        {
            return new ProjectileImpact(contact: contact, damage: 0);
        }

        if (contact.Kind == ProjectileKind.Wildlife)
        {
            decimal remaining = wildlife[contact.TargetId];
            decimal damage = Math.Min(val1: remaining, val2: contact.Arrow.Damage);
            wildlife[contact.TargetId] = remaining - damage;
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

            decimal health = Math.Max(val1: 0, val2: defense.Health - contact.Arrow.Damage);
            frame.World = frame.World.WithDefenses(defenses: frame.World.Defenses.Replace(oldValue: defense,
                    newValue: defense with { Health = health, Living = health > 0 }));
            return new ProjectileImpact(contact: contact, damage: defense.Health - health);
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
        frame.Population = frame.Population.Replace(previous: target, current: survivor);
        return new ProjectileImpact(contact: contact, damage: receipt.Damage, hit: receipt);
    }
}

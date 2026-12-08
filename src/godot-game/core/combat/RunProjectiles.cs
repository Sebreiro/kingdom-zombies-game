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
    internal static Arrow? Launch(FoundationSession.RunPublication current, RunPopulation.Survivor shooter,
            RunCombat.Aim aim, decimal damage)
    {
        (decimal x, decimal y) origin = RunCombat.Contact(world: current.World, survivor: shooter);
        RunCombatDefinitions.Projectile rule = current.Definitions.Combat.Arrow;
        if (Velocity(origin: origin, aim: aim, rule: rule) is not { } velocity)
        {
            return null;
        }

        return new Arrow(id: checked(current.Combat.LastArrowId + 1), sourceId: shooter.Id, hostile: shooter.Hostile,
                damage: damage, launchedAt: current.ElapsedMilliseconds,
                expiresAt: current.ElapsedMilliseconds + rule.Lifetime, position: origin, velocity: velocity, aim: aim);
    }

    /// <summary>
    /// Builds an intrinsic structural shot that spends and creates no item: a friendly arrow of kind Structure named
    /// by the guard slot, released from the origin toward the aim with the common arrow speed and lifetime, or null
    /// for a zero-length aim. Only the guards slot of the camp tick calls it.
    /// </summary>
    internal static Arrow? LaunchFrom(RunCombat.State combat, RunDefinitions definitions, long now, string sourceId,
            (decimal x, decimal y) origin, RunCombat.Aim aim, decimal damage)
    {
        ArgumentNullException.ThrowIfNull(argument: combat);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        RunCombatDefinitions.Projectile rule = definitions.Combat.Arrow;
        if (Velocity(origin: origin, aim: aim, rule: rule) is not { } velocity)
        {
            return null;
        }

        return new Arrow(id: checked(combat.LastArrowId + 1), sourceId: sourceId, hostile: false, damage: damage,
                launchedAt: now, expiresAt: now + rule.Lifetime, position: origin, velocity: velocity, aim: aim,
                sourceKind: RunDamage.SourceKind.Structure);
    }

    internal static Frame Advance(FoundationSession.RunPublication current, long now,
            Func<Frame, decimal, decimal, RunPopulation> advance,
            Func<RunPopulation.Survivor, (FoundationHeldIntent? intent, long generation)> control)
    {
        var frame = new Frame(world: current.World, population: current.Population, inventory: current.Inventory,
                combat: current.Combat, loot: current.Loot);
        decimal cursor = current.ElapsedMilliseconds;
        if (now == current.ElapsedMilliseconds || (current.Combat.Arrows.IsEmpty && current.Combat.Impacts.IsEmpty))
        {
            frame.Population = advance(arg1: frame, arg2: cursor, arg3: now);
            return frame;
        }

        var spent = new HashSet<long>();
        ImmutableArray<Impact>.Builder impacts = ImmutableArray.CreateBuilder<Impact>();
        var wildlife = current.Camp.Resources.Animals.ToDictionary(
                keySelector: animal => animal.Id, elementSelector: animal => animal.Health,
                comparer: StringComparer.Ordinal);
        foreach (Contact contact in Contacts(current: current, now: now, control: control))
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

            Impact? applied = Apply(frame: frame, contact: contact, rules: current.Definitions.Combat,
                    wildlife: wildlife);
            if (applied is { } impact)
            {
                _ = spent.Add(item: contact.Arrow.Id);
                impacts.Add(item: impact);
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
                !spent.Contains(item: arrow.Id) && now < arrow.ExpiresAt)], impacts: impacts.ToImmutable());
        return frame;
    }

    /// <summary>
    /// Gets whether an arrow can contact living wildlife; only non-hostile arrows released by a survivor can, so
    /// tower and attachment arrows pass animals.
    /// </summary>
    internal static bool HitsWildlife(Arrow arrow)
    {
        return !arrow.Hostile && arrow.SourceKind == RunDamage.SourceKind.Survivor;
    }

    private static (decimal x, decimal y)? Velocity((decimal x, decimal y) origin, RunCombat.Aim aim,
            RunCombatDefinitions.Projectile rule)
    {
        decimal dx = (decimal)aim.X - origin.x;
        decimal dy = (decimal)aim.Y - origin.y;
        decimal scale = Math.Max(val1: Math.Abs(value: dx), val2: Math.Abs(value: dy));
        if (scale == 0)
        {
            return null;
        }

        dx /= scale;
        dy /= scale;
        decimal square = dx * dx + dy * dy;
        decimal distance = (decimal)Math.Sqrt(d: (double)square);
        distance = (distance + square / distance) / 2;
        return (dx * rule.Speed / distance, dy * rule.Speed / distance);
    }

    private static bool CanApply(Frame frame, Contact contact, Dictionary<string, decimal> wildlife)
    {
        return contact.Kind switch
        {
            Kind.Defense => frame.World.Defenses.Any(predicate: defense => defense.Living
                    && StringComparer.Ordinal.Equals(x: defense.Id, y: contact.TargetId)),
            Kind.Survivor => frame.Population.Survivors.Any(predicate: survivor => survivor.Health > 0
                    && StringComparer.Ordinal.Equals(x: survivor.Id, y: contact.TargetId)),
            Kind.Wildlife => wildlife.TryGetValue(key: contact.TargetId, value: out decimal health) && health > 0,
            _ => true,
        };
    }

    private static void CommitDeath(Frame frame, RunDamage.Hit hit)
    {
        RunDeathAndLoot.Frame death = RunDeathAndLoot.ApplyDeaths(world: frame.World, population: frame.Population,
                inventory: frame.Inventory, state: frame.Loot, hits: [hit]);
        frame.World = death.World;
        frame.Population = death.Population;
        frame.Inventory = death.Inventory;
        frame.Loot = death.Loot;
    }

    private static IEnumerable<Contact> Contacts(FoundationSession.RunPublication current, long now,
            Func<RunPopulation.Survivor, (FoundationHeldIntent? intent, long generation)> control)
    {
        RunCombat.State state = current.Combat;
        if (state.Arrows.IsEmpty)
        {
            return [];
        }

        var motion = new Dictionary<string, RunLocomotion.Motion[]>(comparer: StringComparer.Ordinal);
        decimal until = Math.Min(val1: now, val2: state.Arrows.Max(selector: active => active.ExpiresAt));
        return state.Arrows.SelectMany(selector: arrow => Trace(arrow: arrow, world: current.World,
                population: current.Population, animals: current.Camp.Resources.Animals,
                previous: current.ElapsedMilliseconds, now: now,
                survivor: target =>
                {
                    if (!motion.TryGetValue(key: target.Id, value: out RunLocomotion.Motion[]? slices))
                    {
                        (FoundationHeldIntent? intent, long generation) = control(arg: target);
                        slices = [.. RunLocomotion.Trace(survivor: target, definitions: current.Definitions,
                                inventory: current.Inventory, intent: intent, generation: generation,
                                previous: current.ElapsedMilliseconds, until: until, world: current.World)];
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

    private static IEnumerable<Contact> Trace(Arrow arrow, RunWorld world, RunPopulation population,
            ImmutableArray<RunCampResources.Animal> animals, long previous, long now,
            Func<RunPopulation.Survivor, decimal?> survivor)
    {
        decimal from = Math.Max(val1: previous, val2: arrow.LaunchedAt);
        decimal to = Math.Min(val1: now, val2: arrow.ExpiresAt);
        if (to < from)
        {
            yield break;
        }

        var span = new Sweep(arrow: arrow, from: from, to: to);
        foreach (RunWorld.Blocker terrain in world.Blockers)
        {
            if (span.Against(bounds: (terrain.Minimum.X, terrain.Minimum.Y, terrain.Maximum.X, terrain.Maximum.Y),
                    id: terrain.Id, kind: Kind.Terrain) is { } contact)
            {
                yield return contact;
            }
        }

        if (arrow.Hostile)
        {
            foreach (RunWorld.Defense defense in world.Defenses)
            {
                if (defense.Living && span.Against(
                        bounds: (defense.Contact.X - 250, defense.Contact.Y, defense.Contact.X + 250,
                                defense.Contact.Y + 2500), id: defense.Id, kind: Kind.Defense) is { } contact)
                {
                    yield return contact;
                }
            }
        }

        foreach (RunPopulation.Survivor target in population.Survivors)
        {
            if (target.Health > 0 && target.Hostile != arrow.Hostile
                    && survivor(arg: target) is { } at)
            {
                yield return new Contact(arrow: arrow, targetId: target.Id, kind: Kind.Survivor, at: at);
            }
        }

        if (!HitsWildlife(arrow: arrow))
        {
            yield break;
        }

        foreach (RunCampResources.Animal animal in animals)
        {
            if (span.Against(bounds: RunCampResources.Box(world: world, animal: animal), id: animal.Id,
                    kind: Kind.Wildlife) is { } contact)
            {
                yield return contact;
            }
        }
    }

    private static Impact? Apply(Frame frame, Contact contact, RunCombatDefinitions rules,
            Dictionary<string, decimal> wildlife)
    {
        if (contact.Kind == Kind.Terrain)
        {
            return new Impact(contact: contact, damage: 0);
        }

        if (contact.Kind == Kind.Wildlife)
        {
            decimal remaining = wildlife[contact.TargetId];
            decimal damage = Math.Min(val1: remaining, val2: contact.Arrow.Damage);
            wildlife[contact.TargetId] = remaining - damage;
            return new Impact(contact: contact, damage: damage);
        }

        if (contact.Kind == Kind.Defense)
        {
            RunWorld.Defense defense = frame.World.Defenses.FirstOrDefault(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: contact.TargetId));
            if (!defense.Living)
            {
                return null;
            }

            decimal health = Math.Max(val1: 0, val2: defense.Health - contact.Arrow.Damage);
            frame.World = frame.World.WithDefenses(defenses: frame.World.Defenses.Replace(oldValue: defense,
                    newValue: defense with { Health = health, Living = health > 0 }));
            return new Impact(contact: contact, damage: defense.Health - health);
        }

        RunPopulation.Survivor? target = frame.Population.Survivors.FirstOrDefault(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: contact.TargetId));
        if (target is null)
        {
            return null;
        }

        (RunInventory inventory, RunPopulation.Survivor survivor, RunDamage.Hit? receipt) = RunDamage.Apply(
                inventory: frame.Inventory, definitions: rules, survivor: target, sourceId: contact.Arrow.SourceId,
                sourceHostile: contact.Arrow.Hostile, raw: contact.Arrow.Damage, at: contact.At,
                sourceKind: contact.Arrow.SourceKind);
        if (receipt is null)
        {
            return null;
        }

        frame.Inventory = inventory;
        frame.Population = frame.Population.Replace(previous: target, current: survivor);
        return new Impact(contact: contact, damage: receipt.Damage, hit: receipt);
    }

    internal enum Kind { Terrain, Defense, Survivor, Wildlife }

    internal sealed record Arrow
    {
        internal Arrow(long id, string sourceId, bool hostile, decimal damage, decimal launchedAt,
                decimal expiresAt, (decimal x, decimal y) position, (decimal x, decimal y) velocity, RunCombat.Aim aim,
                RunDamage.SourceKind sourceKind = RunDamage.SourceKind.Survivor)
        {
            Id = id;
            SourceId = sourceId;
            SourceKind = sourceKind;
            Hostile = hostile;
            Damage = damage;
            LaunchedAt = launchedAt;
            ExpiresAt = expiresAt;
            Position = position;
            Velocity = velocity;
            Aim = aim;
        }

        internal long Id { get; }

        /// <summary>Gets a survivor ID, or a guard slot ID when <see cref="SourceKind"/> is Structure.</summary>
        internal string SourceId { get; }

        /// <summary>Gets whether a survivor or an intrinsic structural guard slot released the arrow.</summary>
        internal RunDamage.SourceKind SourceKind { get; }

        internal bool Hostile { get; }
        internal decimal Damage { get; }
        internal decimal LaunchedAt { get; }
        internal decimal ExpiresAt { get; }
        internal (decimal x, decimal y) Position { get; }
        internal (decimal x, decimal y) Velocity { get; }
        internal RunCombat.Aim Aim { get; }

        internal (decimal x, decimal y) At(decimal now)
        {
            decimal elapsed = now - LaunchedAt;
            return (Position.x + elapsed * Velocity.x, Position.y + elapsed * Velocity.y);
        }
    }

    internal sealed class Frame
    {
        internal Frame(RunWorld world, RunPopulation population, RunInventory inventory, RunCombat.State combat,
                RunDeathAndLoot.State loot)
        {
            World = world;
            Population = population;
            Inventory = inventory;
            Combat = combat;
            Loot = loot;
        }

        internal RunWorld World { get; set; }
        internal RunPopulation Population { get; set; }
        internal RunInventory Inventory { get; set; }
        internal RunCombat.State Combat { get; set; }
        internal RunDeathAndLoot.State Loot { get; set; }
    }

    internal sealed record Impact
    {
        internal Impact(Contact contact, decimal damage, RunDamage.Hit? hit = null)
                : this(arrowId: contact.Arrow.Id, targetId: contact.TargetId, kind: contact.Kind, at: contact.At,
                        damage: damage, hit: hit, sourceId: contact.Arrow.SourceId,
                        sourceKind: contact.Arrow.SourceKind)
        {
        }

        internal Impact(long arrowId, string targetId, Kind kind, decimal at, decimal damage, RunDamage.Hit? hit,
                string sourceId, RunDamage.SourceKind sourceKind)
        {
            SourceId = sourceId;
            SourceKind = sourceKind;
            ArrowId = arrowId;
            TargetId = targetId;
            Kind = kind;
            At = at;
            Damage = damage;
            Hit = hit;
        }

        internal long ArrowId { get; }

        /// <summary>
        /// Gets the source of the spent arrow (a survivor ID or a guard slot ID); the arrow leaves combat before the
        /// camp tick, so the impact itself names its source.
        /// </summary>
        internal string SourceId { get; }

        /// <summary>Gets whether <see cref="SourceId"/> names a survivor or a structural guard slot.</summary>
        internal RunDamage.SourceKind SourceKind { get; }

        internal string TargetId { get; }
        internal Kind Kind { get; }
        internal decimal At { get; }
        internal decimal Damage { get; }
        internal RunDamage.Hit? Hit { get; }
    }

    internal sealed record Contact
    {
        internal Contact(Arrow arrow, string targetId, Kind kind, decimal at)
        {
            Arrow = arrow;
            TargetId = targetId;
            Kind = kind;
            At = at;
        }

        internal Arrow Arrow { get; }
        internal string TargetId { get; }
        internal Kind Kind { get; }
        internal decimal At { get; }
    }

    private sealed class Sweep
    {
        internal Sweep(Arrow arrow, decimal from, decimal to)
        {
            _arrow = arrow;
            From = from;
            To = to;
            Start = arrow.At(now: from);
            End = arrow.At(now: to);
        }

        internal decimal From { get; }
        internal decimal To { get; }
        internal (decimal x, decimal y) Start { get; }
        internal (decimal x, decimal y) End { get; }

        internal Contact? Against((decimal left, decimal bottom, decimal right, decimal top) bounds,
                string id, Kind kind)
        {
            decimal? offset = RunWorldGeometry.FirstContact(start: Start, end: End, bounds: bounds,
                    duration: To - From);
            return ContactAt(offset: offset, id: id, kind: kind);
        }

        internal Contact? ContactAt(decimal? offset, string id, Kind kind)
        {
            return offset is { } first ? new Contact(arrow: _arrow, targetId: id, kind: kind,
                    at: From + first) : null;
        }

        private readonly Arrow _arrow;
    }
}

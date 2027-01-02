using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// The rule of force and weight. A blow with more force than the weight of the body that it hits pushes the body away
/// and makes it stagger, and a much stronger one throws it down. Every blow that takes health throws down a body
/// without breath. A save holds the stagger and the fall, and not the record of the hit.
/// </summary>
internal static class RunImpact
{
    internal const string Fists = "fists";
    internal const string Kick = "kick";
    internal const string Arrow = "arrow";
    internal const string Spit = "spit";

    /// <summary>
    /// The one gate of every attack: a strike, a shot, a spit, a heavy blow and a shove ask it before they cost
    /// anything. Null lets the body attack. A body that is down is <see cref="CombatStatus.Rejected"/>, and one that
    /// staggers has to wait like after a blow of its own: <see cref="CombatStatus.Cooldown"/>.
    /// </summary>
    internal static CombatStatus? Refusal(RunSurvivor survivor, decimal now)
    {
        return survivor.IsDown(now: now) ? CombatStatus.Rejected
                : now < survivor.StaggerUntil ? CombatStatus.Cooldown : null;
    }

    /// <summary>
    /// Lets the blows of one attack act on the bodies that they hit, in their order. It runs after all of them did
    /// their damage, so a push never carries a target away from the other hand of the same attack. The world comes back
    /// with the contacts of the pushed hostiles at their new places, or as the same instance. The kicks of a shove take
    /// no health and never throw a body down, so a shove leaves <paramref name="throws"/> out.
    /// </summary>
    internal static (RunPopulation population, RunWorld world) Act(RunPublication current, RunPopulation population,
            RunSurvivor attacker, IEnumerable<Blow> blows, bool throws = true)
    {
        RunWorld world = current.World;
        foreach (Blow blow in blows)
        {
            RunSurvivor target = population.Survivors.First(predicate: row => StringComparer.Ordinal.Equals(x: row.Id,
                    y: blow.TargetId));
            RunSurvivor hit = Land(current: current, attacker: attacker, target: target, blow: blow,
                    throws: throws);
            population = population.Replace(previous: target, current: hit);
            world = HostileContacts.Follow(world: world, before: target, after: hit);
        }

        return (population, world);
    }

    /// <summary>
    /// Writes a hit into the record of a body. Of two hits at the same moment from the same side the record keeps the
    /// one with the stronger effect and the whole way of both pushes. From different sides it keeps the stronger one.
    /// Each of them counts as a hit.
    /// </summary>
    internal static RunSurvivor Noted(RunSurvivor survivor, BodyHit hit)
    {
        if (survivor.LastHit is not { } last || last.At != hit.At)
        {
            return survivor with { LastHit = hit, Hits = survivor.Hits + 1 };
        }

        BodyHit stronger = last.Effect > hit.Effect ? last : hit;
        return survivor with
        {
            LastHit = last.Side != hit.Side ? stronger : new BodyHit(at: hit.At, by: stronger.By, side: hit.Side,
                    effect: stronger.Effect, push: last.Push + hit.Push, heavy: stronger.Heavy),
            Hits = survivor.Hits + 1,
        };
    }

    /// <summary>
    /// Lets one blow act on one body. A dead body only gets the record, and so does one that is down or stood up a
    /// moment ago. A body that staggers or falls loses the blow that it has in the air.
    /// </summary>
    private static RunSurvivor Land(RunPublication current, RunSurvivor attacker, RunSurvivor target, Blow blow,
            bool throws)
    {
        ImpactDefinition rule = current.Definitions.Combat.Impact;
        decimal now = current.ElapsedMilliseconds;
        int from = Math.Sign(value: attacker.PositionSubunitsExact - target.PositionSubunitsExact);
        int side = from == 0 ? -attacker.Facing : from;
        decimal margin = Math.Max(val1: 0, val2: blow.Force - ActorProfile.WeightOf(definitions: current.Definitions,
                survivor: target));
        bool thrown = throws && (margin >= rule.KnockdownMargin || target.Stamina < rule.SpentStamina);
        if (target.Health <= 0 || now < target.ActsAt + rule.Steady || margin == 0 && !thrown)
        {
            return Noted(survivor: target, hit: new BodyHit(at: now, by: blow.By, side: side, effect: HitEffect.None,
                    push: 0, heavy: blow.Heavy));
        }

        RunSurvivor pushed = RunLocomotion.Push(survivor: target with { LandsAt = null },
                definitions: current.Definitions, world: current.World, direction: -side,
                distance: Math.Min(val1: margin * rule.PushPerPoint, val2: rule.PushMaximum));
        decimal way = pushed.PositionSubunitsExact - target.PositionSubunitsExact;
        pushed = pushed with { PushedSubunits = target.PushedSubunits + way };
        decimal end = now + Math.Min(val1: margin * rule.StaggerPerPoint, val2: rule.StaggerMaximum);
        RunSurvivor shaken = thrown ? RunPosture.Rest(survivor: pushed, now: now) with
        {
            DownAt = now,
            DownSide = side,
            ActsAt = now + rule.Down + rule.Rise,
        }
                : pushed with { StaggerUntil = Math.Max(val1: target.StaggerUntil ?? end, val2: end) };
        return Noted(survivor: shaken, hit: new BodyHit(at: now, by: blow.By, side: side,
                effect: thrown ? HitEffect.Down : HitEffect.Stagger,
                push: Math.Abs(value: way), heavy: blow.Heavy));
    }
}

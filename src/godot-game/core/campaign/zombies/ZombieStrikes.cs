using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Lets the zombies strike, and lets those without a contact attack from a distance.</summary>
internal static class ZombieStrikes
{
    /// <summary>
    /// Runs in each step after the people of the camp acted and before deaths apply, so a kill of this rule counts in
    /// the same step. The root holds the state after the acts of the people. First every blow whose wind-up is over
    /// lands. Then each zombie begins at most one attack, in ordinal ID order, and a later one sees what the earlier
    /// ones did. No zombie changes another one, so their bodies after the landings stay the present ones. A zombie
    /// with a contact begins a blow or takes a better weapon, and every other one may shoot. On its way home a zombie
    /// shoots only at a person in the reach of its hands or at the wall in its way. One that staggers or is down does
    /// nothing. An empty interval gives no attack.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        if (interval.Now <= interval.Previous || root.Campaign.Ended || root.Campaign.Zombies.IsEmpty)
        {
            return RunCampPolicy.Of(root: root);
        }

        root = LandAll(frame: root);
        var contacts = ContactSlots.Grant(root: root).ToDictionary(keySelector: pair => pair.zombieId,
                elementSelector: pair => pair.targetId, comparer: StringComparer.Ordinal);
        var bodies = root.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0)
                .ToDictionary(keySelector: row => row.Id, comparer: StringComparer.Ordinal);
        NearThreats? near = root.Campaign.Zombies.Any(predicate: record => record.Mode == ZombieMode.Retreat)
                ? new NearThreats(candidate: RunCampPolicy.Of(root: root), definitions: root.Definitions) : null;
        RunPublication frame = root;
        foreach (ZombieRecord record in root.Campaign.Zombies)
        {
            if (!bodies.TryGetValue(key: record.Id, value: out RunSurvivor? body)
                    || RunImpact.Refusal(survivor: body, now: root.ElapsedMilliseconds) is not null)
            {
                continue;
            }

            if (contacts.TryGetValue(key: record.Id, value: out string? targetId))
            {
                frame = ZombieShots.Switch(frame: frame, body: body)
                        ?? Begin(frame: frame, zombie: body, targetId: targetId);
            }
            else if (record.Mode == ZombieMode.Attack)
            {
                frame = ZombieShots.Act(frame: frame, body: body, targetId: record.TargetId);
            }
            else if ((InTheWay(root: root, near: near, body: body) ?? record.TargetId) is { } found)
            {
                frame = ZombieShots.Act(frame: frame, body: body, targetId: found);
            }
        }

        return RunCampPolicy.Of(root: frame);
    }

    /// <summary>Finds the nearest person in the reach of the bare hands of a zombie, or null.</summary>
    private static string? InTheWay(RunPublication root, NearThreats? near, RunSurvivor body)
    {
        return near?.Within(place: RunCombat.Contact(world: root.World, survivor: body),
                reach: root.Definitions.Campaign.Zombies.UnarmedReach).OrderBy(keySelector: row => row.square)
                .ThenBy(keySelector: row => row.id, comparer: StringComparer.Ordinal).Select(selector: row => row.id)
                .FirstOrDefault();
    }

    /// <summary>
    /// Lets one zombie begin a blow at its target. The same frame comes back while it cools down, has too little
    /// stamina or cannot strike.
    /// </summary>
    private static RunPublication Begin(RunPublication frame, RunSurvivor zombie, string targetId)
    {
        return RunWindUp.Begin(current: frame, attacker: zombie, targetId: targetId).population is { } population
                ? RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: frame.Camp, population: population,
                        inventory: frame.Inventory, world: frame.World, combat: frame.Combat)) : frame;
    }

    /// <summary>
    /// Lands the blows of the living zombies whose wind-up is over, in ordinal ID order. A later one sees what the
    /// earlier ones did, so it misses a person who died or was pushed out of its reach. The same frame comes back when
    /// none is due.
    /// </summary>
    private static RunPublication LandAll(RunPublication frame)
    {
        foreach (RunSurvivor zombie in frame.Population.Survivors.Where(predicate: row =>
                row.Hostile && row.LandsAt <= frame.ElapsedMilliseconds && row.Health > 0)
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal).ToArray())
        {
            frame = Land(frame: frame, zombie: zombie);
        }

        return frame;
    }

    /// <summary>
    /// Lands the blow of one zombie. The archers of a struck tower or main building remember who struck it.
    /// </summary>
    private static RunPublication Land(RunPublication frame, RunSurvivor zombie)
    {
        (CombatCandidate struck, decimal damage) = RunWindUp.Land(current: frame, attacker: zombie);
        RunCamp camp = frame.Camp;
        RunWorld world = struck.World;
        if (damage > 0 && zombie.StruckId is { } id)
        {
            world = Damaged(world: world, id: id, damage: damage);
            camp = RunCampGuards.Defended(sites: camp.Sites, id: id) ? camp.WithGuards(guards: RunCampGuards.Struck(
                    state: camp.Guards, structureId: id, survivorId: zombie.Id, at: frame.ElapsedMilliseconds))
                    : camp;
        }

        return RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: camp, population: struck.Population,
                inventory: struck.Inventory, world: world, combat: struck.Combat));
    }

    /// <summary>Takes the raw damage from a structure, as a hostile arrow does.</summary>
    private static RunWorld Damaged(RunWorld world, string id, decimal damage)
    {
        if (damage <= 0 || RunCampSites.DefenseOf(world: world, id: id) is not { Living: true } defense)
        {
            return world;
        }

        decimal left = Math.Max(val1: 0, val2: defense.Health - damage);
        return world.WithDefenses(defenses: world.Defenses.Replace(oldValue: defense, newValue: defense with
        {
            Health = left,
            Living = left > 0,
        }));
    }
}

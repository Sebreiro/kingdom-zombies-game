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

/// <summary>Lets the zombies strike.</summary>
internal static class ZombieStrikes
{
    /// <summary>
    /// Runs in each step after the people of the camp acted and before deaths apply, so a kill of this rule counts in
    /// the same step. The root holds the state after the acts of the people. Each zombie with a contact strikes at
    /// most once, in ordinal ID order, and a later one sees what the earlier ones did. An empty interval gives no
    /// strike.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        if (interval.Now <= interval.Previous || root.Campaign.Ended)
        {
            return RunCampPolicy.Of(root: root);
        }

        RunPublication frame = root;
        foreach ((string zombieId, string targetId) in ContactSlots.Grant(root: root))
        {
            frame = Strike(frame: frame, zombieId: zombieId, targetId: targetId);
        }

        return RunCampPolicy.Of(root: frame);
    }

    /// <summary>
    /// Lets one zombie strike its target. The same frame comes back while it cools down, has too little stamina or
    /// cannot strike, and when the target died in this step. The archers of a struck tower or main building remember
    /// who struck it.
    /// </summary>
    private static RunPublication Strike(RunPublication frame, string zombieId, string targetId)
    {
        RunSurvivor? zombie = frame.Population.Survivors.FirstOrDefault(predicate: row => row.Health > 0
                && StringComparer.Ordinal.Equals(x: row.Id, y: zombieId));
        if (zombie is null)
        {
            return frame;
        }

        (_, CombatCandidate? struck, decimal damage) = RunCombat.StrikeAt(current: frame, attacker: zombie,
                targetId: targetId);
        if (struck is null)
        {
            return frame;
        }

        RunCamp camp = frame.Camp;
        if (damage > 0 && RunCampGuards.Defended(sites: camp.Sites, id: targetId))
        {
            camp = camp.WithGuards(guards: RunCampGuards.Struck(state: camp.Guards, structureId: targetId,
                    survivorId: zombieId, at: frame.ElapsedMilliseconds));
        }

        return RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: camp, population: struck.Population,
                inventory: struck.Inventory, world: Damaged(world: frame.World, id: targetId, damage: damage),
                combat: struck.Combat));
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

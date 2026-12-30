using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>Finds what a melee strike without a named target hits.</summary>
internal static class MeleeTargets
{
    /// <summary>
    /// Finds the nearest living portal that a strike reaches when no body is in reach. The way is measured on the
    /// ground to the near face of the hit box, in the direction the attacker looks; an attacker inside the box touches
    /// it. A zombie never hits a portal.
    /// </summary>
    internal static string? Portal(RunPublication current, RunSurvivor attacker, decimal reach)
    {
        if (attacker.Hostile)
        {
            return null;
        }

        (decimal x, decimal y) origin = RunCombat.Contact(world: current.World, survivor: attacker);
        return PortalDamage.Boxes(current: current)
                .Select(selector: portal => (portal.id, face: origin.x <= portal.bounds.left ? portal.bounds.left
                        : origin.x >= portal.bounds.right ? portal.bounds.right : origin.x,
                        side: origin.x <= portal.bounds.left ? 1 : origin.x >= portal.bounds.right ? -1 : 0))
                .Where(predicate: portal => portal.side != -attacker.Facing
                        && Math.Abs(value: portal.face - origin.x) <= reach
                        && !RunCombat.Obstructed(world: current.World, from: origin, to: (portal.face, origin.y)))
                .OrderBy(keySelector: portal => Math.Abs(value: portal.face - origin.x))
                .ThenBy(keySelector: portal => portal.id, comparer: StringComparer.Ordinal)
                .Select(selector: portal => portal.id).FirstOrDefault();
    }

    /// <summary>
    /// Is true when a strike of the attacker reaches the place of the target now: in front of it, at or within the
    /// reach, and without terrain between them.
    /// </summary>
    internal static bool Reaches(RunWorld world, RunSurvivor attacker, RunSurvivor target, decimal reach)
    {
        (decimal x, decimal y) origin = RunCombat.Contact(world: world, survivor: attacker);
        (decimal x, decimal y) contact = RunCombat.Contact(world: world, survivor: target);
        decimal x = contact.x - origin.x;
        decimal y = contact.y - origin.y;
        return x * attacker.Facing >= 0 && x * x + y * y <= reach * reach
                && !RunCombat.Obstructed(world: world, from: origin, to: contact);
    }

    /// <summary>Finds the nearest of the <see cref="Bodies"/>, or null.</summary>
    internal static RunSurvivor? Body(RunWorld world, RunPopulation population, RunSurvivor attacker,
            decimal reach)
    {
        return Bodies(world: world, population: population, attacker: attacker, reach: reach).FirstOrDefault();
    }

    /// <summary>
    /// Lists the living enemies in front of the attacker within the reach, the nearest first. Terrain between them
    /// hides them, and a survivor inside a building is no target.
    /// </summary>
    internal static IEnumerable<RunSurvivor> Bodies(RunWorld world, RunPopulation population, RunSurvivor attacker,
            decimal reach)
    {
        (decimal x, decimal y) origin = RunCombat.Contact(world: world, survivor: attacker);
        return population.Survivors.Where(predicate: target => target.Health > 0 && target.InsideId is null
                && target.Hostile != attacker.Hostile)
                .Select(selector: target =>
                {
                    (decimal x, decimal y) contact = RunCombat.Contact(world: world, survivor: target);
                    decimal x = contact.x - origin.x;
                    decimal y = contact.y - origin.y;
                    return (target, contact, ahead: x * attacker.Facing >= 0, distance: x * x + y * y);
                })
                .Where(predicate: target => target.ahead && target.distance <= reach * reach
                        && !RunCombat.Obstructed(world: world, from: origin, to: target.contact))
                .OrderBy(keySelector: target => target.distance)
                .ThenBy(keySelector: target => target.target.Id, comparer: StringComparer.Ordinal)
                .Select(selector: target => target.target);
    }
}

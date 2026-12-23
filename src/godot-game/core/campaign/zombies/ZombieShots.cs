using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Lets the zombies attack from a distance.</summary>
internal static class ZombieShots
{
    /// <summary>
    /// Gets the distance from which the zombie attacks its goal without a melee weapon, or null when it has to come to
    /// contact. People and exposed towers are attacked only within the threat range. Spit reaches farther at the main
    /// building and at a wall in the way.
    /// </summary>
    internal static decimal? Range(RunDefinitions definitions, RunSurvivor body, bool threat)
    {
        ZombieSettings rules = definitions.Campaign.Zombies;
        return !Spits(body: body) ? null : threat ? Math.Min(val1: rules.Spit.Reach, val2: rules.ThreatRange)
                : rules.Spit.Reach;
    }

    /// <summary>
    /// Lets one living zombie without a melee contact attack the target of its record. The same frame comes back while
    /// it cools down, has too little stamina or no attack for the distance, and when the target is gone.
    /// </summary>
    internal static RunPublication Act(RunPublication frame, RunSurvivor body, string? targetId)
    {
        if (RunCombat.CoolingDown(current: frame, attacker: body) || !Spits(body: body)
                || Aim(frame: frame, body: body, targetId: targetId) is not { } aim)
        {
            return frame;
        }

        (_, CombatCandidate? shot) = RunCombat.PrepareSpit(current: frame, attacker: body, aim: aim);
        return shot is null ? frame : RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: frame.Camp,
                population: shot.Population, inventory: shot.Inventory, world: frame.World, combat: shot.Combat));
    }

    /// <summary>The archetype with the natural ranged attack of DT-12.</summary>
    private const string Spitter = "spitter";

    private static bool Spits(RunSurvivor body)
    {
        return body.Hostile && StringComparer.Ordinal.Equals(x: body.Role, y: Spitter);
    }

    /// <summary>
    /// Gets the middle of a living target that is at or within the range, or null. The distance to a person is that of
    /// the two contacts, the distance to a structure the one on the ground to its near side.
    /// </summary>
    private static CombatAim? Aim(RunPublication frame, RunSurvivor body, string? targetId)
    {
        (decimal x, decimal y) from = RunCombat.Contact(world: frame.World, survivor: body);
        RunSurvivor? person = frame.Population.Survivors.FirstOrDefault(predicate: row => !row.Hostile
                && row.Health > 0 && StringComparer.Ordinal.Equals(x: row.Id, y: targetId));
        if (person is not null)
        {
            (decimal x, decimal y) = RunCombat.Contact(world: frame.World, survivor: person);
            decimal square = (x - from.x) * (x - from.x) + (y - from.y) * (y - from.y);
            return Range(definitions: frame.Definitions, body: body, threat: true) is { } near && square <= near * near
                    ? new CombatAim(x: (double)x, y: (double)(y + RunTrajectoryContact.CentreSubunits)) : null;
        }

        if (targetId is null || RunCampSites.DefenseOf(world: frame.World, id: targetId) is not { Living: true } target)
        {
            return null;
        }

        bool tower = !target.IsWall && !StringComparer.Ordinal.Equals(x: targetId, y: RunCampSites.MainId);
        decimal way = NearThreats.Box(definitions: frame.Definitions, defense: target).FaceFrom(x: from.x) - from.x;
        return Range(definitions: frame.Definitions, body: body, threat: tower) is { } far
                && Math.Abs(value: way) <= far ? new CombatAim(x: target.Contact.X,
                        y: target.Contact.Y + (RunProjectiles.DefenseHeightSubunits / 2)) : null;
    }
}

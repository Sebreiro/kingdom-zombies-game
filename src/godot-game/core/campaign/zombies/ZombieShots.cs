using System;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// Lets the zombies attack from a distance, with a bow and the arrows they carry or with spit, and lets them take
/// carried gear into their hands when these cannot attack. A zombie never takes anything that it does not carry.
/// </summary>
internal static class ZombieShots
{
    /// <summary>
    /// Gets the distance from which the zombie attacks its goal without a melee weapon, or null when it has to come to
    /// contact. A usable bow with arrows in the other hand or in reserve comes before spit. People and exposed towers
    /// are attacked only within the threat range. Spit reaches farther at the main building and at a wall in the way.
    /// </summary>
    internal static decimal? Range(RunDefinitions definitions, RunInventory inventory, RunSurvivor body, bool threat)
    {
        ZombieSettings rules = definitions.Campaign.Zombies;
        return Bowman(inventory: inventory, id: body.Id) ? rules.ThreatRange : !Spits(body: body) ? null
                : threat ? Math.Min(val1: rules.Spit.Reach, val2: rules.ThreatRange) : rules.Spit.Reach;
    }

    /// <summary>
    /// Lets one living zombie without a melee contact act at the target of its record: it shoots or spits, or it first
    /// takes arrows or another weapon into its hands and attacks in a later step. The same frame comes back while it
    /// cools down, has too little stamina or no attack for the distance, and when the target is gone.
    /// </summary>
    internal static RunPublication Act(RunPublication frame, RunSurvivor body, string? targetId)
    {
        if (RunCombat.CoolingDown(current: frame, attacker: body))
        {
            return frame;
        }

        bool bow = RunBowDraw.Ready(inventory: frame.Inventory, survivorId: body.Id);
        bool idle = !bow && Idle(frame: frame, body: body);
        if (idle && Rearm(frame: frame, body: body, weapon: false) is { } armed)
        {
            return armed;
        }

        CombatCandidate? shot = (bow || Spits(body: body)) && Aim(frame: frame, body: body, targetId: targetId)
                is { } aim ? (bow ? RunCombat.Prepare(current: frame, attacker: body, aim: aim)
                        : RunCombat.PrepareSpit(current: frame, attacker: body, aim: aim)).candidate : null;
        return shot is not null ? RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: frame.Camp,
                population: shot.Population, inventory: shot.Inventory, world: frame.World, combat: shot.Combat))
                : idle ? Wait(frame: frame, body: body) : frame;
    }

    /// <summary>
    /// Gives a zombie in contact the weapon it carries when the one in its hand is broken or its bow is empty, or null
    /// when it cools down or has nothing better than its present hands.
    /// </summary>
    internal static RunPublication? Switch(RunPublication frame, RunSurvivor body)
    {
        return RunCombat.CoolingDown(current: frame, attacker: body) || !Idle(frame: frame, body: body) ? null
                : Rearm(frame: frame, body: body, weapon: true);
    }

    /// <summary>The archetype with the natural ranged attack of DT-12.</summary>
    private const string Spitter = "spitter";

    private static bool Spits(RunSurvivor body)
    {
        return body.Hostile && StringComparer.Ordinal.Equals(x: body.Role, y: Spitter);
    }

    /// <summary>Is true for a usable bow with arrows in the other hand, or with that hand free and a reserve.</summary>
    private static bool Bowman(RunInventory inventory, string id)
    {
        return RunBowDraw.Held(inventory: inventory, survivorId: id) is { bow.Condition: > 0 } hands
                && (hands.other is { } other ? RunCombatRefill.IsArrow(item: other)
                        : inventory.CarriedBy(survivorId: id).Any(predicate: RunCombatRefill.IsArrow));
    }

    /// <summary>
    /// Is true when a bow without arrows or a broken weapon keeps the zombie from an attack that its belongings allow.
    /// </summary>
    private static bool Idle(RunPublication frame, RunSurvivor body)
    {
        return RunCombatRefill.Hands.Any(predicate: slot => frame.Inventory.Equipped(survivorId: body.Id, slot: slot)
                is { } held && (RunCombatRefill.IsBow(item: held) || held.Condition <= 0
                        && frame.Definitions.Combat.Weapons.ContainsKey(key: held.DefinitionId)))
                && !RunCombatRefill.Ready(inventory: frame.Inventory, definitions: frame.Definitions,
                        survivorId: body.Id);
    }

    /// <summary>
    /// Refills the hand beside a bow, or else falls back to a carried melee weapon or to fists, as people do. With the
    /// limit to a weapon it falls back only for a carried one. The result is null when nothing changes.
    /// </summary>
    private static RunPublication? Rearm(RunPublication frame, RunSurvivor body, bool weapon)
    {
        RunInventory inventory = frame.Inventory;
        if (RunCombatRefill.Refill(inventory: inventory, definitions: frame.Definitions, population: frame.Population,
                survivorId: body.Id, excluded: []) is { } refilled)
        {
            return Holding(frame: frame, hands: new CombatRefillResult(inventory: refilled, world: frame.World));
        }

        if (weapon && !inventory.CarriedBy(survivorId: body.Id).Any(predicate: item =>
                !RunCombatRefill.InHand(item: item) && RunCombatRefill.Melee(item: item,
                        definitions: frame.Definitions)))
        {
            return null;
        }

        return RunCombatRefill.Fallback(current: frame, survivor: body, meleePreference:
                frame.Definitions.Camp.Jobs.Equipment.MeleePreference, excluded: []) is { } armed
                ? Holding(frame: frame, hands: armed) : null;
    }

    private static RunPublication Holding(RunPublication frame, CombatRefillResult hands)
    {
        return RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: frame.Camp, population: frame.Population,
                inventory: hands.Inventory, world: hands.World, combat: frame.Combat));
    }

    /// <summary>
    /// Lets a zombie that cannot free its hands try again only after the time of its unarmed attack, because each try
    /// checks the whole inventory. This is no strike, so what it struck before loses its place, and its last blow or
    /// shot does not show again until then.
    /// </summary>
    private static RunPublication Wait(RunPublication frame, RunSurvivor body)
    {
        RunSurvivor waiting = body with
        {
            StruckId = null,
            StrikeAt = null,
            StrikeAim = null,
            LandedAt = null,
            AttackAvailableAt = frame.ElapsedMilliseconds + ActorProfile.Of(definitions: frame.Definitions,
                    survivor: body).Fists.Interval,
        };
        return RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: frame.Camp,
                population: frame.Population.Replace(previous: body, current: waiting), inventory: frame.Inventory,
                world: frame.World, combat: frame.Combat));
    }

    /// <summary>
    /// Gets the middle of a living target that is at or within the range, or null. The distance to a person is that of
    /// the two contacts, the distance to a structure the one on the ground to its near side. A person inside a
    /// building is no target.
    /// </summary>
    private static CombatAim? Aim(RunPublication frame, RunSurvivor body, string? targetId)
    {
        (decimal x, decimal y) from = RunCombat.Contact(world: frame.World, survivor: body);
        RunSurvivor? person = frame.Population.Survivors.FirstOrDefault(predicate: row => !row.Hostile
                && row.Health > 0 && row.InsideId is null
                && StringComparer.Ordinal.Equals(x: row.Id, y: targetId));
        if (person is not null)
        {
            (decimal x, decimal y) = RunCombat.Contact(world: frame.World, survivor: person);
            decimal square = (x - from.x) * (x - from.x) + (y - from.y) * (y - from.y);
            return Range(definitions: frame.Definitions, inventory: frame.Inventory, body: body, threat: true)
                    is { } near && square <= near * near ? new CombatAim(x: (double)x,
                            y: (double)(y + RunTrajectoryContact.CentreSubunits)) : null;
        }

        if (targetId is null || RunCampSites.DefenseOf(world: frame.World, id: targetId) is not { Living: true } target)
        {
            return null;
        }

        bool tower = !target.IsWall && !StringComparer.Ordinal.Equals(x: targetId, y: RunCampSites.MainId);
        decimal way = NearThreats.Box(definitions: frame.Definitions, defense: target).FaceFrom(x: from.x) - from.x;
        return Range(definitions: frame.Definitions, inventory: frame.Inventory, body: body, threat: tower)
                is { } far && Math.Abs(value: way) <= far ? new CombatAim(x: target.Contact.X,
                        y: target.Contact.Y + (RunProjectiles.DefenseHeightSubunits / 2)) : null;
    }
}

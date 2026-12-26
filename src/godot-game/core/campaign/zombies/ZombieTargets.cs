using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// Chooses what each zombie goes for: the nearest person or exposed tower within the threat range, otherwise the
/// main building, and always the first completed wall that stands before it. A defender of a living portal first goes
/// for people that threaten the portal or the defender. The choice does not know how many zombies can strike one
/// target; <see cref="ContactSlots"/> does. A zombie that can attack from a distance stops there. A retreating
/// zombie goes only for its portal and for a wall that was completed behind it.
/// </summary>
internal static class ZombieTargets
{
    /// <summary>
    /// The distance from the middle of the main building to each side of its hit box, in subunits. The map gives the
    /// main building no collision rectangle, so contacts use the box in which arrows hit it.
    /// </summary>
    internal const long MainHalfWidth = 250;

    /// <summary>
    /// Runs last in a moment and only while the run is not lost, so it sees the final people, buildings and portals. It
    /// writes target, direction and stop position for the next step. A dead zombie loses its choice. The same frame
    /// comes back when no choice changes.
    /// </summary>
    internal static CampaignFrame Choose(CampaignFrame frame)
    {
        ImmutableArray<ZombieRecord> records = frame.Campaign.Zombies;
        if (records.IsEmpty)
        {
            return frame;
        }

        CampBundle candidate = frame.Candidate;
        RunDefinitions definitions = frame.Moment.Interval.Definitions;
        var threats = new NearThreats(candidate: candidate, definitions: definitions);
        Dictionary<string, RunSurvivor> bodies = LivingBodies(population: candidate.Population);
        Dictionary<string, long> portals = LivingPortals(frame: frame);
        ImmutableArray<ZombieRecord>.Builder? changed = null;
        for (int index = 0; index < records.Length; index++)
        {
            ZombieRecord record = records[index];
            (string? targetId, int direction, decimal? stopX) = (null, 0, null);
            if (bodies.TryGetValue(key: record.Id, value: out RunSurvivor? body))
            {
                (targetId, direction, stopX) = record.Mode == ZombieMode.Attack
                        ? Decide(candidate: candidate, definitions: definitions, threats: threats, body: body,
                                defended: Defended(record: record, portals: portals))
                        : Return(candidate: candidate, definitions: definitions, threats: threats, body: body,
                                home: record.DestinationId is { } id && portals.TryGetValue(key: id,
                                        value: out long x) ? new ZombieGoal(id: id, left: x, right: x) : null);
            }

            if (record.Direction == direction && record.StopX == stopX
                    && StringComparer.Ordinal.Equals(x: record.TargetId, y: targetId))
            {
                continue;
            }

            changed ??= records.ToBuilder();
            changed[index] = record with { TargetId = targetId, Direction = direction, StopX = stopX };
        }

        return changed is null ? frame : frame.WithCampaign(campaign: frame.Campaign.WithZombies(
                zombies: changed.ToImmutable()));
    }

    /// <summary>Gives the world place of each portal that lives at the end of the moment.</summary>
    internal static Dictionary<string, long> LivingPortals(CampaignFrame frame)
    {
        var living = frame.Campaign.Portals.Where(predicate: portal => portal.DestroyedAt is null)
                .Select(selector: portal => portal.Id).ToHashSet(comparer: StringComparer.Ordinal);
        return frame.Candidate.Camp.Territory.Portals.Where(predicate: portal => living.Contains(item: portal.Id))
                .ToDictionary(keySelector: portal => portal.Id, elementSelector: portal => portal.X,
                        comparer: StringComparer.Ordinal);
    }

    /// <summary>Gives the living hostile bodies by ID.</summary>
    internal static Dictionary<string, RunSurvivor> LivingBodies(RunPopulation population)
    {
        return population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0).ToDictionary(
                keySelector: row => row.Id, comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the place of the living portal that the zombie defends, or null. Only the ID of its wave says that it was
    /// sent as a defender, because the wave itself is gone after its last release.
    /// </summary>
    private static long? Defended(ZombieRecord record, Dictionary<string, long> portals)
    {
        return record.WaveId.StartsWith(value: PortalDefenders.WavePrefix, comparisonType: StringComparison.Ordinal)
                && portals.TryGetValue(key: record.SourceId, value: out long place) ? place : null;
    }

    /// <summary>Decides for one living zombie that attacks.</summary>
    private static (string? targetId, int direction, decimal? stopX) Decide(CampBundle candidate,
            RunDefinitions definitions, NearThreats threats, RunSurvivor body, long? defended)
    {
        RunWorld world = candidate.World;
        (decimal x, decimal y) = RunCombat.Contact(world: world, survivor: body);
        long main = world.MainBuilding.X;
        ZombieGoal? attacker = defended is { } portal ? threats.NearestAttacker(x: x, y: y, portalX: portal) : null;
        ZombieGoal? threat = attacker ?? threats.Nearest(x: x, y: y);
        ZombieGoal goal = threat ?? new ZombieGoal(id: RunCampSites.MainId, left: main - MainHalfWidth,
                right: main + MainHalfWidth);
        ZombieGoal? wall = threats.WallBefore(goal: goal, x: x);
        return Approach(candidate: candidate, definitions: definitions, body: body, goal: wall ?? goal, x: x,
                threat: threat is not null && wall is null);
    }

    /// <summary>
    /// Leads a retreating zombie to exactly the x of its portal. It looks for nobody on its way. Only a completed wall
    /// between them becomes its target. At its portal it stands still until the next step lets it leave.
    /// </summary>
    private static (string? targetId, int direction, decimal? stopX) Return(CampBundle candidate,
            RunDefinitions definitions, NearThreats threats, RunSurvivor body, ZombieGoal? home)
    {
        if (home is not { } goal)
        {
            return (null, 0, null);
        }

        long origin = candidate.World.Origin.X;
        decimal x = origin + body.PositionSubunitsExact;
        int direction = goal.DirectionFrom(x: x);
        return threats.WallBefore(goal: goal, x: x) is { } wall
                ? Approach(candidate: candidate, definitions: definitions, body: body, goal: wall, x: x, threat: false)
                : (null, direction, direction == 0 ? null : goal.Left - origin);
    }

    /// <summary>
    /// Leads a zombie at the place to the distance from which it attacks the goal. A zombie that is there or nearer
    /// stands still without a stop position; it never steps back.
    /// </summary>
    private static (string? targetId, int direction, decimal? stopX) Approach(CampBundle candidate,
            RunDefinitions definitions, RunSurvivor body, ZombieGoal goal, decimal x, bool threat)
    {
        int direction = goal.DirectionFrom(x: x);
        decimal? range = ZombieShots.Range(definitions: definitions, inventory: candidate.Inventory, body: body,
                threat: threat);
        decimal reach = range ?? RunCombat.MeleeReach(definitions: definitions, inventory: candidate.Inventory,
                survivor: body) ?? definitions.Campaign.Zombies.UnarmedReach;
        decimal stop = goal.FaceFrom(x: x) - direction * reach;
        return direction * (stop - x) > 0 ? (goal.Id, direction, stop - candidate.World.Origin.X)
                : (goal.Id, 0, null);
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>
/// Chooses what each zombie goes for: the nearest person or exposed tower within the threat range, otherwise the
/// main building, and always the first completed wall that stands before it. Three rules have no place here yet: the
/// limit of zombies at one target with the first aim of portal defenders, the distance of a shooter, and the way of a
/// retreat.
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
    /// writes target, direction and stop position for the next step. A dead zombie loses its choice, and a retreating
    /// one keeps its own. The same frame comes back when no choice changes.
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
        var bodies = candidate.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0)
                .ToDictionary(keySelector: row => row.Id, comparer: StringComparer.Ordinal);
        ImmutableArray<ZombieRecord>.Builder? changed = null;
        for (int index = 0; index < records.Length; index++)
        {
            ZombieRecord record = records[index];
            if (record.Mode != ZombieMode.Attack)
            {
                continue;
            }

            (string? targetId, int direction, decimal? stopX) = bodies.TryGetValue(key: record.Id,
                    value: out RunSurvivor? body) ? Decide(candidate: candidate, definitions: definitions,
                            threats: threats, body: body) : (null, 0, null);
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

    /// <summary>
    /// Decides for one living zombie. A zombie that is at its reach or nearer stands still without a stop position;
    /// it never steps back.
    /// </summary>
    private static (string? targetId, int direction, decimal? stopX) Decide(CampBundle candidate,
            RunDefinitions definitions, NearThreats threats, RunSurvivor body)
    {
        RunWorld world = candidate.World;
        (decimal x, decimal y) = RunCombat.Contact(world: world, survivor: body);
        long main = world.MainBuilding.X;
        ZombieGoal goal = threats.Nearest(x: x, y: y) ?? new ZombieGoal(id: RunCampSites.MainId,
                left: main - MainHalfWidth, right: main + MainHalfWidth);
        goal = threats.WallBefore(goal: goal, x: x) ?? goal;
        int direction = goal.DirectionFrom(x: x);
        decimal reach = RunCombat.MeleeReach(definitions: definitions, inventory: candidate.Inventory,
                survivor: body) ?? definitions.Campaign.Zombies.UnarmedReach;
        decimal stop = goal.FaceFrom(x: x) - direction * reach;
        return direction * (stop - x) > 0 ? (goal.Id, direction, stop - world.Origin.X) : (goal.Id, 0, null);
    }
}

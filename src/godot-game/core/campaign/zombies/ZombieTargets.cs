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

/// <summary>Chooses what each zombie goes for.</summary>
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
                    value: out RunSurvivor? body) ? Decide(candidate: candidate, definitions: definitions, body: body)
                    : (null, 0, null);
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

    private static (string? targetId, int direction, decimal? stopX) Decide(CampBundle candidate,
            RunDefinitions definitions, RunSurvivor body)
    {
        RunWorld world = candidate.World;
        decimal x = RunCampSafety.ContactX(world: world, survivor: body);
        long main = world.MainBuilding.X;
        var goal = new Goal(id: RunCampSites.MainId, left: main - MainHalfWidth, right: main + MainHalfWidth);
        int direction = goal.DirectionFrom(x: x);
        if (ZombieMovement.WallAhead(definitions: definitions, world: world, contactX: x, direction: direction)
                is { } wall && direction * (goal.FaceFrom(x: x) - wall.face) > 0)
        {
            goal = new Goal(id: wall.id, left: wall.face, right: wall.face);
        }

        decimal reach = RunCombat.MeleeReach(definitions: definitions, inventory: candidate.Inventory,
                survivor: body) ?? definitions.Campaign.Zombies.UnarmedReach;
        decimal stop = goal.FaceFrom(x: x) - direction * reach;
        return direction * (stop - x) > 0 ? (goal.Id, direction, stop - world.Origin.X) : (goal.Id, 0, null);
    }

    /// <summary>What a zombie goes for: a building between its two sides, or a person at one place.</summary>
    private readonly record struct Goal
    {
        internal Goal(string id, decimal left, decimal right)
        {
            Id = id;
            Left = left;
            Right = right;
        }

        internal string Id { get; }
        internal decimal Left { get; }
        internal decimal Right { get; }

        /// <summary>Gets the way to the goal, or 0 for a place inside it.</summary>
        internal int DirectionFrom(decimal x)
        {
            return x > Right ? -1 : x < Left ? 1 : 0;
        }

        /// <summary>Gets the point of the goal that is nearest to the place.</summary>
        internal decimal FaceFrom(decimal x)
        {
            return Math.Clamp(value: x, min: Left, max: Right);
        }
    }
}

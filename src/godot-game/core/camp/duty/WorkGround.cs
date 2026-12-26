using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// A stretch of ground on one side of a target from which its workers work, as distances from the pivot
/// (<see cref="Pivot"/>). A building has one: its whole reach. A clearing has one at each trunk: from the reach of the
/// axe before the wood to the middle of the trunk.
/// </summary>
internal sealed record WorkGround
{
    /// <summary>
    /// How far in front of its feet a person with an axe meets the wood: 0.85 u. The head of the axe in the clip
    /// <c>chop</c> goes at least so far for every body. The test of the character rig measures it.
    /// </summary>
    internal const long AxeReachSubunits = 850;

    /// <summary>Gets the distance of the first place.</summary>
    internal long Top { get; }

    /// <summary>Gets the distance of the last place that is allowed.</summary>
    internal long Lowest { get; }

    /// <summary>
    /// Gets the x that the workers of a target walk to and look at: the middle of a building, or the middle of the
    /// trunk that is nearest to the middle of a clearing. So a worker has a trunk in front of it from both sides.
    /// </summary>
    internal static long Pivot(RunDefinitions definitions, PaidWork work)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: work);
        return work.X + (Trees(definitions: definitions, work: work)
                .MinBy(keySelector: tree => Math.Abs(value: tree.OffsetSubunits))?.OffsetSubunits ?? 0);
    }

    /// <summary>
    /// Lists the grounds on this side of the pivot (-1 left, 1 right), the outer one first. Behind the middle of an
    /// outer trunk there is nothing to hit, so its last place keeps the longest walk of a step from it. The trunk at
    /// the pivot is in front of a worker from both sides, so its places go down to its middle. While a hostile is near
    /// the pivot or the longest walk behind it, they end before the middle of the clearing: only the way up to there is
    /// known to be safe.
    /// </summary>
    internal static ImmutableArray<WorkGround> Of(RunDefinitions definitions, RunWorld world, PaidWork work, int side)
    {
        long pivot = Pivot(definitions: definitions, work: work);
        long centre = (work.X - pivot) * side;
        long edge = centre + work.ReachSubunits;
        ImmutableArray<ClearingTree> trees = Trees(definitions: definitions, work: work);
        long past = pivot - (side * WorkPlaces.LongestWalkSubunits);
        long last = RunCampSafety.RouteClear(world: world, from: pivot, to: past) ? 0
                : Math.Max(val1: 0, val2: centre + WorkPlaces.LongestWalkSubunits);
        return trees.IsEmpty ? [new WorkGround(top: edge, bottom: 0, lowest: WorkPlaces.SpacingSubunits)]
                : [.. trees.Select(selector: tree => (Middle: (work.X + tree.OffsetSubunits - pivot) * side,
                        Wood: tree.WidthSubunits / 2))
                        .Where(predicate: trunk => trunk.Middle >= 0)
                        .Select(selector: trunk => new WorkGround(top: Math.Min(val1: edge, val2: trunk.Middle
                                + trunk.Wood + AxeReachSubunits), bottom: trunk.Middle, lowest: trunk.Middle == 0
                                        ? last : trunk.Middle + WorkPlaces.LongestWalkSubunits))
                        .OrderByDescending(keySelector: ground => ground.Top)];
    }

    /// <summary>Is true for a worker that stands at this distance: it works here.</summary>
    internal bool Holds(decimal distance)
    {
        return distance <= Top && distance >= _bottom;
    }

    /// <summary>
    /// Is true when no taken distance lies in the same part of the row as this one. A part is one spacing long.
    /// </summary>
    internal bool Free(IEnumerable<decimal> taken, decimal distance)
    {
        ArgumentNullException.ThrowIfNull(argument: taken);
        return !taken.Any(predicate: other => Holds(distance: other) && Part(distance: other) == Part(
                distance: distance));
    }

    private readonly long _bottom;

    private WorkGround(long top, long bottom, long lowest)
    {
        Top = top;
        Lowest = lowest;
        _bottom = bottom;
    }

    private decimal Part(decimal distance)
    {
        return decimal.Floor(d: (Top - distance) / WorkPlaces.SpacingSubunits);
    }

    private static ImmutableArray<ClearingTree> Trees(RunDefinitions definitions, PaidWork work)
    {
        return work.Kind == CampActivityKind.Clearing
                && RunCampTerritory.Definition(definitions: definitions, id: work.TargetId) is { } site
                ? site.Trees : [];
    }
}

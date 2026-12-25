using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// A stretch of ground on one side of a target from which its workers work, as distances from the middle of the
/// target. A building has one: its whole reach. A clearing has one at each trunk that a worker on this side has in
/// front of it: from the reach of the axe before the wood to the middle of the trunk.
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
    /// Lists the grounds of the target on this side of it (-1 left, 1 right), the outer one first. A trunk without
    /// room for one place on this side of the middle has none.
    /// </summary>
    internal static ImmutableArray<WorkGround> Of(RunDefinitions definitions, PaidWork work, int side)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: work);
        ImmutableArray<ClearingTree> trees = Trees(definitions: definitions, work: work);
        return trees.IsEmpty
                ? [new WorkGround(top: work.ReachSubunits, bottom: 0, lowest: WorkPlaces.SpacingSubunits)]
                : [.. trees.Select(selector: tree => At(tree: tree, reach: work.ReachSubunits, side: side))
                        .Where(predicate: ground => ground.Top >= ground.Lowest)
                        .OrderByDescending(keySelector: ground => ground.Top)];
    }

    /// <summary>
    /// Gets the middle of the nearest trunk when the worker of a clearing has no trunk between itself and the middle
    /// or behind the middle: it stands past the last one and turns back to it. Else null.
    /// </summary>
    internal static long? Passed(RunDefinitions definitions, PaidWork work, decimal x)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: work);
        decimal offset = x - work.X;
        int side = Math.Sign(value: offset);
        ImmutableArray<ClearingTree> trees = Trees(definitions: definitions, work: work);
        return trees.IsEmpty || Math.Abs(value: offset) > work.ReachSubunits
                || side != 0 && trees.Any(predicate: tree => tree.OffsetSubunits * side < offset * side) ? null
                : work.X + trees.Select(selector: tree => tree.OffsetSubunits)
                        .MinBy(keySelector: middle => Math.Abs(value: middle - offset));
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

    private static WorkGround At(ClearingTree tree, long reach, int side)
    {
        long middle = tree.OffsetSubunits * side;
        long bottom = Math.Max(val1: 0, val2: middle);
        return new WorkGround(top: Math.Min(val1: reach, val2: middle + tree.WidthSubunits / 2 + AxeReachSubunits),
                bottom: bottom, lowest: bottom + WorkPlaces.LongestWalkSubunits);
    }

    private static ImmutableArray<ClearingTree> Trees(RunDefinitions definitions, PaidWork work)
    {
        return work.Kind == CampActivityKind.Clearing
                && RunCampTerritory.Definition(definitions: definitions, id: work.TargetId) is { } site
                ? site.Trees : [];
    }
}

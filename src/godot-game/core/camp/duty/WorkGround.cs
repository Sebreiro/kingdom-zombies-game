using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// A stretch of ground on one side of a target from which its workers work, as distances from the middle of the
/// target. A target has one: its whole reach.
/// </summary>
internal sealed record WorkGround
{
    /// <summary>Gets the distance of the first place.</summary>
    internal long Top { get; }

    /// <summary>Gets the distance of the last place that is allowed.</summary>
    internal long Lowest { get; }

    /// <summary>Lists the grounds of the target, the outer one first.</summary>
    internal static ImmutableArray<WorkGround> Of(PaidWork work)
    {
        ArgumentNullException.ThrowIfNull(argument: work);
        return [new WorkGround(top: work.ReachSubunits, bottom: 0, lowest: WorkPlaces.SpacingSubunits)];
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
}

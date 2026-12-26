using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The places of the workers of one target beside each other. Without them everybody stops at the edge of the reach,
/// so all workers from one side stand on one spot and look like one person. At a building the first place is the edge
/// of the reach, and each next place lies one spacing nearer to the target. At a clearing the places are the spots from
/// which the axe meets a trunk, so nobody chops the air. All distances are measured from the pivot of the target
/// (<see cref="WorkGround.Pivot"/>).
/// <para>
/// Nothing is stored. The distances of the people who stand there decide. A worker that stands keeps its place as long
/// as nobody who goes before it stands nearer than the shoulder room. The one that has this work already goes before a
/// newcomer, then the one nearer to the target, then the lower survivor id. Everybody else walks on to the first free
/// place that lies nearer to the target, and never back; the ones on the way choose first. When there is none it stays
/// where it is, or goes to the last tree of the clearing. The host decides this for everybody.
/// </para>
/// <para>
/// So a newcomer without a free place sends nobody away, also not later, when it has the work too: a place that is
/// free for the outer one of two people is free for the inner one as well, and the newcomer has found none.
/// </para>
/// <para>
/// The places change no work: a worker counts from the edge of the full reach on, also on its way to its place.
/// </para>
/// </summary>
internal static class WorkPlaces
{
    /// <summary>
    /// The distance of two places: 0.7 u. It shows two people side by side, and it leaves four places in the smallest
    /// reach of 3 u, more than the three workers of a target. It is a matter of the picture, not of the balance, so it
    /// is no number of the configuration.
    /// </summary>
    internal const long SpacingSubunits = 700;

    /// <summary>
    /// The room that a person who stands needs: 0.5 u, about the width of a drawn body. It is less than the distance
    /// of two places, because a worker stops up to one step behind its place. So two neighbours in the row do not send
    /// each other away.
    /// </summary>
    internal const long ShoulderSubunits = 500;

    /// <summary>
    /// The longest walk of one step of the game: 0.45 u, 150 ms at the full speed. Godot cuts the time of a frame at
    /// <c>max_physics_steps_per_frame / physics_ticks_per_second</c>. The project keeps the values 8 and 60 of the
    /// engine, so that is 133 ms; the longest frame that was measured after a long pause had 139 ms. A walk that was
    /// decided in one step goes on for the whole next step, so every place keeps this distance from the ground where
    /// nobody may stop. In a longer step, which only a direct call can make, there are no places: everybody stops at
    /// the edge of the reach, and the walk can end behind the middle of the target.
    /// </summary>
    internal const long LongestWalkSubunits = 450;

    /// <summary>
    /// Gets how near to the pivot the worker goes: its own distance when it stops here, or less when it walks on to its
    /// place. Outside the reach of the work, which is measured from the middle of the target, it always walks on.
    /// </summary>
    internal static long Reach(CampPolicyContext context, RunSurvivor survivor, PaidWork work, decimal x)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: work);
        if (Math.Abs(value: work.X - x) > work.ReachSubunits)
        {
            return 0;
        }

        RunDefinitions definitions = context.Interval.Definitions;
        long pivot = WorkGround.Pivot(definitions: definitions, work: work);
        long here = (long)decimal.Ceiling(d: Math.Abs(value: x - pivot));
        if (Stride(interval: context.Interval) > LongestWalkSubunits)
        {
            return here;
        }

        ImmutableArray<WorkGround> grounds = WorkGround.Of(definitions: definitions, world: context.Candidate.World,
                work: work, side: x < pivot ? -1 : 1);
        Spot[] spots = [.. Spots(bundle: context.Candidate, survivor: survivor, work: work, x: x, pivot: pivot)
                .OrderBy(keySelector: spot => !spot.Held)
                .ThenBy(keySelector: spot => spot.Distance)
                .ThenBy(keySelector: spot => spot.Id, comparer: StringComparer.Ordinal)];
        var taken = new List<decimal>();
        ImmutableHashSet<string> settled = [.. spots.Where(predicate: spot => !spot.Walking
                && Settles(grounds: grounds, taken: taken, distance: spot.Distance)).Select(selector: spot => spot.Id)];
        foreach (Spot spot in spots.Where(predicate: spot => !settled.Contains(item: spot.Id))
                .OrderByDescending(keySelector: spot => spot.Walking))
        {
            decimal place = Place(grounds: grounds, taken: taken, distance: spot.Distance);
            taken.Add(item: place);
            if (StringComparer.Ordinal.Equals(x: spot.Id, y: survivor.Id))
            {
                return place < spot.Distance ? (long)decimal.Floor(d: place) : here;
            }
        }

        return here;
    }

    /// <summary>
    /// Takes the distance for a worker that stands there and is true, when it stands at its work and has its shoulder
    /// room.
    /// </summary>
    private static bool Settles(ImmutableArray<WorkGround> grounds, List<decimal> taken, decimal distance)
    {
        if (Near(taken: taken, distance: distance) is not null
                || !grounds.Any(predicate: ground => ground.Holds(distance: distance)))
        {
            return false;
        }

        taken.Add(item: distance);
        return true;
    }

    /// <summary>
    /// Finds where a worker at this distance stops: here when it has reached a free place of the row, else at the first
    /// free one that is nearer to the target. When the row has none, the shoulder room alone counts. Without a free
    /// place the worker stays, or it shares the last tree when it stands at none.
    /// </summary>
    private static decimal Place(ImmutableArray<WorkGround> grounds, List<decimal> taken, decimal distance)
    {
        if (Near(taken: taken, distance: distance) is null && grounds.Any(predicate: ground =>
                ground.Holds(distance: distance) && ground.Free(taken: taken, distance: distance)))
        {
            return distance;
        }

        foreach (WorkGround ground in grounds)
        {
            for (decimal row = ground.Top; row >= ground.Lowest; row -= SpacingSubunits)
            {
                decimal place = Beside(taken: taken, distance: row);
                if (place < distance && place >= ground.Lowest && ground.Free(taken: taken, distance: place))
                {
                    return place;
                }
            }
        }

        foreach (WorkGround ground in grounds)
        {
            decimal place = Beside(taken: taken, distance: Math.Min(val1: distance, val2: ground.Top));
            if (place >= ground.Lowest)
            {
                return place;
            }
        }

        return grounds.Any(predicate: ground => ground.Holds(distance: distance)) ? distance
                : Math.Min(val1: distance, val2: grounds.LastOrDefault()?.Top ?? distance);
    }

    /// <summary>Gives way toward the target until nobody is nearer than the shoulder room.</summary>
    private static decimal Beside(List<decimal> taken, decimal distance)
    {
        while (Near(taken: taken, distance: distance) is { } other)
        {
            distance = other - ShoulderSubunits;
        }

        return distance;
    }

    /// <summary>
    /// Finds the innermost of the taken distances that are nearer to this one than the shoulder room, or null.
    /// </summary>
    private static decimal? Near(List<decimal> taken, decimal distance)
    {
        return taken.Where(predicate: other => Math.Abs(value: other - distance) < ShoulderSubunits)
                .Select(selector: other => (decimal?)other).Min();
    }

    /// <summary>
    /// Lists where the unleased workers of the target stand on the survivor's side of the pivot, the survivor itself
    /// included: it can be new on the target.
    /// </summary>
    private static IEnumerable<Spot> Spots(CampBundle bundle, RunSurvivor survivor, PaidWork work, decimal x,
            long pivot)
    {
        yield return At(bundle: bundle, survivorId: survivor.Id, work: work, offset: x - pivot);
        foreach (CampActivity activity in bundle.Camp.People.Activities)
        {
            if (StringComparer.Ordinal.Equals(x: activity.SurvivorId, y: survivor.Id)
                    || !BuildDuty.Holds(activity: activity, work: work)
                    || bundle.Population.Leased(survivorId: activity.SurvivorId)
                    || bundle.Population.Survivors.FirstOrDefault(predicate: row => row.EligibleForControl
                            && StringComparer.Ordinal.Equals(x: row.Id, y: activity.SurvivorId)) is not { } other)
            {
                continue;
            }

            decimal spot = RunCampSafety.ContactX(world: bundle.World, survivor: other);
            if (spot < pivot == x < pivot && Math.Abs(value: work.X - spot) <= work.ReachSubunits)
            {
                yield return At(bundle: bundle, survivorId: other.Id, work: work, offset: spot - pivot);
            }
        }
    }

    private static Spot At(CampBundle bundle, string survivorId, PaidWork work, decimal offset)
    {
        int direction = bundle.Camp.IntentFor(survivorId: survivorId)?.Direction ?? 0;
        return new Spot(id: survivorId, walking: direction * offset < 0, held: BuildDuty.Holds(
                activity: bundle.Camp.People.ActivityOf(survivorId: survivorId), work: work),
                distance: Math.Abs(value: offset));
    }

    /// <summary>Gets how far a survivor without a load walks in a step like this one, in subunits.</summary>
    private static decimal Stride(CampInterval interval)
    {
        decimal milliseconds = interval.Now - interval.Previous;
        return milliseconds / 1000 * interval.Definitions.Locomotion.WalkSpeed * RunWorld.SubunitsPerUnit;
    }

    /// <summary>
    /// Where one worker of the target is: its distance from the pivot, whether it walks toward it, and whether it had
    /// this work before this decision. One that a long step has carried past the pivot counts as standing, so it does
    /// not walk to and fro.
    /// </summary>
    private sealed record Spot
    {
        internal Spot(string id, bool walking, bool held, decimal distance)
        {
            Id = id;
            Walking = walking;
            Held = held;
            Distance = distance;
        }

        internal string Id { get; }
        internal bool Walking { get; }
        internal bool Held { get; }
        internal decimal Distance { get; }
    }
}

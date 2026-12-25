using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The places of the workers of one target beside each other. Without them everybody stops at the edge of the reach,
/// so all workers from one side stand on one spot and look like one person. The first place is the edge of the reach,
/// where a single worker always stops. Each next place lies one spacing nearer to the target.
/// <para>
/// Nothing is stored. A place is the strip of ground in which a worker stands, so one that has its place keeps it,
/// also when another one leaves. Two in one strip: the one that stands wins against the one that walks, then the
/// lower survivor id. The other one walks on to the first free place that lies nearer to the target, and never back.
/// When there is none it stays where it is. The host decides this for everybody.
/// </para>
/// <para>
/// The places change no work: a worker counts from the edge of the full reach on, also on its way to its place.
/// </para>
/// </summary>
internal static class WorkPlaces
{
    /// <summary>
    /// The distance of two places: 0.7 u. It is the shoulder room that shows two people side by side, and it leaves
    /// four places in the smallest reach of 3 u, more than the three workers of a target. It is a matter of the
    /// picture, not of the balance, so it is no number of the configuration.
    /// </summary>
    internal const long SpacingSubunits = 700;

    /// <summary>
    /// Gets how near to its target the worker goes: the reach of the work, or less when the places before are taken.
    /// Outside the reach, and in a step in which a walk is longer than one spacing, it is always the full reach, so
    /// nobody walks past its place and back.
    /// </summary>
    internal static long Reach(CampPolicyContext context, RunSurvivor survivor, PaidWork work, decimal x)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: work);
        long reach = work.ReachSubunits;
        if (Math.Abs(value: work.X - x) > reach || Stride(interval: context.Interval) > SpacingSubunits)
        {
            return reach;
        }

        Spot[] spots = [.. Spots(bundle: context.Candidate, survivor: survivor, work: work, x: x)
                .OrderBy(keySelector: spot => spot.Walking)
                .ThenBy(keySelector: spot => spot.Id, comparer: StringComparer.Ordinal)];
        var taken = new HashSet<long>();
        ImmutableHashSet<string> settled = [.. spots.Where(predicate: spot => !spot.Walking
                && taken.Add(item: spot.Place)).Select(selector: spot => spot.Id)];
        long last = reach / SpacingSubunits - 1;
        foreach (Spot spot in spots.Where(predicate: spot => !settled.Contains(item: spot.Id)))
        {
            long place = spot.Place;
            while (place <= last && taken.Contains(item: place))
            {
                place++;
            }

            place = place > last ? spot.Place : place;
            _ = taken.Add(item: place);
            if (StringComparer.Ordinal.Equals(x: spot.Id, y: survivor.Id))
            {
                return reach - place * SpacingSubunits;
            }
        }

        return reach;
    }

    /// <summary>
    /// Lists the strips in which the unleased workers of the target stand on the survivor's side of it, the survivor
    /// itself included: it can be new on the target.
    /// </summary>
    private static IEnumerable<Spot> Spots(CampBundle bundle, RunSurvivor survivor, PaidWork work, decimal x)
    {
        int side = Math.Sign(value: work.X - x);
        yield return At(bundle: bundle, survivorId: survivor.Id, work: work, x: x);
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
            if (Math.Sign(value: work.X - spot) == side && Math.Abs(value: work.X - spot) <= work.ReachSubunits)
            {
                yield return At(bundle: bundle, survivorId: other.Id, work: work, x: spot);
            }
        }
    }

    private static Spot At(CampBundle bundle, string survivorId, PaidWork work, decimal x)
    {
        decimal inside = work.ReachSubunits - Math.Abs(value: work.X - x);
        bool walking = (bundle.Camp.IntentFor(survivorId: survivorId)?.Direction ?? 0) != 0;
        return new Spot(id: survivorId, walking: walking, place: (long)decimal.Floor(d: inside / SpacingSubunits));
    }

    /// <summary>Gets how far a survivor without a load walks in a step like this one, in subunits.</summary>
    private static decimal Stride(CampInterval interval)
    {
        decimal milliseconds = interval.Now - interval.Previous;
        return milliseconds / 1000 * interval.Definitions.Locomotion.WalkSpeed * RunWorld.SubunitsPerUnit;
    }

    /// <summary>Where one worker of the target is: its strip, counted from the edge of the reach.</summary>
    private sealed record Spot
    {
        internal Spot(string id, bool walking, long place)
        {
            Id = id;
            Walking = walking;
            Place = place;
        }

        internal string Id { get; }
        internal bool Walking { get; }
        internal long Place { get; }
    }
}

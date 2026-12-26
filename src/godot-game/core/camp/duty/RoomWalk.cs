using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The walk to the stash that only makes room (<see cref="PackRoom"/>). It uses the haul return record, but at a stage
/// of its own, because its load is no goods: everything on its list belongs to the survivor, for example the two clubs
/// in the hands of a master that needs them free for a new bow (specification 17.9, Making room and Weapons at the
/// bell).
/// <para>
/// So the list holds only for the walk. When the walk ends before the stash, in whatever way, the things leave the list
/// and are the own things that they were before. The survivor fights with them, eats them and keeps them at a job
/// change. After that <see cref="PackRoom"/> finds the same load again. No item moves here.
/// </para>
/// <para>
/// The stage is part of the record, so a saved run keeps it. A guest never sees it: a row of the people list has no
/// stage.
/// </para>
/// </summary>
internal static class RoomWalk
{
    /// <summary>The stage of a Hauling record whose load is the survivor's own things.</summary>
    internal const int Stage = 2;

    /// <summary>Is true for the record of this walk.</summary>
    internal static bool Is(CampActivity? activity)
    {
        return activity is { Kind: CampActivityKind.Hauling, Stage: Stage };
    }

    /// <summary>
    /// Is true when the load of a walk that starts from this record is the survivor's own things only: the record lists
    /// nothing, or it is such a walk already. False when the record lists goods. Then the walk is a goods walk, and
    /// everything that goes with the goods counts as goods until it is in the stash.
    /// </summary>
    internal static bool Own(CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: activity);
        return activity.Cargo.IsEmpty || Is(activity: activity);
    }

    /// <summary>
    /// Ends the walk before the survivor decides, at night, during an alarm and with a hostile within its danger range:
    /// nobody makes room then. The record becomes Idle with an empty list (<see cref="CampWorkStop"/>). The same bundle
    /// comes back for every other survivor.
    /// </summary>
    internal static CampBundle Halted(CampPolicyContext context, RunSurvivor survivor)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        CampBundle bundle = context.Candidate;
        return Is(activity: bundle.Camp.People.ActivityOf(survivorId: survivor.Id))
                && (context.Night || bundle.Camp.Works.Alarm is not null
                        || RunCampSafety.Threatened(world: bundle.World, survivor: survivor))
                ? bundle.WithCamp(camp: bundle.Camp.WithPeople(people: CampWorkStop.End(state: bundle.Camp.People,
                        survivorId: survivor.Id, civilian: true)))
                : bundle;
    }

    /// <summary>
    /// Takes the own things off the list after the survivor has decided something else than to walk on: it eats, it
    /// fetches food, or the way to the stash is closed. <paramref name="before"/> is the bundle that it decided on.
    /// </summary>
    internal static CampBundle Settled(CampBundle before, CampBundle after, string survivorId)
    {
        ArgumentNullException.ThrowIfNull(argument: before);
        ArgumentNullException.ThrowIfNull(argument: after);
        CampActivity? next = after.Camp.People.ActivityOf(survivorId: survivorId);
        if (before.Camp.People.ActivityOf(survivorId: survivorId) is not { } walk || !Is(activity: walk)
                || next is null || Is(activity: next) || next.Cargo.IsEmpty)
        {
            return after;
        }

        ImmutableArray<long> goods = [.. next.Cargo.Where(predicate: id => !walk.Cargo.Contains(value: id))];
        return after.WithCamp(camp: after.Camp.WithPeople(people: after.Camp.People.WithActivity(
                activity: new CampActivity(survivorId: next.SurvivorId, kind: next.Kind, targetId: next.TargetId,
                        stage: next.Stage, reason: next.Reason, cargo: goods, decidedAt: next.DecidedAt))));
    }
}

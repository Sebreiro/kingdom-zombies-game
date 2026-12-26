using System;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The night shelter (specification 17.9, Night shelter). At night every survivor whose job is no guard job, and
/// whom no player controls, walks into the main building or a standing barracks and stays inside until dawn. With a
/// hostile near its door it stays inside by day too, until the hostile is gone. It decides on every step, also on a
/// step of no length, so that no duty of a job starts work at night.
/// <para>
/// It owns the Sheltering record: stage 0 is the walk to the building, stage 1 is the stay at it. It also writes
/// the walk to the stash with carried goods (a Hauling record at stage 1 with the stash as target) and the Idle
/// record of a survivor that waits because no building stands. It never writes
/// <see cref="RunSurvivor.InsideId"/>: <see cref="CampShelter.Settle"/> follows the record at the publication.
/// </para>
/// </summary>
internal static class ShelterDuty
{
    /// <summary>
    /// Is true when the survivor stays inside its building for this step: it is night, or a hostile threatens the
    /// place where it would come out (<see cref="RunCampSafety.Threatened"/>), its job is no guard job, its record is a
    /// Sheltering record at stage 1 and the survivor is inside the building that the record names. Then no override and
    /// no duty runs for it, so it ignores danger and hunger until it comes out. This is the one place that decides
    /// whether a survivor inside stays inside. A survivor whose record says "inside" while it is outside (its building
    /// fell, a player had it, no place was left) is not held: the duty decides again for it. While the alarm of the
    /// bell is active nobody stays inside: the bell duty gives the survivor its next record in the same step, and the
    /// inside rule puts it outside at the publication of that step. By day a lumberjack inside its sawmill is held
    /// until the evening, and later while a hostile is near (<see cref="SawDuty.Holds"/>).
    /// </summary>
    internal static bool Early(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        if (context.Candidate.Camp.Works.Alarm is not null)
        {
            return false;
        }

        return activity.Kind == CampActivityKind.Sheltering && activity.Stage == 1
                && survivor.InsideId is not null
                && StringComparer.Ordinal.Equals(x: survivor.InsideId, y: activity.TargetId)
                && RunCampSafety.IsCivilian(definitions: context.Interval.Definitions, role: survivor.Role)
                && (context.Night || RunCampSafety.Threatened(world: context.Candidate.World, survivor: survivor))
                || SawDuty.Holds(context: context, survivor: survivor, activity: activity);
    }

    /// <summary>
    /// Decides the night shelter of the survivor; null keeps its record for the duties after it. By day, and for a
    /// guard job, a Sheltering record becomes Idle and every other record gives null: this is the way out at dawn, or
    /// later when a hostile was near, and after a change to a guard job. At night, for every other job: a marked job
    /// change that still owes the stash goes first through the role duty (null), unless the stash has just refused the
    /// rest; carried goods are walked to the stash and put down there; all other running work ends; then the survivor
    /// walks to the building that <see cref="CampShelter.Choose"/> gives, with what the stash refused, and stays at it.
    /// When the way to the stash is closed (<see cref="StashClosed"/>), nobody waits outside for it: the survivor goes
    /// to the building with the goods or the gear and brings them to the stash at dawn. With no standing building it
    /// waits where it is. At night it gives null in the one case named above, so no duty of a job starts work.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        RunDefinitions definitions = context.Interval.Definitions;
        CampBundle bundle = context.Candidate;
        bool sheltering = activity.Kind == CampActivityKind.Sheltering;
        if (!context.Night || !RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role))
        {
            return sheltering ? Record(bundle: bundle, activity: activity, kind: CampActivityKind.Idle,
                    targetId: null, stage: 0, targetX: null, reach: 0) : null;
        }

        if (sheltering)
        {
            return Bed(bundle: bundle, definitions: definitions, survivor: survivor, activity: activity);
        }

        if (OwesFirst(context: context, survivor: survivor, activity: activity))
        {
            return null;
        }

        bundle = Ended(bundle: bundle, survivor: survivor);
        (bundle, CampActivity left) = RunCampPolicy.Deposit(candidate: bundle, definitions: definitions,
                activity: activity);
        return left.Cargo.IsEmpty || RunCampSupplies.AtStash(world: bundle.World, survivor: survivor)
                || StashClosed(context: context, survivor: survivor)
                ? Bed(bundle: bundle, definitions: definitions, survivor: survivor, activity: left)
                : Record(bundle: bundle, activity: left, kind: CampActivityKind.Hauling, targetId: RunWorld.StashId,
                        stage: 1, targetX: RunCampSupplies.StashX(world: bundle.World),
                        reach: RunCampSupplies.TripReach(world: bundle.World));
    }

    /// <summary>
    /// Is true at night for a survivor that shelters, is not at the stash and may not walk there now, because a
    /// hostile or a barrier is on the way. No trip to the stash starts or goes on then, for goods, gear, food or
    /// arrows: the walk would be refused on every step and the survivor would stand outside.
    /// </summary>
    internal static bool StashClosed(CampPolicyContext context, RunSurvivor survivor)
    {
        RunWorld world = context.Candidate.World;
        return context.Night
                && RunCampSafety.IsCivilian(definitions: context.Interval.Definitions, role: survivor.Role)
                && !RunCampSupplies.AtStash(world: world, survivor: survivor)
                && RunCampSafety.Permit(camp: context.Candidate.Camp, world: world,
                        fromX: RunCampSafety.ContactX(world: world, survivor: survivor),
                        toX: RunCampSupplies.StashX(world: world)) is not null;
    }

    /// <summary>
    /// Is true when the unchanged job change flow goes first: the survivor is marked and still owes the stash
    /// goods or old gear. It is false for a Depositing record at the stash: the role duty tried the deposit in the
    /// last action phase and the stash refused the rest, so the survivor goes to shelter with it and the role duty
    /// goes on at dawn. It is false too when the way to the stash is closed; the mark stays until dawn.
    /// </summary>
    private static bool OwesFirst(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        CampBundle bundle = context.Candidate;
        return RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id)
                && RoleDuty.Owes(inventory: bundle.Inventory, definitions: context.Interval.Definitions,
                        survivor: survivor, activity: activity)
                && !(activity.Kind == CampActivityKind.Depositing
                        && RunCampSupplies.AtStash(world: bundle.World, survivor: survivor))
                && !StashClosed(context: context, survivor: survivor);
    }

    /// <summary>
    /// Ends the running work of the survivor: the reservations are released and the order, the plant or the pile
    /// keeps its progress. The same bundle comes back when nothing ends.
    /// </summary>
    private static CampBundle Ended(CampBundle bundle, RunSurvivor survivor)
    {
        CampPeopleState people = CampWorkStop.End(state: bundle.Camp.People, survivorId: survivor.Id,
                civilian: true);
        return ReferenceEquals(objA: people, objB: bundle.Camp.People) ? bundle
                : bundle.WithCamp(camp: bundle.Camp.WithPeople(people: people));
    }

    /// <summary>
    /// Gives the Sheltering record for the building chosen at this step: stage 1 and no walk when the survivor
    /// stands in reach of it, else stage 0 and the walk to it, one unit inside its reach. With no standing building
    /// it gives an Idle record with the cargo and no walk.
    /// </summary>
    private static CampPolicyOutcome Bed(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor,
            CampActivity activity)
    {
        if (CampShelter.Choose(bundle: bundle, definitions: definitions, survivor: survivor) is not { } building)
        {
            return Record(bundle: bundle, activity: activity, kind: CampActivityKind.Idle, targetId: null, stage: 0,
                    targetX: null, reach: 0);
        }

        bool arrived = RunCampSites.InReach(world: bundle.World, definitions: definitions, survivor: survivor,
                structure: building);
        return Record(bundle: bundle, activity: activity, kind: CampActivityKind.Sheltering, targetId: building.Id,
                stage: arrived ? 1 : 0, targetX: arrived ? null : building.X,
                reach: RunCampSites.ReachSubunits(definitions: definitions, world: bundle.World,
                        structure: building) - RunWorld.SubunitsPerUnit);
    }

    private static CampPolicyOutcome Record(CampBundle bundle, CampActivity activity, CampActivityKind kind,
            string? targetId, int stage, long? targetX, long reach)
    {
        return new CampPolicyOutcome(candidate: bundle, activity: new CampActivity(
                survivorId: activity.SurvivorId, kind: kind, targetId: targetId, stage: stage, reason: null,
                cargo: activity.Cargo, decidedAt: activity.DecidedAt), targetX: targetX, reachSubunits: reach);
    }
}

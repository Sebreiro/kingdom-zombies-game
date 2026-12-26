using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// Finds what stops the lumberjacks of a sawmill or the master of a workshop, so that the panel can tell the player the
/// true cause. It reads the records of the people and decides nothing. A survivor on its way, at a meal or on an errand
/// is not stopped.
/// </summary>
internal static class WorksWait
{
    /// <summary>
    /// Gets the cause, or null when nothing stops the work or something else than its people does: at night, during an
    /// alarm, without a standing building, while the building works, and without a survivor with its job that no player
    /// controls. With more than one the cause counts only when it stops all of them. One that waits for its tool is
    /// left out, because the panel has its own line for the tool.
    /// </summary>
    internal static WorksWaiting? Of(RunPublication root, CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: structure);
        bool saws = structure.Kind == SiteKind.Sawmill;
        if (root.Camp.Clock.Night || root.Camp.Works.Alarm is not null || CampBuildingSites.Capacity(
                world: root.World, definitions: root.Definitions, structure: structure) is null
                || (saws ? CampSawmill.Working(root: root, structure: structure)
                        : BenchWork.Working(root: root, structure: structure)))
        {
            return null;
        }

        ImmutableArray<WorksWaiting?> causes = [.. root.Population.Ordinary().Where(predicate: survivor =>
                !root.Population.Leased(survivorId: survivor.Id)
                        && (saws ? SawDuty.Saws(definitions: root.Definitions, survivor: survivor)
                                : BenchWork.Crafts(definitions: root.Definitions, survivor: survivor))
                        && !Elsewhere(activity: root.Camp.People.ActivityOf(survivorId: survivor.Id),
                                structure: structure))
                .Select(selector: survivor => Cause(root: root, survivor: survivor, structure: structure))];
        return causes.Contains(item: null) ? null : causes.Min();
    }

    /// <summary>
    /// Is true for a survivor whose record names another building of its job, and for one that waits for its tool.
    /// </summary>
    private static bool Elsewhere(CampActivity? activity, CampStructure structure)
    {
        return activity?.Kind == CampActivityKind.WaitingForEquipment
                || activity?.Kind is CampActivityKind.Sawing or CampActivityKind.Crafting
                        && !StringComparer.Ordinal.Equals(x: activity.TargetId, y: structure.Id);
    }

    /// <summary>
    /// Gets what stops one survivor. One that may not walk to the building or to the stash stands Idle, so for an Idle
    /// one the very check of the walk is asked again. Only a hostile near the door keeps a sleeper inside by day and
    /// a lumberjack in the evening.
    /// </summary>
    private static WorksWaiting? Cause(RunPublication root, RunSurvivor survivor, CampStructure structure)
    {
        return root.Camp.People.ActivityOf(survivorId: survivor.Id) switch
        {
            { Kind: CampActivityKind.Sawing, Stage: SawDuty.NoRoomStage }
                    or { Kind: CampActivityKind.Crafting, Stage: CraftDuty.NoRoomStage } => WorksWaiting.Room,
            { Kind: CampActivityKind.Fleeing or CampActivityKind.Defending }
                    or { Kind: CampActivityKind.Retreating or CampActivityKind.Sheltering } => WorksWaiting.Danger,
            { Kind: CampActivityKind.Sawing } when Held(root: root, survivor: survivor, structure: structure) =>
                    WorksWaiting.Danger,
            null or { Kind: CampActivityKind.Idle } => Refused(root: root, survivor: survivor, toX: structure.X)
                    ?? Refused(root: root, survivor: survivor, toX: RunCampSupplies.StashX(world: root.World)),
            _ => null,
        };
    }

    /// <summary>
    /// Is true for a lumberjack inside the sawmill in the evening. The evening calls everyone out to carry the wood, so
    /// only a hostile near the door keeps one there (<see cref="SawDuty.Holds"/>).
    /// </summary>
    private static bool Held(RunPublication root, RunSurvivor survivor, CampStructure structure)
    {
        return StringComparer.Ordinal.Equals(x: survivor.InsideId, y: structure.Id)
                && RunCampClock.Evening(state: root.Camp.Clock, definitions: root.Definitions,
                        now: root.ElapsedMilliseconds);
    }

    private static WorksWaiting? Refused(RunPublication root, RunSurvivor survivor, long toX)
    {
        return RunCampSafety.Permit(camp: root.Camp, world: root.World, fromX: RunCampSafety.ContactX(
                world: root.World, survivor: survivor), toX: toX) switch
        {
            SiteWaiting.Danger => WorksWaiting.Danger,
            SiteWaiting.Route => WorksWaiting.Route,
            _ => null,
        };
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// Finds what stops the master of a workshop, so that the bench can tell the player the true cause. It reads the
/// records of the people and decides nothing. A master on its way, at a meal or on an errand is not stopped.
/// </summary>
internal static class BenchWait
{
    /// <summary>
    /// Gets the cause, or null when nothing stops the work or something else than the master does: at night, during an
    /// alarm, without a standing workshop, while the product gets work, and without a master that no player controls.
    /// With more than one master the cause counts only when it stops all of them.
    /// </summary>
    internal static BenchWaiting? Of(RunPublication root, CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: structure);
        if (root.Camp.Clock.Night || root.Camp.Works.Alarm is not null || CampBuildingSites.Capacity(
                world: root.World, definitions: root.Definitions, structure: structure) is null
                || BenchWork.Working(root: root, structure: structure))
        {
            return null;
        }

        ImmutableArray<BenchWaiting?> causes = [.. root.Population.Ordinary().Where(predicate: survivor =>
                !root.Population.Leased(survivorId: survivor.Id)
                        && BenchWork.Crafts(definitions: root.Definitions, survivor: survivor)
                        && !Elsewhere(root: root, survivor: survivor, structure: structure))
                .Select(selector: survivor => Cause(root: root, survivor: survivor, structure: structure))];
        return causes.Contains(item: null) ? null : causes.Min();
    }

    /// <summary>Is true for a master whose record names another workshop.</summary>
    private static bool Elsewhere(RunPublication root, RunSurvivor survivor, CampStructure structure)
    {
        return root.Camp.People.ActivityOf(survivorId: survivor.Id) is { Kind: CampActivityKind.Crafting } activity
                && !StringComparer.Ordinal.Equals(x: activity.TargetId, y: structure.Id);
    }

    /// <summary>
    /// Gets what stops one master. A master that may not walk to the bench or to the stash stands Idle, so for an Idle
    /// one the very check of the walk is asked again.
    /// </summary>
    private static BenchWaiting? Cause(RunPublication root, RunSurvivor survivor, CampStructure structure)
    {
        return root.Camp.People.ActivityOf(survivorId: survivor.Id) switch
        {
            { Kind: CampActivityKind.Crafting, Stage: CraftDuty.NoRoomStage } => BenchWaiting.Room,
            { Kind: CampActivityKind.Fleeing or CampActivityKind.Defending or CampActivityKind.Retreating }
                    => BenchWaiting.Danger,
            null or { Kind: CampActivityKind.Idle } => Refused(root: root, survivor: survivor, toX: structure.X)
                    ?? Refused(root: root, survivor: survivor, toX: RunCampSupplies.StashX(world: root.World)),
            _ => null,
        };
    }

    private static BenchWaiting? Refused(RunPublication root, RunSurvivor survivor, long toX)
    {
        return RunCampSafety.Permit(camp: root.Camp, world: root.World, fromX: RunCampSafety.ContactX(
                world: root.World, survivor: survivor), toX: toX) switch
        {
            SiteWaiting.Danger => BenchWaiting.Danger,
            SiteWaiting.Route => BenchWaiting.Route,
            _ => null,
        };
    }
}

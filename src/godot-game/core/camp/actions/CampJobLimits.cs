using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Actions;

/// <summary>
/// The limit of a job that belongs to a building. Such a job takes as many holders as the completed, living levels
/// of its building give workers, so nobody can take it while the building does not stand. A job without a building
/// has no limit here. The limit by places is not here. The type also counts the stash stock of the need of a job
/// and the workers of a building kind for its public row.
/// </summary>
internal static class CampJobLimits
{
    /// <summary>
    /// Answers JobFull when a job that belongs to a building has as many holders as its limit, or more, and Accepted
    /// otherwise. A job without a building is answered at once, before any walk over the survivors. The caller has
    /// already refused a survivor who holds the job, so the survivor of the request is never among the holders.
    /// </summary>
    internal static CampActionStatus Vacancy(RunPublication root, JobRole role)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: role);
        if (Building(role: role) is not { } kind)
        {
            return CampActionStatus.Accepted;
        }

        return Holders(root: root, role: role) >= Limit(root: root, kind: kind)
                ? CampActionStatus.JobFull : CampActionStatus.Accepted;
    }

    /// <summary>
    /// Counts the stash stock of the need of a job: the usable items in direct stash cells, a stack by its
    /// quantity. The need comes in groups (<see cref="RoleEssentials.Essentials"/>), and the answer is the
    /// smallest count over the groups. It is 0 for a job that needs no item.
    /// </summary>
    internal static int ToolStock(RunPublication root, JobRole role)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: role);
        int? stock = null;
        foreach (ImmutableArray<string> group in RoleEssentials.Essentials(definitions: root.Definitions,
                role: role.Id))
        {
            int count = 0;
            foreach (InventoryItem item in root.Inventory.Items)
            {
                if (item.Location is StashCell && RunCombatRefill.Usable(item: item)
                        && group.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal))
                {
                    count = checked(count + item.Quantity);
                }
            }

            stock = stock is { } least && least < count ? least : count;
        }

        return stock ?? 0;
    }

    /// <summary>
    /// Counts the survivors that hold a job of the building kind. The public row of a building shows this number, and
    /// it is the number that <see cref="Vacancy"/> compares with the limit: a survivor that a player controls counts.
    /// </summary>
    internal static int Workers(RunPublication root, SiteKind kind)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        int workers = 0;
        foreach (JobRole role in root.Definitions.Camp.Jobs.Roles)
        {
            if (Building(role: role) == kind)
            {
                workers = checked(workers + Holders(root: root, role: role));
            }
        }

        return workers;
    }

    /// <summary>
    /// The work word that ties a job to a building kind. The building of a job comes from its work list, never from
    /// a job ID.
    /// </summary>
    private static readonly ImmutableArray<(string work, SiteKind kind)> _buildings =
    [
        (JobWork.SawWood, SiteKind.Sawmill), (JobWork.Craft, SiteKind.Workshop),
    ];

    /// <summary>Gets the building kind of a job from its work list, or null for a job without a building.</summary>
    private static SiteKind? Building(JobRole role)
    {
        foreach ((string work, SiteKind kind) in _buildings)
        {
            if (role.Work.Contains(item: work, equalityComparer: StringComparer.Ordinal))
            {
                return kind;
            }
        }

        return null;
    }

    /// <summary>
    /// Sums the workers of the completed, living levels of every record of the building kind. It is 0 when the camp
    /// has no such record or no such building stands.
    /// </summary>
    private static int Limit(RunPublication root, SiteKind kind)
    {
        int limit = 0;
        foreach (CampStructure structure in root.Camp.Sites.Structures)
        {
            if (structure.Kind == kind && CampBuildingSites.Capacity(world: root.World,
                    definitions: root.Definitions, structure: structure) is { } capacity)
            {
                limit += capacity.Workers;
            }
        }

        return limit;
    }

    /// <summary>
    /// Counts the living survivors of the camp that hold the job. One that a player controls counts too.
    /// </summary>
    private static int Holders(RunPublication root, JobRole role)
    {
        int holders = 0;
        foreach (RunSurvivor survivor in root.Population.Survivors)
        {
            if (survivor.EligibleForControl && StringComparer.Ordinal.Equals(x: survivor.Role, y: role.Id))
            {
                holders++;
            }
        }

        return holders;
    }
}

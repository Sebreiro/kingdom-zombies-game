using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>Holds one nested duty per later owner plan; the camp policy calls every hook in DT-07 order.</summary>
internal static partial class RunCampDuty
{
    /// <summary>
    /// Unassigned paid-work dispatch (owner 07-22, spec R14, DT-07 <c>work</c>): every unleased, unmarked survivor
    /// in the initial role chooses, in 07-10's people slot, the best permitted paid task, walks to the accrual reach
    /// of its target and leaves progress to the sites and territory ticks. Ranks follow DT-07
    /// <c>unassignedPriority</c>: paid main repair, paid outer-wall repair (the border wall of its side), other paid
    /// repair, paid construction and upgrade (rebuild included), then paid clearing; corpse hauling is 07-19's later
    /// hook and fireside idle is the return home. Within a rank the nearest task wins, then the ordinal target ID.
    /// A task holds at most the configured maximum workers; an incumbent counts only holders with a smaller ordinal
    /// ID, so it keeps its claim against a newcomer. Reaches: 3 u walls and towers, 4 u main
    /// (<see cref="RunCampSites.ReachSubunits"/>), the 6 u DT-09 clearing extent
    /// (<see cref="RunCampTerritory.ReachSubunits"/>). The duty never builds or edits an order, structure, clearing,
    /// Defense row, payment or camp event, and nothing here publishes.
    /// </summary>
    internal static class Build
    {
        /// <summary>
        /// Decides the survivor's paid work; null keeps its current activity. Only Idle, Returning, Hauling,
        /// Building, Repairing and Clearing records of unmarked workers are decided: the best permitted task with a
        /// free claim gives its work record (Stage 1 within reach), otherwise the fireside return.
        /// </summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            RunCamp.Bundle bundle = context.Candidate;
            RunDefinitions definitions = context.Interval.Definitions;
            if (!Worker(definitions: definitions, survivor: survivor)
                    || RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id)
                    || !Owned(kind: activity.Kind))
            {
                return null;
            }

            decimal x = RunCampSafety.ContactX(world: bundle.World, survivor: survivor);
            PaidWork? choice = Choose(candidate: bundle, definitions: definitions, survivor: survivor, x: x);
            if (choice is null)
            {
                return activity.Kind is RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.Hauling ? null
                        : Home(candidate: bundle, survivor: survivor, activity: activity, x: x);
            }

            int stage = Math.Abs(value: choice.X - x) <= choice.ReachSubunits ? 1 : 0;
            var next = new RunCampPeople.Activity(survivorId: survivor.Id, kind: choice.Kind,
                    targetId: choice.TargetId, stage: stage, reason: null, cargo: activity.Cargo,
                    decidedAt: activity.DecidedAt);
            return new RunCampPolicy.Outcome(candidate: bundle, activity: next, targetX: choice.X,
                    reachSubunits: choice.ReachSubunits);
        }

        /// <summary>
        /// Fireside idle for Idle records (DT-07 fireside-idle, the last unassigned priority; creator decision D-25):
        /// the policy calls it after 07-19's Haul hook, so corpse hauling still comes first. An Idle unassigned worker
        /// with no pending job change that stands outside the stash reach becomes Returning toward the stash anchor
        /// through <see cref="Home"/>, the same fireside return that ended work uses; inside the reach it returns
        /// null and the record stays as it is. Every other record, role or pending change returns null. Night,
        /// danger and portal rules stay with 07-10's overrides and <see cref="RunCampPolicy.Walk"/>.
        /// </summary>
        internal static RunCampPolicy.Outcome? Fireside(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            RunCamp.Bundle bundle = context.Candidate;
            return activity.Kind != RunCampPeople.ActivityKind.Idle
                    || !Worker(definitions: context.Interval.Definitions, survivor: survivor)
                    || RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id)
                    ? null : Home(candidate: bundle, survivor: survivor, activity: activity,
                            x: RunCampSafety.ContactX(world: bundle.World, survivor: survivor));
        }

        /// <summary>
        /// Clears stale work records in the post-tick action phase on an authored territory: an unleased survivor that
        /// holds a Building, Repairing or Clearing record but is no longer in the initial role (a paid job change)
        /// becomes Idle with its cargo kept and its camp intent removed, so its new role's duty decides it next. A
        /// leased survivor keeps its record for resumption. The same instances come back when nothing changes.
        /// </summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: root);
            ArgumentNullException.ThrowIfNull(argument: interval);
            RunCamp.Bundle bundle = RunCampPolicy.Of(root: root);
            if (!RunCampTerritory.Authored(state: root.Camp.Territory))
            {
                return bundle;
            }

            RunCampPeople.State people = root.Camp.People;
            foreach (RunPopulation.Survivor survivor in root.Population.Ordinary())
            {
                if (root.Population.Leased(survivorId: survivor.Id)
                        || Worker(definitions: root.Definitions, survivor: survivor)
                        || people.ActivityOf(survivorId: survivor.Id) is not { } stale || !Work(kind: stale.Kind))
                {
                    continue;
                }

                people = people.WithActivity(activity: Rest(activity: stale, kind: RunCampPeople.ActivityKind.Idle))
                        .WithIntent(survivorId: survivor.Id, direction: 0);
            }

            return ReferenceEquals(objA: people, objB: root.Camp.People) ? bundle
                    : bundle.WithCamp(camp: root.Camp.WithPeople(people: people));
        }

        /// <summary>Is true when the survivor holds the initial role, the role the accrual counts (AC-23).</summary>
        internal static bool Worker(RunDefinitions definitions, RunPopulation.Survivor survivor)
        {
            ArgumentNullException.ThrowIfNull(argument: definitions);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            return StringComparer.Ordinal.Equals(x: survivor.Role, y: definitions.InitialRole);
        }

        /// <summary>
        /// Lists every paid task in rank, then ordinal ID order: a living structure's Construction, Upgrade or Rebuild
        /// order with a work total gives a Building task and a living, completed structure's Repair order a Repairing
        /// task, both at the structure within <see cref="RunCampSites.ReachSubunits"/>; an uncleared clearing's
        /// Clearing order with a work total gives a Clearing task within the DT-09 extent
        /// (<see cref="RunCampTerritory.ReachSubunits"/>). Ranks come from DT-07 <c>unassignedPriority</c>.
        /// </summary>
        internal static ImmutableArray<PaidWork> Tasks(RunCamp.Bundle candidate, RunDefinitions definitions)
        {
            ArgumentNullException.ThrowIfNull(argument: candidate);
            ArgumentNullException.ThrowIfNull(argument: definitions);
            return [.. candidate.Camp.Sites.Structures
                    .Select(selector: structure => StructureWork(candidate: candidate, definitions: definitions,
                            structure: structure))
                    .Concat(second: candidate.Camp.Territory.Clearings.Select(selector: clearing =>
                            ClearingWork(definitions: definitions, clearing: clearing)))
                    .OfType<PaidWork>()
                    .OrderBy(keySelector: work => work.Rank)
                    .ThenBy(keySelector: work => work.TargetId, comparer: StringComparer.Ordinal)];
        }

        /// <summary>
        /// Gets the index of the entry in DT-07 <c>unassignedPriority</c> (ordinal); an absent entry is invalid
        /// content (<c>RUN_CAMP_WORK</c>), unreachable after 07-02's exact validation.
        /// </summary>
        internal static int Rank(RunDefinitions definitions, string entry)
        {
            ArgumentNullException.ThrowIfNull(argument: definitions);
            int rank = definitions.Camp.Jobs.Work.UnassignedPriority.IndexOf(item: entry,
                    equalityComparer: StringComparer.Ordinal);
            return rank >= 0 ? rank : throw new InvalidDataException(message: "RUN_CAMP_WORK");
        }

        /// <summary>
        /// Counts the claims that bind the survivor on the task: unleased workers holding an uninterrupted record of
        /// the task's kind on its target. An incumbent, whose own record already holds the claim, counts only holders
        /// with an ordinally smaller ID, so workers keep their slots and an over-subscribed task keeps the lowest IDs.
        /// </summary>
        internal static int Claims(RunCamp.Bundle candidate, RunDefinitions definitions, PaidWork work,
                RunPopulation.Survivor survivor)
        {
            ArgumentNullException.ThrowIfNull(argument: candidate);
            ArgumentNullException.ThrowIfNull(argument: work);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            RunCampPeople.State people = candidate.Camp.People;
            bool incumbent = Holds(activity: people.ActivityOf(survivorId: survivor.Id), work: work);
            return candidate.Population.Ordinary().Count(predicate: other =>
                    !StringComparer.Ordinal.Equals(x: other.Id, y: survivor.Id)
                            && (!incumbent || string.CompareOrdinal(strA: other.Id, strB: survivor.Id) < 0)
                            && Worker(definitions: definitions, survivor: other)
                            && !candidate.Population.Leased(survivorId: other.Id)
                            && Holds(activity: people.ActivityOf(survivorId: other.Id), work: work));
        }

        /// <summary>
        /// Gets why a public site row's paid order waits (D-18): null without an order, when destroyed or with a
        /// counted worker; otherwise the safety refusal of the route from the main building (Night, Route or Danger),
        /// otherwise Worker. It is the single site waiting rule for structure and clearing rows, reads only public
        /// facts and is never stored.
        /// </summary>
        internal static RunCampSites.Waiting? Waiting(FoundationSession.RunPublication root, RunCampSites.Row row)
        {
            ArgumentNullException.ThrowIfNull(argument: root);
            ArgumentNullException.ThrowIfNull(argument: row);
            if (row.Order is null || row.State == RunCampSites.SiteState.Destroyed || row.Workers > 0)
            {
                return null;
            }

            return RunCampSafety.Permit(camp: root.Camp, world: root.World, fromX: root.World.MainBuilding.X,
                    toX: row.X) ?? RunCampSites.Waiting.Worker;
        }

        private static bool Owned(RunCampPeople.ActivityKind kind)
        {
            return kind is RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.Returning
                    or RunCampPeople.ActivityKind.Hauling || Work(kind: kind);
        }

        private static bool Work(RunCampPeople.ActivityKind kind)
        {
            return kind is RunCampPeople.ActivityKind.Building or RunCampPeople.ActivityKind.Repairing
                    or RunCampPeople.ActivityKind.Clearing;
        }

        private static PaidWork? Choose(RunCamp.Bundle candidate, RunDefinitions definitions,
                RunPopulation.Survivor survivor, decimal x)
        {
            int maximum = definitions.Camp.Jobs.Work.MaximumWorkers;
            return Tasks(candidate: candidate, definitions: definitions)
                    .Where(predicate: work => RunCampSafety.Permit(camp: candidate.Camp, world: candidate.World,
                            fromX: x, toX: work.X) is null && Claims(candidate: candidate, definitions: definitions,
                                    work: work, survivor: survivor) < maximum)
                    .OrderBy(keySelector: work => work.Rank)
                    .ThenBy(keySelector: work => Math.Abs(value: work.X - x))
                    .ThenBy(keySelector: work => work.TargetId, comparer: StringComparer.Ordinal)
                    .FirstOrDefault();
        }

        private static PaidWork? StructureWork(RunCamp.Bundle candidate, RunDefinitions definitions,
                RunCampSites.Structure structure)
        {
            RunWorld world = candidate.World;
            if (structure.Order is not { } order
                    || RunCampSites.DefenseOf(world: world, id: structure.Id) is not { Living: true } defense)
            {
                return null;
            }

            bool repair = order.Kind == RunCampSites.OrderKind.Repair;
            bool build = order.WorkTotal is not null && order.Kind is RunCampSites.OrderKind.Construction
                    or RunCampSites.OrderKind.Upgrade or RunCampSites.OrderKind.Rebuild;
            if (!(repair && defense.Completed) && !build)
            {
                return null;
            }

            return new PaidWork(targetId: structure.Id,
                    kind: repair ? RunCampPeople.ActivityKind.Repairing : RunCampPeople.ActivityKind.Building,
                    x: structure.X, reachSubunits: RunCampSites.ReachSubunits(definitions: definitions, world: world,
                            structure: structure),
                    rank: Rank(definitions: definitions, entry: Category(candidate: candidate, structure: structure,
                            defense: defense)));
        }

        private static PaidWork? ClearingWork(RunDefinitions definitions, RunCampTerritory.Clearing clearing)
        {
            if (clearing is not { Cleared: false, Order: { WorkTotal: not null } order }
                    || order.Kind != RunCampSites.OrderKind.Clearing
                    || RunCampTerritory.Definition(definitions: definitions, id: clearing.Id) is not { } site)
            {
                return null;
            }

            return new PaidWork(targetId: clearing.Id, kind: RunCampPeople.ActivityKind.Clearing, x: clearing.X,
                    reachSubunits: RunCampTerritory.ReachSubunits(site: site),
                    rank: Rank(definitions: definitions, entry: "paid-clearing"));
        }

        /// <summary>
        /// Maps a structure order onto its DT-07 entry: main repair; outer-wall repair for a completed, living wall
        /// whose contact is the camp border on its side (the single border authority, so a lost outer wall promotes
        /// the next inner wall); every other repair; construction, upgrade and rebuild.
        /// </summary>
        private static string Category(RunCamp.Bundle candidate, RunCampSites.Structure structure,
                RunWorld.Defense defense)
        {
            if (structure.Order?.Kind != RunCampSites.OrderKind.Repair)
            {
                return "paid-construction-upgrade";
            }

            if (structure.Kind == RunCampSites.SiteKind.Main)
            {
                return "paid-main-repair";
            }

            RunWorld world = candidate.World;
            (long left, long right) = world.CampBorders;
            long x = defense.Contact.X;
            bool border = x < world.MainBuilding.X ? x == left : x > world.MainBuilding.X && x == right;
            return structure.Kind == RunCampSites.SiteKind.Wall && defense is { Completed: true, Living: true }
                    && border ? "paid-outer-wall-repair" : "other-paid-repair";
        }

        /// <summary>
        /// The fireside return (DT-07 fireside-idle): within the stash reach an Idle record is left alone and a work or
        /// Returning record becomes Idle; a Returning record already heading home keeps walking; anything else becomes
        /// Returning toward the stash anchor. Decide yields Idle and Hauling records to 07-19's Haul hook before this
        /// runs, and <see cref="Fireside"/> brings Idle records here after it (D-25).
        /// </summary>
        private static RunCampPolicy.Outcome? Home(RunCamp.Bundle candidate, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity, decimal x)
        {
            RunWorld world = candidate.World;
            if (RunCampSupplies.AtStash(world: world, survivor: survivor))
            {
                return activity.Kind == RunCampPeople.ActivityKind.Idle ? null : new RunCampPolicy.Outcome(
                        candidate: candidate,
                        activity: Rest(activity: activity, kind: RunCampPeople.ActivityKind.Idle), targetX: null,
                        reachSubunits: 0);
            }

            long stash = RunCampSupplies.StashX(world: world);
            if (activity.Kind == RunCampPeople.ActivityKind.Returning
                    && (candidate.Camp.IntentFor(survivorId: survivor.Id)?.Direction ?? 0) == Math.Sign(
                            value: stash - x))
            {
                return null;
            }

            return new RunCampPolicy.Outcome(candidate: candidate,
                    activity: Rest(activity: activity, kind: RunCampPeople.ActivityKind.Returning), targetX: stash,
                    reachSubunits: 0);
        }

        private static RunCampPeople.Activity Rest(RunCampPeople.Activity activity, RunCampPeople.ActivityKind kind)
        {
            return new RunCampPeople.Activity(survivorId: activity.SurvivorId, kind: kind, targetId: null, stage: 0,
                    reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
        }

        private static bool Holds(RunCampPeople.Activity? activity, PaidWork work)
        {
            return activity is not null && activity.Kind == work.Kind && activity.Reason is null
                    && StringComparer.Ordinal.Equals(x: activity.TargetId, y: work.TargetId);
        }

        /// <summary>One paid task a worker can claim: target, work kind, ground x, accrual reach and rank.</summary>
        internal sealed record PaidWork
        {
            /// <summary>Creates a paid task.</summary>
            internal PaidWork(string targetId, RunCampPeople.ActivityKind kind, long x, long reachSubunits, int rank)
            {
                TargetId = targetId;
                Kind = kind;
                X = x;
                ReachSubunits = reachSubunits;
                Rank = rank;
            }

            /// <summary>Gets the structure or clearing ID.</summary>
            internal string TargetId { get; }

            /// <summary>Gets the work record kind (Building, Repairing or Clearing).</summary>
            internal RunCampPeople.ActivityKind Kind { get; }

            /// <summary>Gets the target's ground x in world subunits.</summary>
            internal long X { get; }

            /// <summary>Gets the inclusive accrual reach in subunits.</summary>
            internal long ReachSubunits { get; }

            /// <summary>Gets the DT-07 unassigned-priority index; lower ranks first.</summary>
            internal int Rank { get; }
        }
    }
}

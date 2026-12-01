using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Role duties (owner 07-14, NPC-03): after a paid job change the survivor brings its collected cargo and its
    /// obsolete role gear to the stash before any new duty (DT-07 <c>assignment.beforeDuties</c>, AC-15), while
    /// personal equipment and applicable reserves stay with it (<c>assignment.preserve</c>). Decisions are made in
    /// the people slot and effects run in the post-tick action phase (07-10 contract); nothing here publishes.
    /// </summary>
    internal static class Roles
    {
        /// <summary>
        /// Decides the survivor's role duty; null keeps its current activity. A pending job change that still owes
        /// the stash gives Depositing within stash reach or Returning toward the stash anchor through ordinary
        /// movement; both carry TargetId null.
        /// </summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            RunCamp.Bundle bundle = context.Candidate;
            RunDefinitions definitions = context.Interval.Definitions;
            if (RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id)
                    && Owes(inventory: bundle.Inventory, definitions: definitions, survivor: survivor,
                            activity: activity))
            {
                return CargoFirst(bundle: bundle, survivor: survivor, activity: activity);
            }

            return null;
        }

        /// <summary>
        /// Applies the role effects in the post-tick action phase: every unleased ordinary survivor with a pending
        /// job change that is Depositing within stash reach deposits its cargo through
        /// <see cref="RunCampPolicy.Deposit"/> and then its obsolete role gear through <see cref="RunStash.Deposit"/>,
        /// both in ascending item ID; a change that owes nothing more is cleared. The same instances come back when
        /// nothing changes.
        /// </summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            RunCamp.Bundle bundle = RunCampPolicy.Of(root: root);
            foreach (RunPopulation.Survivor survivor in root.Population.Ordinary())
            {
                if (!Leased(population: root.Population, survivorId: survivor.Id)
                        && RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id))
                {
                    bundle = Settle(bundle: bundle, definitions: root.Definitions, survivor: survivor);
                }
            }

            return ReferenceEquals(objA: bundle.Inventory, objB: root.Inventory) ? bundle
                    : bundle.WithInventory(inventory: RunQuickReferences.Invalidate(inventory: bundle.Inventory,
                            definitions: root.Definitions));
        }

        /// <summary>
        /// Lists, in ascending ID order, the items the survivor carries whose definition is some configured role's
        /// required item but not one of its current role's, excluding its listed cargo. Everything else it carries
        /// is personal equipment or an applicable reserve and never moves (DT-07 <c>assignment.preserve</c>).
        /// </summary>
        internal static ImmutableArray<long> Obsolete(RunInventory inventory, RunDefinitions definitions,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            RunCampDefinitions.JobSettings jobs = definitions.Camp.Jobs;
            var gear = jobs.Roles.SelectMany(selector: role => role.RequiredItems)
                    .ToHashSet(comparer: StringComparer.Ordinal);
            ImmutableArray<string> kept = jobs.TryGetRole(id: survivor.Role, role: out RunCampDefinitions.Role? own)
                    ? own.RequiredItems : [];
            return [.. inventory.CarriedBy(survivorId: survivor.Id)
                    .Where(predicate: item => gear.Contains(item: item.DefinitionId)
                            && !kept.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal)
                            && !activity.Cargo.Contains(item: item.Id))
                    .Select(selector: item => item.Id).Order()];
        }

        /// <summary>Is true when the survivor still carries a listed cargo item or any obsolete role gear.</summary>
        internal static bool Owes(RunInventory inventory, RunDefinitions definitions, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            return activity.Cargo.Any(predicate: id => inventory.PathTo(itemId: id)?.IsCarriedBy(
                    survivorId: survivor.Id) == true) || !Obsolete(inventory: inventory, definitions: definitions,
                            survivor: survivor, activity: activity).IsEmpty;
        }

        /// <summary>Is true when the survivor's contact reaches the stash anchor (the research A6 rule).</summary>
        internal static bool AtStash(RunWorld world, RunPopulation.Survivor survivor)
        {
            return world.Reachable(actor: world.ActorContact(survivor: survivor), kind: RunWorld.Access.Stash,
                    id: RunWorld.StashId);
        }

        private static RunCampPolicy.Outcome CargoFirst(RunCamp.Bundle bundle, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            bool here = AtStash(world: bundle.World, survivor: survivor);
            var next = new RunCampPeople.Activity(survivorId: survivor.Id,
                    kind: here ? RunCampPeople.ActivityKind.Depositing : RunCampPeople.ActivityKind.Returning,
                    targetId: null, stage: 0, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
            RunCamp.Bundle candidate = Claimed(kind: activity.Kind) ? bundle
                    : WithPeople(bundle: bundle, people: bundle.Camp.People.Release(survivorId: survivor.Id));
            return new RunCampPolicy.Outcome(candidate: candidate, activity: next,
                    targetX: here ? null : StashX(world: bundle.World), reachSubunits: 0);
        }

        private static RunCamp.Bundle Settle(RunCamp.Bundle bundle, RunDefinitions definitions,
                RunPopulation.Survivor survivor)
        {
            RunCampPeople.Activity? recorded = bundle.Camp.People.ActivityOf(survivorId: survivor.Id);
            RunCampPeople.Activity activity = recorded ?? Idle(survivorId: survivor.Id);
            if (activity.Kind == RunCampPeople.ActivityKind.Depositing
                    && AtStash(world: bundle.World, survivor: survivor))
            {
                (bundle, activity) = RunCampPolicy.Deposit(candidate: bundle, definitions: definitions,
                        activity: activity);
                bundle = DepositGear(bundle: bundle, definitions: definitions, survivor: survivor,
                        activity: activity);
            }

            RunCampPeople.State people = bundle.Camp.People;
            if (!Owes(inventory: bundle.Inventory, definitions: definitions, survivor: survivor, activity: activity))
            {
                people = RunCampPeople.WithoutJobChange(state: people, survivorId: survivor.Id);
                if (activity.Kind is RunCampPeople.ActivityKind.Returning or RunCampPeople.ActivityKind.Depositing)
                {
                    activity = Idle(survivorId: survivor.Id);
                    people = people.WithIntent(survivorId: survivor.Id, direction: 0);
                }
            }

            if (recorded is not null)
            {
                people = people.WithActivity(activity: activity);
            }

            return WithPeople(bundle: bundle, people: people);
        }

        private static RunCamp.Bundle DepositGear(RunCamp.Bundle bundle, RunDefinitions definitions,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            RunInventory inventory = bundle.Inventory;
            foreach (long id in Obsolete(inventory: inventory, definitions: definitions, survivor: survivor,
                    activity: activity))
            {
                if (inventory.PathTo(itemId: id) is { } path
                        && RunStash.Deposit(inventory: inventory, definitions: definitions, expected: path)
                                is { } deposited)
                {
                    inventory = deposited;
                }
            }

            return ReferenceEquals(objA: inventory, objB: bundle.Inventory) ? bundle
                    : bundle.WithInventory(inventory: inventory);
        }

        private static long StashX(RunWorld world)
        {
            return world.Anchors.FirstOrDefault(predicate: anchor => anchor.Kind == RunWorld.Access.Stash
                    && StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)).Contact.X;
        }

        private static bool Claimed(RunCampPeople.ActivityKind kind)
        {
            return kind is RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.Returning
                    or RunCampPeople.ActivityKind.Depositing or RunCampPeople.ActivityKind.WaitingForEquipment
                    or RunCampPeople.ActivityKind.Guarding;
        }

        private static RunCampPeople.Activity Idle(string survivorId)
        {
            return new RunCampPeople.Activity(survivorId: survivorId, kind: RunCampPeople.ActivityKind.Idle,
                    targetId: null, stage: 0, reason: null, cargo: [], decidedAt: null);
        }

        private static RunCamp.Bundle WithPeople(RunCamp.Bundle bundle, RunCampPeople.State people)
        {
            RunCamp camp = bundle.Camp.WithPeople(people: people);
            return ReferenceEquals(objA: camp, objB: bundle.Camp) ? bundle : bundle.WithCamp(camp: camp);
        }

        private static bool Leased(RunPopulation population, string survivorId)
        {
            return population.Leases.Any(predicate: lease => StringComparer.Ordinal.Equals(x: lease.SurvivorId,
                    y: survivorId));
        }
    }
}

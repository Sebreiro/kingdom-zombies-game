using System;
using System.Collections.Generic;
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
        /// movement. Outside a pending change Roles claims only Idle, WaitingForEquipment and Guarding records:
        /// missing essentials the stash cannot supply give WaitingForEquipment, and when the stash can supply them
        /// Roles yields to 07-15's Equipment hook. Every activity it writes carries TargetId null.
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

            if (activity.Kind is not (RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.WaitingForEquipment
                    or RunCampPeople.ActivityKind.Guarding))
            {
                return null;
            }

            ImmutableArray<ImmutableArray<string>> missing = Missing(inventory: bundle.Inventory,
                    definitions: definitions, survivor: survivor);
            bool civilian = RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role);
            if (!missing.IsEmpty)
            {
                if (!Supplies(inventory: bundle.Inventory, missing: missing))
                {
                    return Waiting(bundle: bundle, survivor: survivor, activity: activity);
                }
            }
            else if (!civilian)
            {
                return Guard(bundle: bundle, survivor: survivor, activity: activity);
            }

            return activity.Kind == RunCampPeople.ActivityKind.WaitingForEquipment
                    || civilian && activity.Kind == RunCampPeople.ActivityKind.Guarding
                    ? Become(bundle: bundle, activity: activity, kind: RunCampPeople.ActivityKind.Idle) : null;
        }

        /// <summary>
        /// Finds a guard's post: the nearest completed living camp wall (a <see cref="RunWorld.Defense"/> with IsWall,
        /// Completed and Living, the Borders predicate, whose ID names a <see cref="RunCampSites.SiteKind.Wall"/>
        /// site), ties broken by ordinal ID, with its spot moved toward the main building by at most the local
        /// reach so that the guard stands inside it; with no such wall, the main refuge (Id null, MainBuilding.X).
        /// </summary>
        internal static Post GuardPost(RunCampSites.State sites, RunWorld world, decimal x)
        {
            var walls = sites.Structures.Where(predicate: site => site.Kind == RunCampSites.SiteKind.Wall)
                    .Select(selector: site => site.Id).ToHashSet(comparer: StringComparer.Ordinal);
            RunWorld.Defense? wall = world.Defenses
                    .Where(predicate: defense => Guardable(defense: defense, walls: walls))
                    .OrderBy(keySelector: defense => Math.Abs(value: defense.Contact.X - x))
                    .ThenBy(keySelector: defense => defense.Id, comparer: StringComparer.Ordinal)
                    .Cast<RunWorld.Defense?>().FirstOrDefault();
            long main = world.MainBuilding.X;
            if (wall is not { } found)
            {
                return new Post(id: null, x: main);
            }

            long inward = Math.Min(val1: world.Settings.LocalUnits * RunWorld.SubunitsPerUnit,
                    val2: Math.Abs(value: found.Contact.X - main));
            return new Post(id: found.Id, x: found.Contact.X + Math.Sign(value: main - found.Contact.X) * inward);
        }

        /// <summary>
        /// Gets the reach a warrior closes to: null when a hand holds a usable bow (a combat weapon without reach,
        /// which shoots from where it stands), otherwise the largest reach of the usable melee weapons in its hands,
        /// otherwise the fists' reach; reach values are already subunits.
        /// </summary>
        internal static decimal? StrikeReach(RunInventory inventory, RunDefinitions definitions,
                RunPopulation.Survivor survivor)
        {
            RunCombatDefinitions.Attack[] held = [.. _hands
                    .Select(selector: slot => inventory.Equipped(survivorId: survivor.Id, slot: slot))
                    .OfType<RunInventory.Item>().Where(predicate: Usable)
                    .Select(selector: item => definitions.Combat.Weapons.GetValueOrDefault(key: item.DefinitionId))
                    .OfType<RunCombatDefinitions.Attack>()];
            if (held.Any(predicate: attack => attack.Reach is null))
            {
                return null;
            }

            return held.Length == 0 ? definitions.Combat.Fists.Reach : held.Max(selector: attack => attack.Reach);
        }

        /// <summary>
        /// Derives the role's essential groups from its DT-07 required items in authored order: every required
        /// melee weapon (a combat weapon with a reach) joins one melee group, every required bow (a combat weapon
        /// without a reach) one ranged group, and every other item forms its own group; an unknown role has none.
        /// </summary>
        internal static ImmutableArray<ImmutableArray<string>> Essentials(RunDefinitions definitions, string role)
        {
            if (!definitions.Camp.Jobs.TryGetRole(id: role, role: out RunCampDefinitions.Role? found))
            {
                return [];
            }

            var groups = new List<List<string>>();
            List<string>? melee = null;
            List<string>? ranged = null;
            foreach (string id in found.RequiredItems)
            {
                if (!definitions.Combat.Weapons.TryGetValue(key: id, value: out RunCombatDefinitions.Attack? attack))
                {
                    groups.Add(item: [id]);
                    continue;
                }

                List<string> group = attack.Reach is null ? ranged ??= Open(groups: groups) : melee ??= Open(
                        groups: groups);
                group.Add(item: id);
            }

            return [.. groups.Select(selector: group => group.ToImmutableArray())];
        }

        /// <summary>
        /// Lists the survivor's essential groups for which it carries no usable item (quantity at least 1 and a
        /// null or positive condition), wherever the item sits on it; moving one into a hand is 07-15's decision.
        /// </summary>
        internal static ImmutableArray<ImmutableArray<string>> Missing(RunInventory inventory,
                RunDefinitions definitions, RunPopulation.Survivor survivor)
        {
            ImmutableArray<ImmutableArray<string>> essentials = Essentials(definitions: definitions,
                    role: survivor.Role);
            if (essentials.IsEmpty)
            {
                return [];
            }

            ImmutableArray<RunInventory.Item> carried = inventory.CarriedBy(survivorId: survivor.Id);
            return [.. essentials.Where(predicate: group => !carried.Any(predicate: item => Usable(item: item)
                    && group.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal)))];
        }

        /// <summary>
        /// Is true when every missing group has a usable item in a direct stash cell (07-05's stash-stock rule), so
        /// 07-15's Equipment hook can acquire it; Roles then yields the decision.
        /// </summary>
        internal static bool Supplies(RunInventory inventory, ImmutableArray<ImmutableArray<string>> missing)
        {
            return missing.All(predicate: group => inventory.Items.Any(predicate: item =>
                    item.Location is RunInventory.StashCell && Usable(item: item)
                            && group.Contains(item: item.DefinitionId, equalityComparer: StringComparer.Ordinal)));
        }

        /// <summary>
        /// Applies the role effects in the post-tick action phase: every unleased ordinary survivor with a pending
        /// job change that is Depositing within stash reach deposits its cargo through
        /// <see cref="RunCampPolicy.Deposit"/> and then its obsolete role gear through <see cref="RunStash.Deposit"/>,
        /// both in ascending item ID; a change that owes nothing more is cleared. Then every unleased Defending
        /// warrior gets its approach intent toward the nearest local hostile. The same instances come back when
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

            foreach (RunPopulation.Survivor survivor in bundle.Population.Ordinary())
            {
                if (!Leased(population: bundle.Population, survivorId: survivor.Id)
                        && !RunCampSafety.IsCivilian(definitions: root.Definitions, role: survivor.Role)
                        && bundle.Camp.People.ActivityOf(survivorId: survivor.Id)?.Kind
                                == RunCampPeople.ActivityKind.Defending)
                {
                    bundle = Engage(bundle: bundle, definitions: root.Definitions, survivor: survivor);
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

        private static readonly ImmutableArray<string> _hands = ["left-hand", "right-hand"];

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

        /// <summary>
        /// Keeps the assigned role (DT-07 <c>retainAssignedRole</c>) and waits at the main building with TargetId null
        /// while essentials are missing and the stash cannot supply them; no substitute is created
        /// (<c>createMissingGear</c> false, <c>missingEquipment</c>, AC-15).
        /// </summary>
        private static RunCampPolicy.Outcome Waiting(RunCamp.Bundle bundle, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            bool here = AtStash(world: bundle.World, survivor: survivor);
            var next = new RunCampPeople.Activity(survivorId: survivor.Id,
                    kind: RunCampPeople.ActivityKind.WaitingForEquipment, targetId: null, stage: 0, reason: null,
                    cargo: activity.Cargo, decidedAt: activity.DecidedAt);
            return new RunCampPolicy.Outcome(candidate: bundle, activity: next,
                    targetX: here ? null : StashX(world: bundle.World), reachSubunits: 0);
        }

        /// <summary>
        /// Sends a warrior with its essentials to its post (AC-16): Guarding with TargetId the wall site ID or null
        /// for the refuge, walking there through ordinary movement within the local reach. Apply never Permit-gates
        /// Guarding, so walls are followed day and night; at its post with no intent the warrior is left free for
        /// later hooks (DT-07 <c>warriorPriority</c>).
        /// </summary>
        private static RunCampPolicy.Outcome? Guard(RunCamp.Bundle bundle, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            decimal x = RunCampSafety.ContactX(world: bundle.World, survivor: survivor);
            Post post = GuardPost(sites: bundle.Camp.Sites, world: bundle.World, x: x);
            long reach = bundle.World.Settings.LocalUnits * RunWorld.SubunitsPerUnit;
            if (activity.Kind == RunCampPeople.ActivityKind.Guarding
                    && StringComparer.Ordinal.Equals(x: activity.TargetId, y: post.Id)
                    && Math.Abs(value: x - post.X) <= reach && bundle.Camp.IntentFor(survivorId: survivor.Id) is null)
            {
                return null;
            }

            var next = new RunCampPeople.Activity(survivorId: survivor.Id, kind: RunCampPeople.ActivityKind.Guarding,
                    targetId: post.Id, stage: 0, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
            return new RunCampPolicy.Outcome(candidate: bundle, activity: next, targetX: post.X,
                    reachSubunits: reach);
        }

        /// <summary>
        /// Writes each unleased Defending warrior's approach after 07-10's strike loop: toward the nearest living
        /// Hostile survivor (contact distance, then ordinal ID) while outside its strike reach and on a passable
        /// route; an archer (null reach) and every civilian stand. Wildlife, portals and structures are never
        /// survivors and so never targets (Pitfall 9).
        /// </summary>
        private static RunCamp.Bundle Engage(RunCamp.Bundle bundle, RunDefinitions definitions,
                RunPopulation.Survivor survivor)
        {
            int direction = 0;
            if (Nearest(bundle: bundle, survivor: survivor) is { } target
                    && StrikeReach(inventory: bundle.Inventory, definitions: definitions, survivor: survivor)
                            is { } reach)
            {
                decimal from = RunCombat.Contact(world: bundle.World, survivor: survivor).x;
                decimal to = RunCombat.Contact(world: bundle.World, survivor: target).x;
                direction = Math.Abs(value: to - from) > reach
                        && RunCampTerritory.Passable(world: bundle.World, fromX: from, toX: to)
                        ? Math.Sign(value: to - from) : 0;
            }

            return WithPeople(bundle: bundle, people: bundle.Camp.People.WithIntent(survivorId: survivor.Id,
                    direction: direction));
        }

        private static RunPopulation.Survivor? Nearest(RunCamp.Bundle bundle, RunPopulation.Survivor survivor)
        {
            (decimal x, decimal y) origin = RunCombat.Contact(world: bundle.World, survivor: survivor);
            return bundle.Population.Survivors.Where(predicate: target => target.Hostile && target.Health > 0)
                    .OrderBy(keySelector: target =>
                    {
                        (decimal x, decimal y) contact = RunCombat.Contact(world: bundle.World, survivor: target);
                        decimal dx = contact.x - origin.x;
                        decimal dy = contact.y - origin.y;
                        return dx * dx + dy * dy;
                    })
                    .ThenBy(keySelector: target => target.Id, comparer: StringComparer.Ordinal).FirstOrDefault();
        }

        private static RunCampPolicy.Outcome Become(RunCamp.Bundle bundle, RunCampPeople.Activity activity,
                RunCampPeople.ActivityKind kind)
        {
            return new RunCampPolicy.Outcome(candidate: bundle, activity: new RunCampPeople.Activity(
                    survivorId: activity.SurvivorId, kind: kind, targetId: null, stage: 0, reason: null,
                    cargo: activity.Cargo, decidedAt: activity.DecidedAt), targetX: null, reachSubunits: 0);
        }

        private static List<string> Open(List<List<string>> groups)
        {
            var group = new List<string>();
            groups.Add(item: group);
            return group;
        }

        private static bool Usable(RunInventory.Item item)
        {
            return item.Quantity >= 1 && (item.Condition is not { } condition || condition > 0);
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

        /// <summary>Is true for a completed living camp wall: the Borders predicate on a camp wall site row.</summary>
        private static bool Guardable(RunWorld.Defense defense, HashSet<string> walls)
        {
            return defense.IsWall && defense.Completed && defense.Living && walls.Contains(item: defense.Id);
        }

        private static bool Leased(RunPopulation population, string survivorId)
        {
            return population.Leases.Any(predicate: lease => StringComparer.Ordinal.Equals(x: lease.SurvivorId,
                    y: survivorId));
        }

        /// <summary>A guard's post: the guarded camp wall site ID (null for the main refuge) and its spot x.</summary>
        internal sealed record Post
        {
            /// <summary>Creates a post.</summary>
            internal Post(string? id, long x)
            {
                Id = id;
                X = x;
            }

            /// <summary>Gets the camp wall site ID, or null for the main refuge.</summary>
            internal string? Id { get; }

            /// <summary>Gets the spot's world x in subunits.</summary>
            internal long X { get; }
        }
    }
}

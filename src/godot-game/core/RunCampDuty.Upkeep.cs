using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

namespace KingdomZombies.Core;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Survivor upkeep (owner 07-15, NPC-04, NPC-05): necessary food, eaten through RunFood.Prepare on the frame root
    /// in the action phase with the DT-08 NPC cooldown; essential food and arrow restocking; and stash equipment
    /// visits. Decisions are made in the people slot and every effect runs in the post-tick action phase on the
    /// candidate root (C-03); nothing here publishes, and every exterior target goes through Apply and Permit.
    /// </summary>
    internal static class Upkeep
    {
        /// <summary>
        /// Decides the necessary-food override (DT-07): a hungry survivor carrying food eats where it stands (Eating,
        /// TargetId the meal item ID, no target x), also while it waits for the cooldown between bites; an Eating
        /// survivor that is fed or out of food becomes Idle; otherwise null keeps the current activity.
        /// </summary>
        internal static RunCampPolicy.Outcome? NecessaryFood(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            RunCamp.Bundle bundle = context.Candidate;
            RunDefinitions definitions = context.Interval.Definitions;
            bool hungry = RunCampSupplies.Hungry(survivor: survivor, definitions: definitions);
            RunInventory.Item? meal = hungry ? RunCampSupplies.MealItem(inventory: bundle.Inventory,
                    definitions: definitions, survivorId: survivor.Id, cargo: RunCampSupplies.Cargo(activity: activity))
                    : null;
            if (meal is not null)
            {
                return Become(bundle: bundle, activity: activity, kind: RunCampPeople.ActivityKind.Eating,
                        targetId: meal.Id.ToString(provider: CultureInfo.InvariantCulture));
            }

            return activity.Kind == RunCampPeople.ActivityKind.Eating ? Become(bundle: bundle, activity: activity,
                    kind: RunCampPeople.ActivityKind.Idle, targetId: null) : null;
        }

        /// <summary>Decides the essential-restocking override; null keeps the current activity.</summary>
        internal static RunCampPolicy.Outcome? EssentialRestocking(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>Decides a stash equipment visit; null keeps the current activity.</summary>
        internal static RunCampPolicy.Outcome? Equipment(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            return null;
        }

        /// <summary>
        /// Applies upkeep in the post-tick action phase: every living, unleased, ordinary survivor of an authored camp
        /// is tended in ordinal ID order over one running frame root. The same instances come back when nothing
        /// changes, and an unauthored territory acts on nothing.
        /// </summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            if (!RunCampTerritory.Authored(state: root.Camp.Territory))
            {
                return RunCampPolicy.Of(root: root);
            }

            FoundationSession.RunPublication frame = root;
            foreach (RunPopulation.Survivor survivor in root.Population.Ordinary())
            {
                if (!Leased(population: root.Population, survivorId: survivor.Id))
                {
                    frame = Arm(frame: frame, survivorId: survivor.Id);
                    frame = Eat(frame: frame, survivorId: survivor.Id);
                }
            }

            return RunCampPolicy.Of(root: frame);
        }

        /// <summary>
        /// Refills an empty arrow hand beside a held bow from carried reserves every Step, and in a fight (threatened
        /// or Defending) falls back to a usable carried melee weapon or fists when the loadout cannot attack; cargo is
        /// never used. A new drop pile becomes loot through FinishStep's reconcile; Act never edits loot state.
        /// </summary>
        private static FoundationSession.RunPublication Arm(FoundationSession.RunPublication frame, string survivorId)
        {
            RunDefinitions definitions = frame.Definitions;
            RunCampPeople.Activity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
            ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
            if (RunCombatRefill.Refill(inventory: frame.Inventory, definitions: definitions,
                    population: frame.Population, survivorId: survivorId, excluded: cargo) is { } refilled)
            {
                frame = Update(frame: frame, inventory: refilled);
            }

            if (Find(frame: frame, survivorId: survivorId) is not { } survivor
                    || !RunCampSafety.Threatened(world: frame.World, survivor: survivor)
                            && activity?.Kind != RunCampPeople.ActivityKind.Defending)
            {
                return frame;
            }

            return RunCombatRefill.Fallback(current: frame, survivor: survivor,
                    meleePreference: definitions.Camp.Jobs.Equipment.MeleePreference, excluded: cargo) is { } armed
                    ? Update(frame: frame, inventory: armed.Inventory, world: armed.World) : frame;
        }

        /// <summary>
        /// Eats one meal when the survivor is Eating, hungry, off cooldown and carries food: RunFood.Prepare on the
        /// frame root with the DT-08 NPC cooldown; an eaten cargo stack leaves the cargo, and a fed or foodless
        /// survivor becomes Idle.
        /// </summary>
        private static FoundationSession.RunPublication Eat(FoundationSession.RunPublication frame, string survivorId)
        {
            RunDefinitions definitions = frame.Definitions;
            RunCampPeople.Activity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
            if (Find(frame: frame, survivorId: survivorId) is not { } survivor || activity is null
                    || activity.Kind != RunCampPeople.ActivityKind.Eating
                    || !RunCampSupplies.Hungry(survivor: survivor, definitions: definitions)
                    || survivor.FoodAvailableAt is { } ready && ready > frame.ElapsedMilliseconds)
            {
                return frame;
            }

            ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
            if (RunCampSupplies.MealItem(inventory: frame.Inventory, definitions: definitions, survivorId: survivorId,
                    cargo: cargo) is not { } meal || frame.Inventory.PathTo(itemId: meal.Id) is not { } path
                    || RunFood.Prepare(current: frame, survivor: survivor, request: new RunFood.Request(expected: path),
                            inventory: out RunInventory? inventory, fed: out RunPopulation.Survivor? fed,
                            cooldownMilliseconds: definitions.Camp.Food.NpcCooldownMilliseconds)
                            != RunFood.Status.Consumed || inventory is null || fed is null)
            {
                return frame;
            }

            ImmutableArray<long> kept = inventory.Find(itemId: meal.Id) is null && cargo.Contains(item: meal.Id)
                    ? activity.Cargo.Remove(item: meal.Id) : activity.Cargo;
            bool done = !RunCampSupplies.Hungry(survivor: fed, definitions: definitions)
                    || RunCampSupplies.MealItem(inventory: inventory, definitions: definitions, survivorId: survivorId,
                            cargo: [.. kept]) is null;
            RunCampPeople.Activity next = done ? Record(activity: activity, kind: RunCampPeople.ActivityKind.Idle,
                    targetId: null, cargo: kept) : Record(activity: activity, kind: activity.Kind,
                            targetId: activity.TargetId, cargo: kept);
            return Update(frame: frame, population: frame.Population.Replace(previous: survivor, current: fed),
                    inventory: inventory, people: frame.Camp.People.WithActivity(activity: next));
        }

        private static RunCampPolicy.Outcome Become(RunCamp.Bundle bundle, RunCampPeople.Activity activity,
                RunCampPeople.ActivityKind kind, string? targetId, int stage = 0, long? targetX = null,
                long reachSubunits = 0, decimal? decidedAt = null)
        {
            return new RunCampPolicy.Outcome(candidate: bundle, activity: new RunCampPeople.Activity(
                    survivorId: activity.SurvivorId, kind: kind, targetId: targetId, stage: stage, reason: null,
                    cargo: activity.Cargo, decidedAt: decidedAt ?? activity.DecidedAt), targetX: targetX,
                    reachSubunits: reachSubunits);
        }

        private static RunCampPeople.Activity Record(RunCampPeople.Activity activity, RunCampPeople.ActivityKind kind,
                string? targetId, ImmutableArray<long> cargo, int stage = 0, decimal? decidedAt = null)
        {
            return new RunCampPeople.Activity(survivorId: activity.SurvivorId, kind: kind, targetId: targetId,
                    stage: stage, reason: null, cargo: cargo, decidedAt: decidedAt ?? activity.DecidedAt);
        }

        private static FoundationSession.RunPublication Update(FoundationSession.RunPublication frame,
                RunPopulation? population = null, RunInventory? inventory = null, RunWorld? world = null,
                RunCampPeople.State? people = null)
        {
            RunCamp camp = people is null ? frame.Camp : frame.Camp.WithPeople(people: people);
            return RunCampPolicy.Frame(root: frame, bundle: new RunCamp.Bundle(camp: camp,
                    population: population ?? frame.Population, inventory: inventory ?? frame.Inventory,
                    world: world ?? frame.World, combat: frame.Combat));
        }

        private static RunPopulation.Survivor? Find(FoundationSession.RunPublication frame, string survivorId)
        {
            return frame.Population.Survivors.FirstOrDefault(predicate: row => row.EligibleForControl
                    && StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
        }

        private static bool Leased(RunPopulation population, string survivorId)
        {
            return population.Leases.Any(predicate: lease => StringComparer.Ordinal.Equals(x: lease.SurvivorId,
                    y: survivorId));
        }
    }
}

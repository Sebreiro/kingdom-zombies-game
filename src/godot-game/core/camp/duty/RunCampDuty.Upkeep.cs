using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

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
        /// TargetId the meal item ID, no target x), also while it waits for the cooldown between bites; a hungry
        /// survivor without carried food outside danger walks to stash food (RestockingFood), a meal trip (Stage 1)
        /// when it waits at the fire (<see cref="Waits"/>, D-26) and a reserve trip (Stage 0) otherwise; an Eating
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

            if (hungry && !RunCampSafety.Threatened(world: bundle.World, survivor: survivor)
                    && RunCampSupplies.StashFood(inventory: bundle.Inventory, definitions: definitions) > 0)
            {
                return Trip(bundle: bundle, activity: activity, kind: RunCampPeople.ActivityKind.RestockingFood,
                        stage: activity.Kind == RunCampPeople.ActivityKind.RestockingFood ? activity.Stage
                                : Waits(definitions: definitions, survivor: survivor, activity: activity) ? 1 : 0);
            }

            return activity.Kind == RunCampPeople.ActivityKind.Eating ? Become(bundle: bundle, activity: activity,
                    kind: RunCampPeople.ActivityKind.Idle, targetId: null) : null;
        }

        /// <summary>
        /// Decides the essential-restocking override (DT-07): a RestockingFood or RestockingArrows trip continues
        /// toward the stash, keeping its Stage, while its purpose remains (reserve food below the NPC reserve or
        /// hunger, with stash food, where a D-26 meal trip counts hunger only; arrows below the role's target, with
        /// stash arrows) and otherwise becomes Idle; a bow-role survivor outside
        /// danger that carries a usable bow but no arrows starts a RestockingArrows trip when the stash has arrows (a
        /// missing bow stays with 07-14's Roles and the Equipment hook); otherwise null.
        /// </summary>
        internal static RunCampPolicy.Outcome? EssentialRestocking(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            RunCamp.Bundle bundle = context.Candidate;
            RunDefinitions definitions = context.Interval.Definitions;
            if (activity.Kind is RunCampPeople.ActivityKind.RestockingFood
                    or RunCampPeople.ActivityKind.RestockingArrows)
            {
                return Purpose(bundle: bundle, definitions: definitions, survivor: survivor, activity: activity)
                        ? Trip(bundle: bundle, activity: activity, kind: activity.Kind, stage: activity.Stage)
                        : Become(bundle: bundle, activity: activity, kind: RunCampPeople.ActivityKind.Idle,
                                targetId: null);
            }

            return !RunCampSafety.Threatened(world: bundle.World, survivor: survivor)
                    && RunCampSupplies.BowRole(definitions: definitions, role: survivor.Role)
                    && bundle.Inventory.CarriedBy(survivorId: survivor.Id).Any(predicate: item =>
                            RunCombatRefill.IsBow(item: item) && RunCombatRefill.Usable(item: item))
                    && RunCampSupplies.CarriedArrows(inventory: bundle.Inventory, survivorId: survivor.Id,
                            cargo: RunCampSupplies.Cargo(activity: activity)) == 0
                    && RunStash.StashQuantity(inventory: bundle.Inventory, definitionId: RunCombatRefill.ArrowItem) > 0
                    ? Trip(bundle: bundle, activity: activity, kind: RunCampPeople.ActivityKind.RestockingArrows)
                    : null;
        }

        /// <summary>
        /// Decides equipment (AC-17) for an Idle, WaitingForEquipment, Guarding or CollectingEquipment survivor, after
        /// 07-14's Roles yields: a CollectingEquipment stash trip continues while the stash still supplies a missing
        /// group or a stash plan exists, else becomes Idle; outside danger, missing essentials the stash supplies start
        /// a trip at once (an acquisition, not delayed by the interval); with the 20 s upgrade gate open, a survivor
        /// at the stash with a stash plan or carried broken gear decides there (Stage 0), and one away from it with a
        /// plan over gear it already carries decides in place (Stage 1). Every decision stamps DecidedAt with Now.
        /// A survivor that waits at the fire (<see cref="Waits"/>, D-26) gets no equipment decision.
        /// </summary>
        internal static RunCampPolicy.Outcome? Equipment(RunCampPolicy.Context context,
                RunPopulation.Survivor survivor, RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            if (activity.Kind is not (RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.WaitingForEquipment
                    or RunCampPeople.ActivityKind.Guarding or RunCampPeople.ActivityKind.CollectingEquipment)
                    || Waits(definitions: context.Interval.Definitions, survivor: survivor, activity: activity))
            {
                return null;
            }

            RunCamp.Bundle bundle = context.Candidate;
            RunDefinitions definitions = context.Interval.Definitions;
            bool here = RunCampSupplies.AtStash(world: bundle.World, survivor: survivor);
            ImmutableArray<ImmutableArray<string>> missing = RunCampEquipment.MissingEssentials(
                    inventory: bundle.Inventory, definitions: definitions, survivor: survivor);
            bool supplies = !missing.IsEmpty && RunCampEquipment.StashSupplies(inventory: bundle.Inventory,
                    missing: missing);
            if (activity.Kind == RunCampPeople.ActivityKind.CollectingEquipment && activity.Stage == 0)
            {
                return supplies || Worth(bundle: bundle, definitions: definitions, survivor: survivor,
                        activity: activity, stash: true) ? Collect(bundle: bundle, activity: activity, here: here,
                                decidedAt: activity.DecidedAt) : Become(bundle: bundle, activity: activity,
                                        kind: RunCampPeople.ActivityKind.Idle, targetId: null);
            }

            long now = context.Interval.Now;
            if (RunCampSafety.Threatened(world: bundle.World, survivor: survivor))
            {
                return null;
            }

            if (supplies)
            {
                return Collect(bundle: bundle, activity: activity, here: here, decidedAt: now);
            }

            if (!Open(activity: activity, definitions: definitions, now: now))
            {
                return null;
            }

            if (Worth(bundle: bundle, definitions: definitions, survivor: survivor, activity: activity, stash: here))
            {
                return here ? Collect(bundle: bundle, activity: activity, here: true, decidedAt: now)
                        : Become(bundle: bundle, activity: activity,
                                kind: RunCampPeople.ActivityKind.CollectingEquipment,
                                targetId: null, stage: 1, decidedAt: now);
            }

            return null;
        }

        /// <summary>
        /// Is true when the survivor waits at the fire without paid work (creator decision D-26, bounding D-25's walk):
        /// an unassigned survivor (the initial role) that is Idle, Returning, Eating or Hauling (its DT-07
        /// idle-hauling, which starts and ends at the fire), or has no record. It takes no automatic stash upkeep (no
        /// equipment decision or upgrade, no food or arrow top-up); it still eats when hungry, through a meal trip
        /// that takes one food item at a time. Stash gear and food stay for the player and for working survivors.
        /// </summary>
        internal static bool Waits(RunDefinitions definitions, RunPopulation.Survivor survivor,
                RunCampPeople.Activity? activity)
        {
            ArgumentNullException.ThrowIfNull(argument: definitions);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            return Build.Worker(definitions: definitions, survivor: survivor) && activity?.Kind is null
                    or RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.Returning
                    or RunCampPeople.ActivityKind.Eating or RunCampPeople.ActivityKind.Hauling;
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
                if (!root.Population.Leased(survivorId: survivor.Id))
                {
                    frame = Arm(frame: frame, survivorId: survivor.Id);
                    frame = Eat(frame: frame, survivorId: survivor.Id);
                    frame = Equip(frame: frame, survivorId: survivor.Id);
                    frame = Stock(frame: frame, survivorId: survivor.Id);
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

        /// <summary>
        /// Tops up a calm survivor at the stash outside danger (AC-19 safe/local, any reason for being there): food to
        /// the NPC reserve and its role's arrows. A restocking trip ends Idle, standing, once calm and topped up, and
        /// keeps waiting at the stash while it is not calm. A survivor waiting at the fire takes nothing (D-26), and a
        /// meal trip (RestockingFood Stage 1) takes one food item only while hungry and carrying none.
        /// </summary>
        private static FoundationSession.RunPublication Stock(FoundationSession.RunPublication frame,
                string survivorId)
        {
            RunDefinitions definitions = frame.Definitions;
            if (Find(frame: frame, survivorId: survivorId) is not { } survivor
                    || !RunCampSupplies.AtStash(world: frame.World, survivor: survivor)
                    || RunCampSafety.Threatened(world: frame.World, survivor: survivor)
                    || !RunCampSupplies.Calm(survivor: survivor, definitions: definitions,
                            now: frame.ElapsedMilliseconds))
            {
                return frame;
            }

            RunCampPeople.Activity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
            if (Waits(definitions: definitions, survivor: survivor, activity: activity))
            {
                return frame;
            }

            ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
            RunInventory stocked = !Meal(activity: activity) ? RunCampSupplies.TopUp(inventory: frame.Inventory,
                    definitions: definitions, population: frame.Population, survivor: survivor, cargo: cargo)
                    : RunCampSupplies.Hungry(survivor: survivor, definitions: definitions)
                            && RunCampSupplies.MealItem(inventory: frame.Inventory, definitions: definitions,
                                    survivorId: survivorId, cargo: cargo) is null
                            ? RunCampSupplies.Withdraw(inventory: frame.Inventory, definitions: definitions,
                                    population: frame.Population, survivorId: survivorId,
                                    definitionIds: [.. definitions.Food.Keys], quantity: 1, cargo: cargo).inventory
                            : frame.Inventory;
            RunCampPeople.State? people = activity?.Kind is RunCampPeople.ActivityKind.RestockingFood
                    or RunCampPeople.ActivityKind.RestockingArrows ? frame.Camp.People.WithActivity(activity: Record(
                            activity: activity, kind: RunCampPeople.ActivityKind.Idle, targetId: null,
                            cargo: activity.Cargo)).WithIntent(survivorId: survivorId, direction: 0) : null;
            return ReferenceEquals(objA: stocked, objB: frame.Inventory) && people is null ? frame
                    : Update(frame: frame, inventory: stocked, people: people);
        }

        /// <summary>
        /// Executes equipment decisions (AC-17, AC-18): CollectingEquipment Stage 0 at the stash outside danger runs
        /// the stash plan and deposits carried broken gear, Stage 1 runs the plan over carried gear in place, both end
        /// Idle and standing; a restock trip ending calm at the stash with the upgrade gate open also runs the stash
        /// plan and deposit, stamping DecidedAt when anything changed (07-15 interpretation).
        /// </summary>
        private static FoundationSession.RunPublication Equip(FoundationSession.RunPublication frame,
                string survivorId)
        {
            RunDefinitions definitions = frame.Definitions;
            RunCampPeople.Activity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
            if (Find(frame: frame, survivorId: survivorId) is not { } survivor || activity is null)
            {
                return frame;
            }

            bool stash = activity.Kind != RunCampPeople.ActivityKind.CollectingEquipment || activity.Stage == 0;
            bool safe = RunCampSupplies.AtStash(world: frame.World, survivor: survivor)
                    && !RunCampSafety.Threatened(world: frame.World, survivor: survivor);
            bool collect = activity.Kind == RunCampPeople.ActivityKind.CollectingEquipment && (!stash || safe);
            bool restock = activity.Kind is RunCampPeople.ActivityKind.RestockingFood
                    or RunCampPeople.ActivityKind.RestockingArrows && safe && !Meal(activity: activity)
                    && RunCampSupplies.Calm(survivor: survivor, definitions: definitions,
                            now: frame.ElapsedMilliseconds)
                    && Open(activity: activity, definitions: definitions, now: frame.ElapsedMilliseconds);
            if (!collect && !restock)
            {
                return frame;
            }

            ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
            RunInventory inventory = RunCampEquipment.Execute(inventory: frame.Inventory, definitions: definitions,
                    population: frame.Population, survivor: survivor, plan: RunCampEquipment.Plan(
                            inventory: frame.Inventory, definitions: definitions, survivor: survivor, cargo: cargo,
                            includeStash: stash), cargo: cargo, atStash: stash);
            inventory = stash ? RunCampEquipment.DepositBroken(inventory: inventory, definitions: definitions,
                    population: frame.Population, survivorId: survivorId, cargo: cargo) : inventory;
            bool changed = !ReferenceEquals(objA: inventory, objB: frame.Inventory);
            RunCampPeople.State? people = collect ? frame.Camp.People.WithActivity(activity: Record(activity: activity,
                    kind: RunCampPeople.ActivityKind.Idle, targetId: null, cargo: activity.Cargo))
                    .WithIntent(survivorId: survivorId, direction: 0) : changed ? frame.Camp.People.WithActivity(
                            activity: Record(activity: activity, kind: activity.Kind, targetId: activity.TargetId,
                                    cargo: activity.Cargo, stage: activity.Stage,
                                    decidedAt: frame.ElapsedMilliseconds)) : null;
            return !changed && people is null ? frame : Update(frame: frame, inventory: inventory, people: people);
        }

        private static bool Worth(RunCamp.Bundle bundle, RunDefinitions definitions, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity, bool stash)
        {
            ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
            return !RunCampEquipment.Plan(inventory: bundle.Inventory, definitions: definitions, survivor: survivor,
                    cargo: cargo, includeStash: stash).IsEmpty || stash && !RunCampEquipment.Broken(
                            inventory: bundle.Inventory, survivorId: survivor.Id, cargo: cargo).IsEmpty;
        }

        /// <summary>Is true for a D-26 meal trip: RestockingFood at Stage 1.</summary>
        private static bool Meal(RunCampPeople.Activity? activity)
        {
            return activity is { Kind: RunCampPeople.ActivityKind.RestockingFood, Stage: 1 };
        }

        private static RunCampPolicy.Outcome Collect(RunCamp.Bundle bundle, RunCampPeople.Activity activity, bool here,
                decimal? decidedAt)
        {
            return here ? Become(bundle: bundle, activity: activity,
                    kind: RunCampPeople.ActivityKind.CollectingEquipment,
                    targetId: RunWorld.StashId, decidedAt: decidedAt) : Trip(bundle: bundle, activity: activity,
                            kind: RunCampPeople.ActivityKind.CollectingEquipment, decidedAt: decidedAt);
        }

        private static bool Open(RunCampPeople.Activity activity, RunDefinitions definitions, long now)
        {
            return activity.DecidedAt is not { } decided
                    || now - decided >= definitions.Camp.Jobs.Equipment.DecisionIntervalMilliseconds;
        }

        private static bool Purpose(RunCamp.Bundle bundle, RunDefinitions definitions, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(activity: activity);
            return activity.Kind == RunCampPeople.ActivityKind.RestockingFood
                    ? (!Meal(activity: activity) && RunCampSupplies.ReserveFood(inventory: bundle.Inventory,
                            definitions: definitions, survivorId: survivor.Id, cargo: cargo)
                            < definitions.Camp.Food.NpcReserveItems
                            || RunCampSupplies.Hungry(survivor: survivor, definitions: definitions))
                            && RunCampSupplies.StashFood(inventory: bundle.Inventory, definitions: definitions) > 0
                    : RunCampSupplies.CarriedArrows(inventory: bundle.Inventory, survivorId: survivor.Id, cargo: cargo)
                            < RunCampSupplies.ArrowTarget(definitions: definitions, role: survivor.Role)
                            && RunStash.StashQuantity(inventory: bundle.Inventory,
                                    definitionId: RunCombatRefill.ArrowItem) > 0;
        }

        private static RunCampPolicy.Outcome Trip(RunCamp.Bundle bundle, RunCampPeople.Activity activity,
                RunCampPeople.ActivityKind kind, int stage = 0, decimal? decidedAt = null)
        {
            return Become(bundle: bundle, activity: activity, kind: kind, targetId: RunWorld.StashId, stage: stage,
                    targetX: RunCampSupplies.StashX(world: bundle.World),
                    reachSubunits: RunCampSupplies.TripReach(world: bundle.World), decidedAt: decidedAt);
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

    }
}

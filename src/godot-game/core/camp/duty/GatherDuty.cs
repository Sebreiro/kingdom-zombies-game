using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Food gathering (spec R05): a gatherer walks to the nearest open, permitted plant that fits its carried storage,
/// works there (the resources slot credits 3 s per unit into its real carried storage) and delivers its cargo to
/// the stash through <see cref="RunCampPolicy.Deposit"/>. A new trip starts only in daylight and delivers existing
/// cargo first; a trip in progress continues at night only at interior plants. It decides only Idle, Gathering
/// and Delivering records and never edits reservations, sites, territory, orders or other survivors.
/// </summary>
internal static class GatherDuty
{
    /// <summary>Decides the survivor's gathering; null keeps its current activity.</summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        if (activity.Kind is not (CampActivityKind.Idle or CampActivityKind.Gathering
                or CampActivityKind.Delivering))
        {
            return null;
        }

        var trip = new Trip(context: context, survivor: survivor);
        return activity.Kind switch
        {
            CampActivityKind.Delivering => trip.Deliver(activity: activity),
            CampActivityKind.Gathering => trip.Continue(activity: activity),
            _ => trip.Next(activity: activity, continuing: false),
        };
    }

    /// <summary>
    /// Applies gathering in the post-tick action phase and returns the frame unchanged: collection needs only the
    /// step candidate's inventory, population and definitions, so it runs in the resources slot instead.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        return RunCampPolicy.Of(root: root);
    }

    /// <summary>
    /// One gatherer's decision over the step candidate. The answer whether a food fits is remembered
    /// (<see cref="CampTrials"/>), so the trial runs again only when something changed.
    /// </summary>
    private sealed class Trip
    {
        internal Trip(CampPolicyContext context, RunSurvivor survivor)
        {
            _context = context;
            _survivor = survivor;
            _bundle = context.Candidate;
            _x = RunCampSafety.ContactX(world: _bundle.World, survivor: survivor);
        }

        /// <summary>Delivers cargo at the stash, walks there, or idles when the stash is refused.</summary>
        internal CampPolicyOutcome? Deliver(CampActivity activity)
        {
            if (activity.Cargo.IsEmpty)
            {
                return Next(activity: activity, continuing: false);
            }

            if (RunCampSupplies.AtStash(world: _bundle.World, survivor: _survivor))
            {
                (CampBundle deposited, CampActivity left) = RunCampPolicy.Deposit(candidate: _bundle,
                        definitions: _context.Interval.Definitions, activity: activity);
                _bundle = deposited;
                return left.Cargo.IsEmpty
                        ? Next(activity: left, continuing: false) ?? Idle(activity: left)
                        : Idle(activity: left);
            }

            return Allowed(targetX: StashX()) ? Delivering(activity: activity) : Idle(activity: activity);
        }

        /// <summary>Continues at the plant while it has stock, fits and is permitted; else chooses.</summary>
        internal CampPolicyOutcome? Continue(CampActivity activity)
        {
            CampPlant? plant = _bundle.Camp.Resources.Plants.FirstOrDefault(predicate: row =>
                    StringComparer.Ordinal.Equals(x: row.Id, y: activity.TargetId));
            return plant is not null && plant.Stock > 0 && Fits(food: plant.Food, activity: activity)
                    && Allowed(targetX: plant.X)
                    ? Gathering(activity: activity, plant: plant)
                    : Next(activity: activity, continuing: true);
        }

        /// <summary>
        /// Chooses what follows: nothing new at night, cargo first on a new trip, then the nearest open permitted
        /// plant that fits, then delivery of any cargo, then the walk that makes room for a plant that does not fit
        /// (<see cref="PackRoom"/>); null keeps an Idle record unchanged.
        /// </summary>
        internal CampPolicyOutcome? Next(CampActivity activity, bool continuing)
        {
            bool idle = activity.Kind == CampActivityKind.Idle;
            if (!continuing && _context.Night)
            {
                return idle ? null : Idle(activity: activity);
            }

            bool cargo = !activity.Cargo.IsEmpty;
            if (!continuing && cargo && Allowed(targetX: StashX()))
            {
                return Delivering(activity: activity);
            }

            if (Choose(activity: activity) is { } plant)
            {
                return Gathering(activity: activity, plant: plant);
            }

            return cargo && Allowed(targetX: StashX()) ? Delivering(activity: activity)
                    : Room(activity: activity) ?? (idle ? null : Idle(activity: activity));
        }

        private readonly CampPolicyContext _context;
        private readonly RunSurvivor _survivor;
        private readonly decimal _x;
        private CampBundle _bundle;

        /// <summary>
        /// Gives the walk that makes room for the food of the nearest open, permitted plant, when no plant fits and
        /// the gatherer has no goods to bring first. Null without such a plant and when nothing helps.
        /// </summary>
        private CampPolicyOutcome? Room(CampActivity activity)
        {
            return activity.Cargo.IsEmpty
                    && Open().FirstOrDefault(predicate: plant => Allowed(targetX: plant.X)) is { } wanted
                    ? PackRoom.Plan(context: _context with { Candidate = _bundle }, survivor: _survivor,
                            activity: activity, goods: "food " + wanted.Food, fits: freed => Taken(
                                    bundle: _bundle.WithInventory(inventory: freed), food: wanted.Food,
                                    cargo: [])).Walk
                    : null;
        }

        /// <summary>Picks the nearest open, permitted plant that fits.</summary>
        private CampPlant? Choose(CampActivity activity)
        {
            return Open().FirstOrDefault(predicate: plant => Fits(food: plant.Food, activity: activity)
                    && Allowed(targetX: plant.X));
        }

        /// <summary>
        /// Lists the open plants, the nearest first, ties by ordinal ID. A plant is open when its stock minus the
        /// other gatherers already targeting it is above 0; earlier survivors in ordinal ID order have already
        /// written their targets into the bundle, so a lower ID claims first.
        /// </summary>
        private IEnumerable<CampPlant> Open()
        {
            return _bundle.Camp.Resources.Plants
                    .Where(predicate: plant => plant.Stock - Claims(plantId: plant.Id) > 0)
                    .OrderBy(keySelector: plant => Math.Abs(value: plant.X - _x))
                    .ThenBy(keySelector: plant => plant.Id, comparer: StringComparer.Ordinal);
        }

        /// <summary>Counts the other survivors whose activity is Gathering at the plant.</summary>
        private int Claims(string plantId)
        {
            return _bundle.Camp.People.Activities.Count(predicate: row => Claimed(row: row, plantId: plantId));
        }

        private bool Claimed(CampActivity row, string plantId)
        {
            return row.Kind == CampActivityKind.Gathering
                    && !StringComparer.Ordinal.Equals(x: row.SurvivorId, y: _survivor.Id)
                    && StringComparer.Ordinal.Equals(x: row.TargetId, y: plantId);
        }

        /// <summary>
        /// Is true when one unit of the food fits the survivor's carried storage now, topping up only a cargo stack
        /// (the collection rule of RunCampResources.Plants). Besides the things and the cargo of the gatherer, the
        /// answer depends only on whether the run can still give a new item an id.
        /// </summary>
        private bool Fits(string food, CampActivity activity)
        {
            RunInventory inventory = _bundle.Inventory;
            string question = inventory.NextItemId == long.MaxValue ? "gather without a new id " : "gather ";
            return _context.Interval.Trials.Ask(context: _context with { Candidate = _bundle }, survivor: _survivor,
                    activity: activity, question: question + food, trial: () => Taken(bundle: _bundle, food: food,
                            cargo: activity.Cargo));
        }

        /// <summary>
        /// Tries it without a new inventory. Nothing fits into a broken inventory: an earlier deposit of this pass is
        /// not checked before the end of the step.
        /// </summary>
        private bool Taken(CampBundle bundle, string food, ImmutableArray<long> cargo)
        {
            RunDefinitions definitions = _context.Interval.Definitions;
            return bundle.Inventory.IsValidFor(definitions: definitions, population: bundle.Population)
                    && RunStash.FitsNewCarried(inventory: bundle.Inventory, definitions: definitions,
                            population: bundle.Population, survivorId: _survivor.Id, definitionId: food,
                            topUp: cargo);
        }

        private bool Allowed(decimal targetX)
        {
            return RunCampSafety.Permit(camp: _bundle.Camp, world: _bundle.World, fromX: _x, toX: targetX) is null;
        }

        private long StashX()
        {
            return RunCampSupplies.StashX(world: _bundle.World);
        }

        private CampPolicyOutcome Gathering(CampActivity activity, CampPlant plant)
        {
            long reach = CampPlantResources.Site(definitions: _context.Interval.Definitions, plantId: plant.Id)
                    ?.InteractionRadiusSubunits ?? 0;
            int stage = Math.Abs(value: plant.X - _x) <= reach ? 1 : 0;
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Gathering, targetId: plant.Id, stage: stage),
                    targetX: plant.X, reachSubunits: reach);
        }

        private CampPolicyOutcome Delivering(CampActivity activity)
        {
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Delivering, targetId: RunWorld.StashId, stage: 0),
                    targetX: StashX(), reachSubunits: RunCampSupplies.TripReach(world: _bundle.World));
        }

        private CampPolicyOutcome Idle(CampActivity activity)
        {
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Idle, targetId: null, stage: 0), targetX: null,
                    reachSubunits: 0);
        }

        private CampActivity Record(CampActivity activity, CampActivityKind kind,
                string? targetId, int stage)
        {
            return new CampActivity(survivorId: _survivor.Id, kind: kind, targetId: targetId,
                    stage: stage, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
        }
    }
}

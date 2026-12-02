using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Food gathering (spec R05): a gatherer walks to the nearest open, permitted plant that fits its carried storage,
    /// works there (the resources slot credits 3 s per unit into its real carried storage) and delivers its cargo to
    /// the stash through <see cref="RunCampPolicy.Deposit"/>. A new trip starts only in daylight and delivers existing
    /// cargo first; a trip in progress continues at night only at interior plants. It decides only Idle, Gathering
    /// and Delivering records and never edits reservations, sites, territory, orders or other survivors.
    /// </summary>
    internal static class Gather
    {
        /// <summary>Decides the survivor's gathering; null keeps its current activity.</summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            if (activity.Kind is not (RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.Gathering
                    or RunCampPeople.ActivityKind.Delivering))
            {
                return null;
            }

            var trip = new Trip(context: context, survivor: survivor);
            return activity.Kind switch
            {
                RunCampPeople.ActivityKind.Delivering => trip.Deliver(activity: activity),
                RunCampPeople.ActivityKind.Gathering => trip.Continue(activity: activity),
                _ => trip.Next(activity: activity, continuing: false),
            };
        }

        /// <summary>
        /// Applies gathering in the post-tick action phase and returns the frame unchanged: collection needs only the
        /// step candidate's inventory, population and definitions, so it runs in the resources slot instead.
        /// </summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            return RunCampPolicy.Of(root: root);
        }

        /// <summary>One gatherer's decision over the step candidate, with capacity checks cached per food.</summary>
        private sealed class Trip
        {
            internal Trip(RunCampPolicy.Context context, RunPopulation.Survivor survivor)
            {
                _context = context;
                _survivor = survivor;
                _bundle = context.Candidate;
                _x = RunCampSafety.ContactX(world: _bundle.World, survivor: survivor);
            }

            /// <summary>Delivers cargo at the stash, walks there, or idles when the stash is refused.</summary>
            internal RunCampPolicy.Outcome? Deliver(RunCampPeople.Activity activity)
            {
                if (activity.Cargo.IsEmpty)
                {
                    return Next(activity: activity, continuing: false);
                }

                RunWorld world = _bundle.World;
                if (world.Reachable(actor: world.ActorContact(survivor: _survivor), kind: RunWorld.Access.Stash,
                        id: RunWorld.StashId))
                {
                    (RunCamp.Bundle deposited, RunCampPeople.Activity left) = RunCampPolicy.Deposit(candidate: _bundle,
                            definitions: _context.Interval.Definitions, activity: activity);
                    Use(bundle: deposited);
                    return left.Cargo.IsEmpty
                            ? Next(activity: left, continuing: false) ?? Idle(activity: left)
                            : Idle(activity: left);
                }

                return Allowed(targetX: StashX()) ? Delivering(activity: activity) : Idle(activity: activity);
            }

            /// <summary>Continues at the plant while it has stock, fits and is permitted; else chooses.</summary>
            internal RunCampPolicy.Outcome? Continue(RunCampPeople.Activity activity)
            {
                RunCampResources.Plant? plant = _bundle.Camp.Resources.Plants.FirstOrDefault(predicate: row =>
                        StringComparer.Ordinal.Equals(x: row.Id, y: activity.TargetId));
                return plant is not null && plant.Stock > 0 && Fits(food: plant.Food, cargo: activity.Cargo)
                        && Allowed(targetX: plant.X)
                        ? Gathering(activity: activity, plant: plant)
                        : Next(activity: activity, continuing: true);
            }

            /// <summary>
            /// Chooses what follows: nothing new at night, cargo first on a new trip, then the nearest open permitted
            /// plant that fits, then delivery of any cargo; null keeps an Idle record unchanged.
            /// </summary>
            internal RunCampPolicy.Outcome? Next(RunCampPeople.Activity activity, bool continuing)
            {
                bool idle = activity.Kind == RunCampPeople.ActivityKind.Idle;
                if (!continuing && _context.Night)
                {
                    return idle ? null : Idle(activity: activity);
                }

                bool cargo = !activity.Cargo.IsEmpty;
                if (!continuing && cargo && Allowed(targetX: StashX()))
                {
                    return Delivering(activity: activity);
                }

                if (Choose(cargo: activity.Cargo) is { } plant)
                {
                    return Gathering(activity: activity, plant: plant);
                }

                return cargo && Allowed(targetX: StashX()) ? Delivering(activity: activity)
                        : idle ? null : Idle(activity: activity);
            }

            private readonly RunCampPolicy.Context _context;
            private readonly RunPopulation.Survivor _survivor;
            private readonly decimal _x;
            private readonly Dictionary<(string Food, ImmutableArray<long> Cargo), bool> _fits = [];
            private RunCamp.Bundle _bundle;

            private void Use(RunCamp.Bundle bundle)
            {
                if (!ReferenceEquals(objA: bundle, objB: _bundle))
                {
                    _bundle = bundle;
                    _fits.Clear();
                }
            }

            /// <summary>
            /// Picks the nearest open, permitted plant that fits, ties by ordinal ID. A plant is open when its stock
            /// minus the other gatherers already targeting it is above 0; earlier survivors in ordinal ID order have
            /// already written their targets into the bundle, so a lower ID claims first.
            /// </summary>
            private RunCampResources.Plant? Choose(ImmutableArray<long> cargo)
            {
                return _bundle.Camp.Resources.Plants
                        .Where(predicate: plant => plant.Stock - Claims(plantId: plant.Id) > 0)
                        .OrderBy(keySelector: plant => Math.Abs(value: plant.X - _x))
                        .ThenBy(keySelector: plant => plant.Id, comparer: StringComparer.Ordinal)
                        .FirstOrDefault(predicate: plant => Fits(food: plant.Food, cargo: cargo)
                                && Allowed(targetX: plant.X));
            }

            /// <summary>Counts the other survivors whose activity is Gathering at the plant.</summary>
            private int Claims(string plantId)
            {
                return _bundle.Camp.People.Activities.Count(predicate: row => Claimed(row: row, plantId: plantId));
            }

            private bool Claimed(RunCampPeople.Activity row, string plantId)
            {
                return row.Kind == RunCampPeople.ActivityKind.Gathering
                        && !StringComparer.Ordinal.Equals(x: row.SurvivorId, y: _survivor.Id)
                        && StringComparer.Ordinal.Equals(x: row.TargetId, y: plantId);
            }

            /// <summary>
            /// Is true when one unit of the food fits the survivor's carried storage now, topping up only a cargo stack
            /// (the collection rule of RunCampResources.Plants, 07-29 1B-WR-01).
            /// </summary>
            private bool Fits(string food, ImmutableArray<long> cargo)
            {
                if (!_fits.TryGetValue(key: (food, cargo), value: out bool fits))
                {
                    try
                    {
                        fits = RunStash.PlaceNewCarried(inventory: _bundle.Inventory,
                                definitions: _context.Interval.Definitions, population: _bundle.Population,
                                survivorId: _survivor.Id, definitionId: food, quantity: 1, topUp: cargo) is not null;
                    }
                    catch (OverflowException)
                    {
                        fits = false;
                    }

                    _fits[(food, cargo)] = fits;
                }

                return fits;
            }

            private bool Allowed(decimal targetX)
            {
                return RunCampSafety.Permit(camp: _bundle.Camp, world: _bundle.World, fromX: _x, toX: targetX) is null;
            }

            private long StashX()
            {
                RunWorld world = _bundle.World;
                foreach (RunWorld.Anchor anchor in world.Anchors)
                {
                    if (anchor.Kind == RunWorld.Access.Stash && StringComparer.Ordinal.Equals(x: anchor.Id,
                            y: RunWorld.StashId))
                    {
                        return anchor.Contact.X;
                    }
                }

                return world.MainBuilding.X;
            }

            private RunCampPolicy.Outcome Gathering(RunCampPeople.Activity activity, RunCampResources.Plant plant)
            {
                long reach = RunCampResources.Site(definitions: _context.Interval.Definitions, plantId: plant.Id)
                        ?.InteractionRadiusSubunits ?? 0;
                int stage = Math.Abs(value: plant.X - _x) <= reach ? 1 : 0;
                return new RunCampPolicy.Outcome(candidate: _bundle, activity: Record(activity: activity,
                        kind: RunCampPeople.ActivityKind.Gathering, targetId: plant.Id, stage: stage),
                        targetX: plant.X, reachSubunits: reach);
            }

            private RunCampPolicy.Outcome Delivering(RunCampPeople.Activity activity)
            {
                return new RunCampPolicy.Outcome(candidate: _bundle, activity: Record(activity: activity,
                        kind: RunCampPeople.ActivityKind.Delivering, targetId: RunWorld.StashId, stage: 0),
                        targetX: StashX(), reachSubunits: RunCampSupplies.TripReach(world: _bundle.World));
            }

            private RunCampPolicy.Outcome Idle(RunCampPeople.Activity activity)
            {
                return new RunCampPolicy.Outcome(candidate: _bundle, activity: Record(activity: activity,
                        kind: RunCampPeople.ActivityKind.Idle, targetId: null, stage: 0), targetX: null,
                        reachSubunits: 0);
            }

            private RunCampPeople.Activity Record(RunCampPeople.Activity activity, RunCampPeople.ActivityKind kind,
                    string? targetId, int stage)
            {
                return new RunCampPeople.Activity(survivorId: _survivor.Id, kind: kind, targetId: targetId,
                        stage: stage, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt);
            }
        }
    }
}

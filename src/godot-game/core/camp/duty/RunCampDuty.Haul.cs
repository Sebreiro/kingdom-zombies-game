using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

internal static partial class RunCampDuty
{
    /// <summary>
    /// Hauling for every ordinary NPC (spec R15, AC-25, AC-26; owner 07-19): an idle eligible NPC (or a warrior the
    /// Roles duty yielded at its post) chooses in daylight the permitted corpse or pile holding the highest DT-07
    /// category, then the nearer and the ordinally smaller one, reserves by ID exactly the items it can carry, walks
    /// there (Stage 0), picks them up within reach while its load is below the return threshold and carries the cargo
    /// to the stash (Stage 1, Hauling foundation.stash), where only cargo IDs are deposited. It keeps its role and
    /// personal stacks, decides only Idle, Hauling and Guarding records and never edits another survivor's record.
    /// </summary>
    internal static class Haul
    {
        /// <summary>
        /// Decides the survivor's hauling; null keeps its current activity, and a zero-length Step decides nothing, so
        /// it reserves, releases and moves nothing.
        /// </summary>
        internal static RunCampPolicy.Outcome? Decide(RunCampPolicy.Context context, RunPopulation.Survivor survivor,
                RunCampPeople.Activity activity)
        {
            ArgumentNullException.ThrowIfNull(argument: context);
            ArgumentNullException.ThrowIfNull(argument: survivor);
            ArgumentNullException.ThrowIfNull(argument: activity);
            if (activity.Kind is not (RunCampPeople.ActivityKind.Idle or RunCampPeople.ActivityKind.Hauling
                    or RunCampPeople.ActivityKind.Guarding) || context.Interval.Now <= context.Interval.Previous)
            {
                return null;
            }

            var trip = new Trip(context: context, survivor: survivor);
            return activity.Kind != RunCampPeople.ActivityKind.Hauling ? trip.Start(activity: activity)
                    : activity.Stage == 1 ? trip.Return(activity: activity) : trip.Fetch(activity: activity);
        }

        /// <summary>
        /// Applies hauling in the post-tick action phase and returns the frame unchanged: reservations, pickups and
        /// deposits need only the step candidate bundle, so they commit in the people slot instead.
        /// </summary>
        internal static RunCamp.Bundle Act(FoundationSession.RunPublication root, RunCamp.Interval interval)
        {
            ArgumentNullException.ThrowIfNull(argument: interval);
            return RunCampPolicy.Of(root: root);
        }

        /// <summary>One hauler's decision over the step candidate.</summary>
        private sealed class Trip
        {
            internal Trip(RunCampPolicy.Context context, RunPopulation.Survivor survivor)
            {
                _context = context;
                _survivor = survivor;
                _definitions = context.Interval.Definitions;
                _bundle = context.Candidate;
                _x = RunCampSafety.ContactX(world: _bundle.World, survivor: survivor);
            }

            /// <summary>
            /// Starts a trip from an Idle or at-post record in daylight: held cargo goes to the stash first, a full
            /// load starts nothing, otherwise the best source with a non-empty fit plan is reserved and approached.
            /// </summary>
            internal RunCampPolicy.Outcome? Start(RunCampPeople.Activity activity)
            {
                if (_context.Night)
                {
                    return null;
                }

                if (!activity.Cargo.IsEmpty)
                {
                    return Allowed(targetX: StashX()) ? Returning(activity: activity) : null;
                }

                if (RunCampLoot.Full(inventory: _bundle.Inventory, definitions: _definitions,
                        survivorId: _survivor.Id))
                {
                    return null;
                }

                foreach ((RunWorld.Anchor anchor, ImmutableArray<RunInventory.Item> available) in Choices())
                {
                    ImmutableArray<RunInventory.Item> kept = RunCampLoot.Plan(bundle: _bundle,
                            definitions: _definitions, survivorId: _survivor.Id, candidates: available,
                            cargo: RunCampSupplies.Cargo(activity: activity));
                    if (!kept.IsEmpty)
                    {
                        RunCampPeople.State people = _bundle.Camp.People;
                        foreach (RunInventory.Item item in kept)
                        {
                            people = people.Reserve(itemId: item.Id, survivorId: _survivor.Id,
                                    quantity: item.Quantity);
                        }

                        UsePeople(people: people);
                        return Hauling(activity: activity, targetId: anchor.Id, stage: 0, targetX: anchor.Contact.X,
                                reach: Reach(units: _bundle.World.Settings.LocalUnits));
                    }
                }

                return null;
            }

            /// <summary>
            /// Continues Stage 0: reservations outside the source are released; with the source or its reserved items
            /// gone, or with a load already at the current return threshold (a threshold lowered under a restored trip,
            /// AC-44), the trip ends and any cargo heads to the stash; within reach the reserved items are picked in
            /// (rank, ID) order up to the load threshold, the rest released, and the cargo heads to the stash.
            /// </summary>
            internal RunCampPolicy.Outcome Fetch(RunCampPeople.Activity activity)
            {
                string source = activity.TargetId ?? string.Empty;
                RunInventory inventory = _bundle.Inventory;
                RunCampPeople.State people = _bundle.Camp.People;
                ImmutableArray<RunInventory.Item> mine = [.. people.ReservedBy(survivorId: _survivor.Id)
                        .Where(predicate: row => RunCampLoot.InSource(inventory: inventory, itemId: row.ItemId,
                                sourceId: source))
                        .Select(selector: row => inventory.Find(itemId: row.ItemId)).OfType<RunInventory.Item>()
                        .OrderBy(keySelector: item => RunCampLoot.Rank(definitions: _definitions, item: item))
                        .ThenBy(keySelector: item => item.Id)];
                foreach (RunCampPeople.Reservation row in people.ReservedBy(survivorId: _survivor.Id)
                        .Where(predicate: row => !mine.Any(predicate: item => item.Id == row.ItemId)))
                {
                    people = people.Unreserve(survivorId: _survivor.Id, itemId: row.ItemId);
                }

                UsePeople(people: people);
                RunWorld world = _bundle.World;
                if (RunCampLoot.Sources(world: world).Where(predicate: anchor => StringComparer.Ordinal.Equals(
                        x: anchor.Id, y: source)).Cast<RunWorld.Anchor?>().FirstOrDefault() is not { } found
                        || mine.IsEmpty || RunCampLoot.Full(inventory: inventory, definitions: _definitions,
                                survivorId: _survivor.Id))
                {
                    return Carry(activity: activity);
                }

                if (!world.Reachable(actor: world.ActorContact(survivor: _survivor), kind: found.Kind, id: source))
                {
                    return Hauling(activity: activity, targetId: source, stage: 0, targetX: found.Contact.X,
                            reach: Reach(units: world.Settings.LocalUnits));
                }

                return Carry(activity: Record(activity: activity, kind: activity.Kind, targetId: activity.TargetId,
                        stage: activity.Stage, cargo: PickUp(items: mine, cargo: activity.Cargo)));
            }

            /// <summary>
            /// Continues Stage 1: empty cargo ends the trip, within stash reach the cargo is deposited (anything the
            /// stash refuses stays carried and listed), otherwise the survivor walks on while the stash is permitted.
            /// </summary>
            internal RunCampPolicy.Outcome Return(RunCampPeople.Activity activity)
            {
                if (activity.Cargo.IsEmpty)
                {
                    return Idle(activity: activity);
                }

                if (RunCampSupplies.AtStash(world: _bundle.World, survivor: _survivor))
                {
                    (RunCamp.Bundle deposited, RunCampPeople.Activity left) = RunCampPolicy.Deposit(
                            candidate: _bundle, definitions: _definitions, activity: activity);
                    _bundle = deposited;
                    return Idle(activity: left);
                }

                return Allowed(targetX: StashX()) ? Returning(activity: activity) : Idle(activity: activity);
            }

            private readonly RunCampPolicy.Context _context;
            private readonly RunPopulation.Survivor _survivor;
            private readonly RunDefinitions _definitions;
            private readonly decimal _x;
            private RunCamp.Bundle _bundle;

            /// <summary>
            /// Lists the permitted sources with unclaimed items, by best category rank, then distance, then ordinal ID,
            /// each with its available items in (rank, ID) order.
            /// </summary>
            private (RunWorld.Anchor anchor, ImmutableArray<RunInventory.Item> available)[] Choices()
            {
                RunInventory inventory = _bundle.Inventory;
                RunCampPeople.State people = _bundle.Camp.People;
                return [.. RunCampLoot.Sources(world: _bundle.World)
                        .Where(predicate: anchor => Allowed(targetX: anchor.Contact.X))
                        .Select(selector: anchor => (anchor, available: RunCampLoot.Available(inventory: inventory,
                                definitions: _definitions, people: people, sourceId: anchor.Id)))
                        .Where(predicate: choice => !choice.available.IsEmpty)
                        .OrderBy(keySelector: choice => RunCampLoot.Rank(definitions: _definitions,
                                item: choice.available[0]))
                        .ThenBy(keySelector: choice => Math.Abs(value: choice.anchor.Contact.X - _x))
                        .ThenBy(keySelector: choice => choice.anchor.Id, comparer: StringComparer.Ordinal)];
            }

            /// <summary>
            /// Picks the reserved items in the given order while the load is below the return threshold: each pickup
            /// appends its received IDs to the cargo, and every visited item is unreserved whether it moved whole, in
            /// part or not at all, so unfit loot stays at its source for others (AC-25). Returns the new cargo.
            /// </summary>
            private ImmutableArray<long> PickUp(ImmutableArray<RunInventory.Item> items, ImmutableArray<long> cargo)
            {
                RunInventory inventory = _bundle.Inventory;
                RunCampPeople.State people = _bundle.Camp.People;
                var carried = cargo.ToBuilder();
                foreach (RunInventory.Item item in items)
                {
                    if (RunCampLoot.Full(inventory: inventory, definitions: _definitions, survivorId: _survivor.Id))
                    {
                        break;
                    }

                    if (RunCampLoot.Take(inventory: inventory, definitions: _definitions,
                            population: _bundle.Population, survivorId: _survivor.Id, itemId: item.Id,
                            cargo: [.. carried]) is { } pickup)
                    {
                        inventory = pickup.Inventory;
                        carried.AddRange(items: pickup.Received.Where(predicate: id => !carried.Contains(item: id)));
                    }

                    people = people.Unreserve(survivorId: _survivor.Id, itemId: item.Id);
                }

                if (!ReferenceEquals(objA: inventory, objB: _bundle.Inventory))
                {
                    _bundle = _bundle.WithInventory(inventory: inventory);
                }

                UsePeople(people: people);
                return carried.Count == cargo.Length ? cargo : carried.ToImmutable();
            }

            /// <summary>Ends Stage 0: held cargo heads to the stash when permitted, otherwise the trip idles.</summary>
            private RunCampPolicy.Outcome Carry(RunCampPeople.Activity activity)
            {
                UsePeople(people: _bundle.Camp.People.Release(survivorId: _survivor.Id));
                return !activity.Cargo.IsEmpty && Allowed(targetX: StashX()) ? Returning(activity: activity)
                        : Idle(activity: activity);
            }

            private bool Allowed(decimal targetX)
            {
                return RunCampSafety.Permit(camp: _bundle.Camp, world: _bundle.World, fromX: _x, toX: targetX) is null;
            }

            private long StashX()
            {
                return RunCampSupplies.StashX(world: _bundle.World);
            }

            private void UsePeople(RunCampPeople.State people)
            {
                if (!ReferenceEquals(objA: people, objB: _bundle.Camp.People))
                {
                    _bundle = _bundle.WithCamp(camp: _bundle.Camp.WithPeople(people: people));
                }
            }

            private RunCampPolicy.Outcome Returning(RunCampPeople.Activity activity)
            {
                return Hauling(activity: activity, targetId: RunWorld.StashId, stage: 1, targetX: StashX(),
                        reach: Reach(units: _bundle.World.Settings.StashUnits));
            }

            private RunCampPolicy.Outcome Hauling(RunCampPeople.Activity activity, string targetId, int stage,
                    long targetX, long reach)
            {
                return new RunCampPolicy.Outcome(candidate: _bundle, activity: Record(activity: activity,
                        kind: RunCampPeople.ActivityKind.Hauling, targetId: targetId, stage: stage,
                        cargo: activity.Cargo), targetX: targetX, reachSubunits: reach);
            }

            private RunCampPolicy.Outcome Idle(RunCampPeople.Activity activity)
            {
                UsePeople(people: _bundle.Camp.People.Release(survivorId: _survivor.Id));
                return new RunCampPolicy.Outcome(candidate: _bundle, activity: Record(activity: activity,
                        kind: RunCampPeople.ActivityKind.Idle, targetId: null, stage: 0, cargo: activity.Cargo),
                        targetX: null, reachSubunits: 0);
            }

            private RunCampPeople.Activity Record(RunCampPeople.Activity activity, RunCampPeople.ActivityKind kind,
                    string? targetId, int stage, ImmutableArray<long> cargo)
            {
                return new RunCampPeople.Activity(survivorId: _survivor.Id, kind: kind, targetId: targetId,
                        stage: stage, reason: null, cargo: cargo, decidedAt: activity.DecidedAt);
            }

            private static long Reach(int units)
            {
                return (units - 1) * RunWorld.SubunitsPerUnit;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Hauling for every ordinary NPC (spec R15, AC-25, AC-26; owner 07-19): an idle eligible NPC (or a warrior the
/// Roles duty yielded at its post) chooses in daylight the permitted corpse or pile holding the highest DT-07
/// category, then the nearer and the ordinally smaller one, reserves by ID exactly the items it can carry, walks
/// there (Stage 0), picks them up within reach while its load is below the return threshold and carries the cargo
/// to the stash (Stage 1, Hauling foundation.stash), where only cargo IDs are deposited. The walk that makes room
/// (<see cref="RoomWalk"/>) returns in the same way and keeps its own stage. It keeps its role and personal
/// stacks, decides only Idle, Hauling and Guarding records and never edits another survivor's record. An idle hauler
/// whose pack takes no loot makes room first (<see cref="PackRoom"/>). A warrior whose side is attacked starts no
/// trip, and its trip without cargo ends (specification 7.3).
/// </summary>
internal static class HaulDuty
{
    /// <summary>
    /// Decides the survivor's hauling; null keeps its current activity, and a zero-length Step decides nothing, so
    /// it reserves, releases and moves nothing.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        if (activity.Kind is not (CampActivityKind.Idle or CampActivityKind.Hauling
                or CampActivityKind.Guarding) || context.Interval.Now <= context.Interval.Previous)
        {
            return null;
        }

        var trip = new Trip(context: context, survivor: survivor);
        return activity.Kind != CampActivityKind.Hauling ? trip.Start(activity: activity)
                : activity.Stage >= 1 ? trip.Return(activity: activity) : trip.Fetch(activity: activity);
    }

    /// <summary>
    /// Applies hauling in the post-tick action phase and returns the frame unchanged: reservations, pickups and
    /// deposits need only the step candidate bundle, so they commit in the people slot instead.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        return RunCampPolicy.Of(root: root);
    }

    /// <summary>One hauler's decision over the step candidate.</summary>
    private sealed class Trip
    {
        internal Trip(CampPolicyContext context, RunSurvivor survivor)
        {
            _context = context;
            _survivor = survivor;
            _definitions = context.Interval.Definitions;
            _bundle = context.Candidate;
            _x = RunCampSafety.ContactX(world: _bundle.World, survivor: survivor);
        }

        /// <summary>
        /// Starts a trip from an Idle or at-post record in daylight: held cargo goes to the stash first, otherwise
        /// the best source with a non-empty fit plan is reserved and approached. A full load has no such plan. When
        /// no source has one, a job that hauls when it is idle makes room, and every other job does nothing. A warrior
        /// whose side is attacked stays at its post, also with cargo.
        /// </summary>
        internal CampPolicyOutcome? Start(CampActivity activity)
        {
            if (_context.Night || _context.Board.Attacked(context: _context, survivor: _survivor))
            {
                return null;
            }

            if (!activity.Cargo.IsEmpty)
            {
                return Allowed(targetX: StashX()) ? Returning(activity: activity) : null;
            }

            if (!BuildDuty.Idles(definitions: _definitions, survivor: _survivor) && RunCampLoot.Full(
                    inventory: _bundle.Inventory, definitions: _definitions, survivorId: _survivor.Id))
            {
                return null;
            }

            (WorldAnchor anchor, ImmutableArray<InventoryItem> available)[] choices = [.. Choices()];
            foreach ((WorldAnchor anchor, ImmutableArray<InventoryItem> available) in choices
                    .Where(predicate: choice => choice.available.Any(predicate: Fits)))
            {
                ImmutableArray<InventoryItem> kept = RunCampLoot.Plan(bundle: _bundle,
                        definitions: _definitions, survivorId: _survivor.Id, candidates: available,
                        cargo: RunCampSupplies.Cargo(activity: activity));
                if (!kept.IsEmpty)
                {
                    CampPeopleState people = _bundle.Camp.People;
                    foreach (InventoryItem item in kept)
                    {
                        people = people.Reserve(itemId: item.Id, survivorId: _survivor.Id,
                                quantity: item.Quantity);
                    }

                    UsePeople(people: people);
                    return Hauling(activity: activity, targetId: anchor.Id, stage: 0, targetX: anchor.Contact.X,
                            reach: Reach(units: _bundle.World.Settings.LocalUnits));
                }
            }

            return Room(activity: activity, sources: [.. choices.Select(selector: choice => choice.available)]);
        }

        /// <summary>
        /// Continues Stage 0: reservations outside the source are released; with the source or its reserved items
        /// gone, or with a load already at the current return threshold (a threshold lowered under a restored trip,
        /// AC-44), the trip ends and any cargo heads to the stash; within reach the reserved items are picked in
        /// (rank, ID) order up to the load threshold, the rest released, and the cargo heads to the stash. The trip of
        /// a warrior whose side is attacked ends before all this: only cargo that it already holds goes to the stash.
        /// </summary>
        internal CampPolicyOutcome Fetch(CampActivity activity)
        {
            if (_context.Board.Attacked(context: _context, survivor: _survivor))
            {
                return Carry(activity: activity);
            }

            string source = activity.TargetId ?? string.Empty;
            RunInventory inventory = _bundle.Inventory;
            CampPeopleState people = _bundle.Camp.People;
            ImmutableArray<InventoryItem> mine = [.. people.ReservedBy(survivorId: _survivor.Id)
                    .Where(predicate: row => RunCampLoot.InSource(inventory: inventory, itemId: row.ItemId,
                            sourceId: source))
                    .Select(selector: row => inventory.Find(itemId: row.ItemId)).OfType<InventoryItem>()
                    .OrderBy(keySelector: item => RunCampLoot.Rank(definitions: _definitions, item: item))
                    .ThenBy(keySelector: item => item.Id)];
            foreach (CampReservation row in people.ReservedBy(survivorId: _survivor.Id)
                    .Where(predicate: row => !mine.Any(predicate: item => item.Id == row.ItemId)))
            {
                people = people.Unreserve(survivorId: _survivor.Id, itemId: row.ItemId);
            }

            UsePeople(people: people);
            RunWorld world = _bundle.World;
            if (RunCampLoot.SourceAt(world: world, sourceId: source) is not { } found || mine.IsEmpty
                    || RunCampLoot.Full(inventory: inventory, definitions: _definitions, survivorId: _survivor.Id))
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
        internal CampPolicyOutcome Return(CampActivity activity)
        {
            if (activity.Cargo.IsEmpty)
            {
                return Idle(activity: activity);
            }

            if (RunCampSupplies.AtStash(world: _bundle.World, survivor: _survivor))
            {
                (CampBundle deposited, CampActivity left) = RunCampPolicy.Deposit(
                        candidate: _bundle, definitions: _definitions, activity: activity);
                _bundle = deposited;
                return Idle(activity: left);
            }

            return Allowed(targetX: StashX()) ? Returning(activity: activity) : Idle(activity: activity);
        }

        private readonly CampPolicyContext _context;
        private readonly RunSurvivor _survivor;
        private readonly RunDefinitions _definitions;
        private readonly decimal _x;
        private readonly Dictionary<string, bool> _fits = new(comparer: StringComparer.Ordinal);
        private CampBundle _bundle;

        /// <summary>
        /// Gives the walk that makes room for loot when no source has any that the survivor can take. Only a job
        /// with the work <c>idle-hauling</c> does it, because for every other job hauling is extra. An item that
        /// is too large for every pack can lie there for ever; the trial runs again only when the loot, the things of
        /// the survivor or the stash changed. Null when nothing helps and while the way is closed.
        /// </summary>
        private CampPolicyOutcome? Room(CampActivity activity,
                ImmutableArray<ImmutableArray<InventoryItem>> sources)
        {
            if (sources.IsEmpty || !BuildDuty.Idles(definitions: _definitions, survivor: _survivor))
            {
                return null;
            }

            string goods = string.Join(separator: ' ', values: sources.SelectMany(selector: available => available)
                    .OrderBy(keySelector: item => item.Id).Select(selector: item => string.Create(
                            provider: CultureInfo.InvariantCulture, handler: $"{item.Id}*{item.Quantity}")));
            return PackRoom.Plan(context: _context with { Candidate = _bundle }, survivor: _survivor,
                    activity: activity, goods: "loot " + goods, fits: freed => sources.Any(
                            predicate: available => !RunCampLoot.Plan(bundle: _bundle.WithInventory(
                                    inventory: freed), definitions: _definitions, survivorId: _survivor.Id,
                                    candidates: available, cargo: []).IsEmpty)).Walk;
        }

        /// <summary>
        /// Lists the permitted sources with unclaimed items from the shared board, by best category rank, then
        /// distance, then ordinal ID, each with its available items in (rank, ID) order.
        /// </summary>
        private IEnumerable<(WorldAnchor anchor, ImmutableArray<InventoryItem> available)> Choices()
        {
            return _context.Board.Choices(bundle: _bundle, definitions: _definitions, x: _x, permits: Allowed)
                    .OrderBy(keySelector: choice => choice.rank)
                    .ThenBy(keySelector: choice => Math.Abs(value: choice.anchor.Contact.X - _x))
                    .ThenBy(keySelector: choice => choice.anchor.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: choice => (choice.anchor, choice.available));
        }

        /// <summary>
        /// Is true when the survivor has a free cell for an item of this kind before a new trip. A trip starts without
        /// cargo, so nothing merges, and a source in which no item fits gives an empty plan. All items of one kind
        /// need the same cells, so one search per kind is enough.
        /// </summary>
        private bool Fits(InventoryItem item)
        {
            if (!_fits.TryGetValue(key: item.DefinitionId, value: out bool fits))
            {
                fits = RunCombatRefill.FreeCarriedCell(inventory: _bundle.Inventory, definitions: _definitions,
                        survivorId: _survivor.Id, itemId: item.Id) is not null;
                _fits.Add(key: item.DefinitionId, value: fits);
            }

            return fits;
        }

        /// <summary>
        /// Picks the reserved items in the given order while the load is below the return threshold: each pickup
        /// appends its received IDs to the cargo, and every visited item is unreserved whether it moved whole, in
        /// part or not at all, so unfit loot stays at its source for others (AC-25). Returns the new cargo.
        /// </summary>
        private ImmutableArray<long> PickUp(ImmutableArray<InventoryItem> items, ImmutableArray<long> cargo)
        {
            RunInventory inventory = _bundle.Inventory;
            CampPeopleState people = _bundle.Camp.People;
            var carried = cargo.ToBuilder();
            foreach (InventoryItem item in items)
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
        private CampPolicyOutcome Carry(CampActivity activity)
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

        private void UsePeople(CampPeopleState people)
        {
            if (!ReferenceEquals(objA: people, objB: _bundle.Camp.People))
            {
                _bundle = _bundle.WithCamp(camp: _bundle.Camp.WithPeople(people: people));
            }
        }

        private CampPolicyOutcome Returning(CampActivity activity)
        {
            return Hauling(activity: activity, targetId: RunWorld.StashId,
                    stage: RoomWalk.Is(activity: activity) ? RoomWalk.Stage : 1, targetX: StashX(),
                    reach: Reach(units: _bundle.World.Settings.StashUnits));
        }

        private CampPolicyOutcome Hauling(CampActivity activity, string targetId, int stage,
                long targetX, long reach)
        {
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Hauling, targetId: targetId, stage: stage,
                    cargo: activity.Cargo), targetX: targetX, reachSubunits: reach);
        }

        private CampPolicyOutcome Idle(CampActivity activity)
        {
            UsePeople(people: _bundle.Camp.People.Release(survivorId: _survivor.Id));
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Idle, targetId: null, stage: 0, cargo: activity.Cargo),
                    targetX: null, reachSubunits: 0);
        }

        private CampActivity Record(CampActivity activity, CampActivityKind kind,
                string? targetId, int stage, ImmutableArray<long> cargo)
        {
            return new CampActivity(survivorId: _survivor.Id, kind: kind, targetId: targetId,
                    stage: stage, reason: null, cargo: cargo, decidedAt: activity.DecidedAt);
        }

        private static long Reach(int units)
        {
            return (units - 1) * RunWorld.SubunitsPerUnit;
        }
    }
}

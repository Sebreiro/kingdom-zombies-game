using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Hunting (spec R06, AC-09; owner 07-19): a hunter with a usable bow and real carried arrows targets the nearest
/// living animal at or within the configured distance beyond the live camp borders whose stance and spot Permit
/// allows, stands 12 u ± 3 u from it on the camp side and shoots through RunCombat.Prepare on the frame root in the
/// action phase, one arrow in flight at a time. It then reserves and collects the meat the animal owned from its
/// carcass pile and delivers it to the stash. Nothing is minted, and it decides only Idle, Hunting and Delivering
/// records: Hunting carries the animal ID at Stage 0 (approach) and 1 (shooting), the carcass pile at Stage 2.
/// </summary>
internal static class HuntDuty
{
    /// <summary>The stop reach around the stance spot, and half the shooting window.</summary>
    internal const long StanceReachSubunits = 3000;

    /// <summary>The clearance between the closest shooting spot and the animal detection distance.</summary>
    internal const long ClearanceSubunits = 1000;

    /// <summary>Gets the stance distance: detection, clearance and stop reach (12 000 under DT-08).</summary>
    internal static long Stance(RunDefinitions definitions)
    {
        return definitions.Camp.Wildlife.DangerDistanceSubunits + ClearanceSubunits + StanceReachSubunits;
    }

    /// <summary>
    /// Decides the survivor's hunt; null keeps its current activity, and a zero-length Step decides nothing, so it
    /// reserves, releases and moves nothing.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        if (activity.Kind is not (CampActivityKind.Idle or CampActivityKind.Hunting
                or CampActivityKind.Delivering) || context.Interval.Now <= context.Interval.Previous)
        {
            return null;
        }

        var trip = new Trip(context: context, survivor: survivor);
        return activity.Kind switch
        {
            CampActivityKind.Delivering => trip.Deliver(activity: activity),
            CampActivityKind.Hunting when activity.Stage == 2 => trip.Collect(activity: activity),
            CampActivityKind.Hunting => trip.Chase(activity: activity),
            _ => trip.Next(activity: activity, continuing: false),
        };
    }

    /// <summary>
    /// Shoots in the post-tick action phase: each living, unleased ordinary survivor in ordinal order that is
    /// Hunting at Stage 1 within its stance, not threatened and without an arrow of its own in flight turns toward
    /// its living target and fires at the centre of the target's contact box through RunCombat.Prepare. A refused
    /// shot keeps only the turn; the arrow resolves in the next Step's sweep. A zero-length Step shoots nothing.
    /// </summary>
    internal static CampBundle Act(RunPublication root, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: interval);
        if (!RunCampTerritory.Authored(state: root.Camp.Territory) || interval.Now <= interval.Previous)
        {
            return RunCampPolicy.Of(root: root);
        }

        RunPublication frame = root;
        foreach (RunSurvivor survivor in root.Population.Ordinary())
        {
            frame = survivor.IsDown(now: interval.Now) ? frame : Shoot(frame: frame, survivorId: survivor.Id);
        }

        return RunCampPolicy.Of(root: frame);
    }

    private static RunPublication Shoot(RunPublication frame,
            string survivorId)
    {
        RunSurvivor? shooter = frame.Population.Survivors.FirstOrDefault(predicate: row =>
                row.Health > 0 && StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
        CampActivity? activity = frame.Camp.People.ActivityOf(survivorId: survivorId);
        if (shooter is null || activity is not { Kind: CampActivityKind.Hunting, Stage: 1 }
                || frame.Population.Leased(survivorId: survivorId)
                || Living(state: frame.Camp.Resources, id: activity.TargetId) is not { } target
                || RunCampSafety.Threatened(world: frame.World, survivor: shooter)
                || frame.Combat.Arrows.Any(predicate: arrow => StringComparer.Ordinal.Equals(x: arrow.SourceId,
                        y: survivorId))
                || !InStance(world: frame.World, definitions: frame.Definitions, survivor: shooter,
                        animal: target))
        {
            return frame;
        }

        decimal x = RunCampSafety.ContactX(world: frame.World, survivor: shooter);
        decimal animalX = target.X;
        int facing = animalX > x ? 1 : animalX < x ? -1 : shooter.Facing;
        RunSurvivor turned = facing == shooter.Facing ? shooter : shooter with { Facing = facing };
        if (!ReferenceEquals(objA: turned, objB: shooter))
        {
            frame = RunCampPolicy.Frame(root: frame, bundle: new CampBundle(camp: frame.Camp,
                    population: frame.Population.Replace(previous: shooter, current: turned),
                    inventory: frame.Inventory, world: frame.World, combat: frame.Combat));
        }

        (decimal left, decimal bottom, decimal right, decimal top) box = CampWildlifeResources.Box(world: frame.World,
                animal: target);
        (CombatStatus status, CombatCandidate? candidate) = RunCombat.Prepare(current: frame,
                attacker: turned, aim: new CombatAim(x: (double)((box.left + box.right) / 2),
                        y: (double)((box.bottom + box.top) / 2)));
        return status != CombatStatus.Accepted || candidate is null ? frame : RunCampPolicy.Frame(root: frame,
                bundle: new CampBundle(camp: frame.Camp, population: candidate.Population,
                        inventory: candidate.Inventory, world: candidate.World, combat: candidate.Combat));
    }

    private static CampAnimal? Living(CampResourcesState state, string? id)
    {
        return state.Animals.FirstOrDefault(predicate: animal => StringComparer.Ordinal.Equals(x: animal.Id,
                y: id));
    }

    /// <summary>
    /// Gets the whole-subunit stance spot on the camp side of the animal, rounded toward the animal so that a
    /// hunter stopping at the stance reach from the camp side stays within the shooting window.
    /// </summary>
    private static long StanceX(RunWorld world, RunDefinitions definitions, CampAnimal animal)
    {
        decimal animalX = animal.X;
        return animalX >= world.MainBuilding.X
                ? decimal.ToInt64(d: decimal.Ceiling(d: animalX - Stance(definitions: definitions)))
                : decimal.ToInt64(d: decimal.Floor(d: animalX + Stance(definitions: definitions)));
    }

    private static bool InStance(RunWorld world, RunDefinitions definitions, RunSurvivor survivor,
            CampAnimal animal)
    {
        return Math.Abs(value: StanceX(world: world, definitions: definitions, animal: animal)
                - RunCampSafety.ContactX(world: world, survivor: survivor)) <= StanceReachSubunits;
    }

    private static bool Bow(InventoryItem? item)
    {
        return item is not null && RunCombatRefill.IsBow(item: item) && RunCombatRefill.Usable(item: item);
    }

    /// <summary>Is true when x lies at or within the hunting distance beyond the live borders.</summary>
    private static bool InRange(RunWorld world, RunDefinitions definitions, decimal x)
    {
        (long left, long right) = world.CampBorders;
        long beyond = definitions.Camp.Wildlife.HunterBeyondBorderSubunits;
        return x >= left - beyond && x <= right + beyond;
    }

    private static WorldAnchor? Pile(RunWorld world, string id)
    {
        return world.Anchors.Where(predicate: anchor => anchor.Kind == WorldAccess.Pile
                && StringComparer.Ordinal.Equals(x: anchor.Id, y: id)).Cast<WorldAnchor?>()
                .FirstOrDefault();
    }

    /// <summary>Lists the piles of dead animals.</summary>
    private static IEnumerable<WorldAnchor> Carcasses(RunWorld world)
    {
        string prefix = CampWildlifeResources.CarcassId(animalId: string.Empty);
        return world.Anchors.Where(predicate: anchor => anchor.Kind == WorldAccess.Pile
                && anchor.Id.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal));
    }

    private static long Reach(int units)
    {
        return (units - 1) * RunWorld.SubunitsPerUnit;
    }

    /// <summary>One hunter's decision over the step candidate.</summary>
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

        /// <summary>Delivers cargo within stash reach, walks there, or idles when the stash is refused.</summary>
        internal CampPolicyOutcome? Deliver(CampActivity activity)
        {
            if (activity.Cargo.IsEmpty)
            {
                return Next(activity: activity, continuing: false);
            }

            if (RunCampSupplies.AtStash(world: _bundle.World, survivor: _survivor))
            {
                (CampBundle deposited, CampActivity left) = RunCampPolicy.Deposit(
                        candidate: _bundle, definitions: _definitions, activity: activity);
                _bundle = deposited;
                return left.Cargo.IsEmpty ? Next(activity: left, continuing: false) ?? Idle(activity: left)
                        : Idle(activity: left);
            }

            return Allowed(targetX: StashX()) ? Delivering(activity: activity) : Idle(activity: activity);
        }

        /// <summary>
        /// Continues a Stage 0 or 1 hunt while the hunter is ready and its target huntable; a killed target turns
        /// into collection at its carcass when that pile holds claimable meat, otherwise the trip chooses again.
        /// </summary>
        internal CampPolicyOutcome? Chase(CampActivity activity)
        {
            if (Living(state: _bundle.Camp.Resources, id: activity.TargetId) is not { } target)
            {
                return Claim(activity: activity, pileId: CampWildlifeResources.CarcassId(
                        animalId: activity.TargetId ?? string.Empty)) ?? Next(activity: activity, continuing: true);
            }

            return Ready() && Huntable(animal: target) ? Chasing(activity: activity, animal: target)
                    : Next(activity: activity, continuing: true);
        }

        /// <summary>
        /// Collects at the Stage 2 pile: reservations elsewhere are released, the reserved meat still at the pile
        /// is picked within reach, and the trip then delivers; with nothing left there it chooses again.
        /// </summary>
        internal CampPolicyOutcome? Collect(CampActivity activity)
        {
            string pile = activity.TargetId ?? string.Empty;
            CampPeopleState people = _bundle.Camp.People;
            ImmutableArray<long> mine = [.. people.ReservedBy(survivorId: _survivor.Id)
                    .Select(selector: row => row.ItemId)
                    .Where(predicate: id => RunCampLoot.InSource(inventory: _bundle.Inventory, itemId: id,
                            sourceId: pile))];
            foreach (CampReservation row in people.ReservedBy(survivorId: _survivor.Id)
                    .Where(predicate: row => !mine.Contains(item: row.ItemId)))
            {
                people = people.Unreserve(survivorId: _survivor.Id, itemId: row.ItemId);
            }

            UsePeople(people: people);
            if (Pile(world: _bundle.World, id: pile) is not { } anchor || mine.IsEmpty)
            {
                return Next(activity: activity, continuing: true);
            }

            RunWorld world = _bundle.World;
            if (!world.Reachable(actor: world.ActorContact(survivor: _survivor), kind: WorldAccess.Pile,
                    id: pile))
            {
                return Hunting(activity: activity, targetId: pile, stage: 2, targetX: anchor.Contact.X,
                        reach: Reach(units: world.Settings.LocalUnits));
            }

            (_bundle, ImmutableArray<long> cargo) = RunCampLoot.Collect(bundle: _bundle, definitions: _definitions,
                    survivorId: _survivor.Id, itemIds: mine, cargo: activity.Cargo);
            CampActivity carrying = Record(activity: activity, kind: activity.Kind,
                    targetId: activity.TargetId, stage: activity.Stage, cargo: cargo);
            return cargo.IsEmpty ? Next(activity: carrying, continuing: true)
                    : Allowed(targetX: StashX()) ? Delivering(activity: carrying) : Idle(activity: carrying);
        }

        /// <summary>
        /// Chooses what follows: nothing new at night, delivery of held cargo first, then the nearest carcass with
        /// claimable meat in range, then the nearest huntable animal; null keeps an Idle record unchanged. Before a
        /// hunt, and for meat that does not fit, comes the walk that makes room for meat (<see cref="PackRoom"/>).
        /// </summary>
        internal CampPolicyOutcome? Next(CampActivity activity, bool continuing)
        {
            bool idle = activity.Kind == CampActivityKind.Idle;
            if (!continuing && _context.Night)
            {
                return idle ? null : Idle(activity: activity);
            }

            if (!activity.Cargo.IsEmpty && Allowed(targetX: StashX()))
            {
                return Delivering(activity: activity);
            }

            if (Carcass(activity: activity) is { } collection)
            {
                return collection;
            }

            CampAnimal? prey = Ready() ? Prey() : null;
            if (Room(activity: activity, hunt: prey is not null) is { } room)
            {
                return room;
            }

            return prey is not null ? Chasing(activity: activity, animal: prey)
                    : idle ? null : Idle(activity: activity);
        }

        private readonly CampPolicyContext _context;
        private readonly RunSurvivor _survivor;
        private readonly RunDefinitions _definitions;
        private readonly decimal _x;
        private CampBundle _bundle;

        /// <summary>
        /// Gives the walk that makes room for one full stack of meat, for a hunter without goods that is about to
        /// hunt or that sees meat in range which it cannot take. Null when the meat fits, when nothing helps and when
        /// the way to the stash is not permitted: then the hunter hunts with the room that it has.
        /// </summary>
        private CampPolicyOutcome? Room(CampActivity activity, bool hunt)
        {
            string meat = _definitions.Camp.Wildlife.MeatItemId;
            bool Fits(RunInventory inventory)
            {
                return !RunCampLoot.Full(inventory: inventory, definitions: _definitions, survivorId: _survivor.Id)
                        && StoreCarry.Fitting(bundle: _bundle.WithInventory(inventory: inventory),
                                definitions: _definitions, survivorId: _survivor.Id, definitionId: meat,
                                quantity: _definitions.Items[meat].MaxStack, cargo: []) is not null;
            }

            bool wanted = hunt || Carcasses(world: _bundle.World).Any(predicate: anchor =>
                    InRange(world: _bundle.World, definitions: _definitions, x: anchor.Contact.X)
                            && Allowed(targetX: anchor.Contact.X) && RunCampLoot.Available(
                                    inventory: _bundle.Inventory, definitions: _definitions,
                                    people: _bundle.Camp.People, sourceId: anchor.Id).Any(predicate: item =>
                                            StringComparer.Ordinal.Equals(x: item.DefinitionId, y: meat)));
            return !wanted || !activity.Cargo.IsEmpty ? null : PackRoom.Plan(context: _context with
            {
                Candidate = _bundle,
            }, survivor: _survivor, activity: activity, goods: "a stack of meat", fits: Fits).Walk;
        }

        private CampPolicyOutcome? Carcass(CampActivity activity)
        {
            foreach (WorldAnchor anchor in Carcasses(world: _bundle.World)
                    .OrderBy(keySelector: anchor => Math.Abs(value: anchor.Contact.X - _x))
                    .ThenBy(keySelector: anchor => anchor.Id, comparer: StringComparer.Ordinal))
            {
                if (Claim(activity: activity, pileId: anchor.Id) is { } collection)
                {
                    return collection;
                }
            }

            return null;
        }

        /// <summary>
        /// Reserves the unclaimed meat at the carcass pile that the hunter can actually carry, with full
        /// quantities, and heads there at Stage 2; null when the pile is missing, out of range, refused or holds
        /// nothing to take.
        /// </summary>
        private CampPolicyOutcome? Claim(CampActivity activity, string pileId)
        {
            if (Pile(world: _bundle.World, id: pileId) is not { } anchor
                    || !InRange(world: _bundle.World, definitions: _definitions, x: anchor.Contact.X)
                    || !Allowed(targetX: anchor.Contact.X))
            {
                return null;
            }

            RunInventory inventory = _bundle.Inventory;
            CampPeopleState people = _bundle.Camp.People;
            ImmutableArray<InventoryItem> meat = [.. RunCampLoot.At(inventory: inventory, sourceId: pileId)
                    .Where(predicate: item => StringComparer.Ordinal.Equals(x: item.DefinitionId,
                            y: _definitions.Camp.Wildlife.MeatItemId)
                            && !RunCampLoot.Claimed(inventory: inventory, people: people, itemId: item.Id))];
            ImmutableArray<InventoryItem> kept = meat.IsEmpty ? [] : RunCampLoot.Plan(bundle: _bundle,
                    definitions: _definitions, survivorId: _survivor.Id, candidates: meat,
                    cargo: RunCampSupplies.Cargo(activity: activity));
            if (kept.IsEmpty)
            {
                return null;
            }

            foreach (InventoryItem item in kept)
            {
                people = people.Reserve(itemId: item.Id, survivorId: _survivor.Id, quantity: item.Quantity);
            }

            UsePeople(people: people);
            return Hunting(activity: activity, targetId: pileId, stage: 2, targetX: anchor.Contact.X,
                    reach: Reach(units: _bundle.World.Settings.LocalUnits));
        }

        /// <summary>Picks the nearest huntable animal, ties by ordinal animal ID.</summary>
        private CampAnimal? Prey()
        {
            RunWorld world = _bundle.World;
            return _bundle.Camp.Resources.Animals
                    .OrderBy(keySelector: animal => Math.Abs(value: animal.X - _x))
                    .ThenBy(keySelector: animal => animal.Id, comparer: StringComparer.Ordinal)
                    .FirstOrDefault(predicate: Huntable);
        }

        /// <summary>
        /// Is true when the animal lies in range, its stance and spot are permitted (night, route and danger) and
        /// no other survivor is approaching or shooting it.
        /// </summary>
        private bool Huntable(CampAnimal animal)
        {
            RunWorld world = _bundle.World;
            return InRange(world: world, definitions: _definitions, x: animal.X)
                    && Allowed(targetX: StanceX(world: world, definitions: _definitions, animal: animal))
                    && Allowed(targetX: animal.X)
                    && !_bundle.Camp.People.Activities.Any(predicate: row => Targets(row: row, animal: animal));
        }

        /// <summary>Is true for another survivor's Stage 0 or 1 Hunting record on the animal.</summary>
        private bool Targets(CampActivity row, CampAnimal animal)
        {
            return row.Kind == CampActivityKind.Hunting && row.Stage is 0 or 1
                    && !StringComparer.Ordinal.Equals(x: row.SurvivorId, y: _survivor.Id)
                    && StringComparer.Ordinal.Equals(x: row.TargetId, y: animal.Id);
        }

        /// <summary>Is true with a usable bow in a hand and real carried arrows outside the cargo.</summary>
        private bool Ready()
        {
            RunInventory inventory = _bundle.Inventory;
            ImmutableHashSet<long> cargo = RunCampSupplies.Cargo(
                    activity: _bundle.Camp.People.ActivityOf(survivorId: _survivor.Id));
            bool bow = RunCombatRefill.Hands.Any(predicate: hand => Bow(item: inventory.Equipped(
                    survivorId: _survivor.Id, slot: hand)));
            return bow && RunCampSupplies.CarriedArrows(inventory: inventory, survivorId: _survivor.Id,
                    cargo: cargo) > 0;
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

        private CampPolicyOutcome Chasing(CampActivity activity, CampAnimal animal)
        {
            long stance = StanceX(world: _bundle.World, definitions: _definitions, animal: animal);
            int stage = Math.Abs(value: stance - _x) <= StanceReachSubunits ? 1 : 0;
            return Hunting(activity: activity, targetId: animal.Id, stage: stage, targetX: stance,
                    reach: StanceReachSubunits);
        }

        private CampPolicyOutcome Hunting(CampActivity activity, string targetId, int stage,
                long targetX, long reach)
        {
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Hunting, targetId: targetId, stage: stage,
                    cargo: activity.Cargo), targetX: targetX, reachSubunits: reach);
        }

        private CampPolicyOutcome Delivering(CampActivity activity)
        {
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Delivering, targetId: RunWorld.StashId, stage: 0,
                    cargo: activity.Cargo), targetX: StashX(), reachSubunits: Reach(
                            units: _bundle.World.Settings.StashUnits));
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
    }
}

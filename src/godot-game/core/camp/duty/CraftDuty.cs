using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The duty of the workshop master (specification 17.9, Workshop). By day the master belongs to its workshop while
/// one stands: it brings finished products to the stash in the evening and as soon as the product store is full, it
/// fetches wood from the stash when the next product lacks it, and else it stands at the bench. Its
/// Crafting record names the workshop: stage 0 is the walk to the stash, stage 1 the way back with the wood, stage 2
/// the place at the bench, and stage 3 the same place for a master that has no room for the goods it must take.
/// <see cref="BenchWork"/> counts the work of a master at the bench.
/// <para>
/// A master that cannot take wood or products makes room first (<see cref="PackRoom"/>). Only when nothing helps, it
/// waits at stage 3, and <see cref="WorksWait"/> tells the player. The room for a meal is made by the food rule of
/// every job (<see cref="StashMeal.Room"/>), before this duty.
/// </para>
/// <para>
/// While the way to the stash is not permitted, the master starts no trip and takes no product off the bench. It works
/// with the wood that is there, and with nothing to do it stands Idle, so <see cref="WorksWait"/> says the way.
/// </para>
/// <para>
/// The wood travels as real items in the cargo of the record. It leaves the inventory in the same bundle that puts
/// it on the bench, and a bench changes only through <see cref="WorkshopBench.Put"/>. Wood that finds no room on the
/// bench stays cargo of an Idle record, and <see cref="HaulDuty"/> brings it back to the stash. The products travel
/// with the haul return record of <see cref="StoreCarry.Products"/>, which is no record of this duty.
/// </para>
/// <para>
/// It decides Idle and Crafting records on every step anew. Without a standing workshop it gives null for an Idle
/// record, so the master hauls. It never edits the record of another survivor.
/// </para>
/// </summary>
internal static class CraftDuty
{
    /// <summary>The stage of a master at the bench.</summary>
    internal const int BenchStage = 2;

    /// <summary>The stage of a master at the bench that cannot go on, because the goods fit nowhere.</summary>
    internal const int NoRoomStage = 3;

    /// <summary>
    /// Decides the master; null keeps the record for the hooks after it. A step of no length decides nothing. The
    /// caller asks whether the job of the survivor crafts.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        return activity.Kind is not (CampActivityKind.Idle or CampActivityKind.Crafting)
                || context.Interval.Now <= context.Interval.Previous ? null
                : new Shift(context: context, survivor: survivor).Decide(activity: activity);
    }

    /// <summary>The decision of one master over the step candidate.</summary>
    private sealed class Shift
    {
        internal Shift(CampPolicyContext context, RunSurvivor survivor)
        {
            _context = context;
            _survivor = survivor;
            _definitions = context.Interval.Definitions;
            _x = RunCampSafety.ContactX(world: context.Candidate.World, survivor: survivor);
        }

        /// <summary>
        /// Gives the next record. At night, without a standing workshop, and with goods that are not wood on the way
        /// to the bench, a Crafting record becomes Idle with its goods and an Idle record stays for the hooks after
        /// this one. Else wood on the way goes to the bench, and a master with free hands serves the bench.
        /// </summary>
        internal CampPolicyOutcome? Decide(CampActivity activity)
        {
            CampBundle bundle = _context.Candidate;
            bool crafting = activity.Kind == CampActivityKind.Crafting;
            if (_context.Night || !activity.Cargo.IsEmpty && !(crafting && activity.Stage == 1)
                    || Own(activity: activity) is not { } workshop
                    || Level(workshop: workshop) is not { } level)
            {
                return crafting ? Idle(bundle: bundle, activity: activity, cargo: activity.Cargo) : null;
            }

            return activity.Cargo.IsEmpty
                    ? Serve(bundle: bundle, activity: activity, workshop: workshop, level: level)
                    : Unload(bundle: bundle, activity: activity, workshop: workshop, level: level);
        }

        private readonly CampPolicyContext _context;
        private readonly RunSurvivor _survivor;
        private readonly RunDefinitions _definitions;
        private readonly decimal _x;

        private BuildingCapacity? Level(CampStructure workshop)
        {
            return CampBuildingSites.Capacity(world: _context.Candidate.World, definitions: _definitions,
                    structure: workshop);
        }

        /// <summary>
        /// Finds the workshop of the master: the one that its record names while it stands, else the first standing
        /// one in ordinal id order that no other Crafting record names, else the first standing one, else null.
        /// </summary>
        private CampStructure? Own(CampActivity activity)
        {
            CampStructure[] standing = [.. _context.Candidate.Camp.Sites.Structures
                    .Where(predicate: structure => structure.Kind == SiteKind.Workshop
                            && Level(workshop: structure) is not null)
                    .OrderBy(keySelector: structure => structure.Id, comparer: StringComparer.Ordinal)];
            var named = _context.Candidate.Camp.People.Activities
                    .Where(predicate: row => row.Kind == CampActivityKind.Crafting
                            && !StringComparer.Ordinal.Equals(x: row.SurvivorId, y: _survivor.Id))
                    .Select(selector: row => row.TargetId).ToHashSet(comparer: StringComparer.Ordinal);
            string? recorded = activity.Kind == CampActivityKind.Crafting ? activity.TargetId : null;
            CampStructure? own = standing.FirstOrDefault(predicate: structure => StringComparer.Ordinal.Equals(
                    x: structure.Id, y: recorded));
            own ??= standing.FirstOrDefault(predicate: structure => !named.Contains(item: structure.Id));
            return own ?? standing.FirstOrDefault();
        }

        /// <summary>
        /// Brings the wood of the cargo to the bench: the walk, and in reach the unloading up to the wood store.
        /// Goods that are left make the record Idle. With empty hands the master goes on in the same step.
        /// </summary>
        private CampPolicyOutcome Unload(CampBundle bundle, CampActivity activity, CampStructure workshop,
                BuildingCapacity level)
        {
            if (!AtBench(workshop: workshop))
            {
                return Bench(bundle: bundle, activity: activity, workshop: workshop, stage: 1,
                        cargo: activity.Cargo);
            }

            var bench = WorkshopBench.Of(state: bundle.Camp.Works, siteId: workshop.Id);
            InventoryItem[] wood = [.. bundle.Inventory.CarriedBy(survivorId: _survivor.Id).Where(predicate: item =>
                    activity.Cargo.Contains(item: item.Id)
                            && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: ItemDefinition.WoodId))];
            int amount = Math.Min(val1: wood.Sum(selector: item => item.Quantity), val2: level.WoodStore - bench.Wood);
            if (amount > 0 && RunStash.TakeInIdOrder(inventory: bundle.Inventory, sources: wood, quantity: amount)
                    is { } unloaded)
            {
                bundle = bundle.WithInventory(inventory: unloaded).WithCamp(camp: bundle.Camp.WithWorks(
                        works: WorkshopBench.Put(state: bundle.Camp.Works, bench: bench.Stocked(wood: amount))));
            }

            var carried = bundle.Inventory.CarriedBy(survivorId: _survivor.Id).Select(selector: item => item.Id)
                    .ToHashSet();
            ImmutableArray<long> left = [.. activity.Cargo.Where(predicate: carried.Contains)];
            return left.IsEmpty ? Serve(bundle: bundle, activity: Record(activity: activity, kind: activity.Kind,
                    targetId: activity.TargetId, stage: activity.Stage, cargo: []), workshop: workshop, level: level)
                    : Idle(bundle: bundle, activity: activity, cargo: left);
        }

        /// <summary>
        /// Decides a master without goods: first the finished products, when they are due and at least one of them
        /// fits, then the work at the bench, then the way for wood when the first product of the queue lacks it and
        /// wood can be had, else the place at the bench, where the master waits. The products are due in the evening
        /// and as soon as the product store is full, so that the work never waits for the evening. When none fits, the
        /// master makes room (<see cref="PackRoom"/>). When there is no room to make or the way to the stash is
        /// closed, it goes on with its work. Without work it waits: Idle for the way, and at the stage for no room when
        /// nothing helps.
        /// </summary>
        private CampPolicyOutcome Serve(CampBundle bundle, CampActivity activity, CampStructure workshop,
                BuildingCapacity level)
        {
            var bench = WorkshopBench.Of(state: bundle.Camp.Works, siteId: workshop.Id);
            bool due = !bench.Products.IsEmpty && (bench.Products.Length >= level.ProductStore
                    || RunCampClock.Evening(state: bundle.Camp.Clock, definitions: _definitions,
                            now: _context.Interval.Now));
            RoomPlan? plan = !due ? null : Room(bundle: bundle, activity: activity, goods: "products " + string.Join(
                    separator: ' ', values: bench.Products.Select(selector: row => row.ProductId + "*"
                            + row.Quantity.ToString(provider: CultureInfo.InvariantCulture))),
                    fits: inventory => Products(bundle: bundle, inventory: inventory, activity: activity,
                            workshop: workshop) is not null, hands: true);
            bool open = Open(bundle: bundle);
            if (plan?.Walk is { } walk)
            {
                return walk;
            }

            if (plan is { Fits: true } && open)
            {
                return AtBench(workshop: workshop) && PackRoom.Stowed(inventory: bundle.Inventory,
                        definitions: _definitions, population: bundle.Population, survivor: _survivor,
                        items: plan.Held) is { } stowed && Products(bundle: bundle, inventory: stowed,
                                activity: activity, workshop: workshop) is { } carry ? carry
                        : Bench(bundle: bundle, activity: activity, workshop: workshop, stage: BenchStage, cargo: []);
            }

            if (BenchWork.Workable(definitions: _definitions, bench: bench, capacity: level))
            {
                return Bench(bundle: bundle, activity: activity, workshop: workshop, stage: BenchStage, cargo: []);
            }

            return plan is { Fits: true } or { Closed: true }
                    ? Idle(bundle: bundle, activity: activity, cargo: [])
                    : Fetch(bundle: bundle, activity: activity, workshop: workshop, bench: bench, level: level)
                            ?? Bench(bundle: bundle, activity: activity, workshop: workshop,
                                    stage: plan is null ? BenchStage : NoRoomStage, cargo: []);
        }

        /// <summary>
        /// Gives the load of finished products on this inventory and the way to the stash, or null when none fits.
        /// </summary>
        private CampPolicyOutcome? Products(CampBundle bundle, RunInventory inventory, CampActivity activity,
                CampStructure workshop)
        {
            return StoreCarry.Products(context: _context with
            {
                Candidate = bundle.WithInventory(inventory: inventory),
            }, survivor: _survivor, activity: activity, workshop: workshop);
        }

        /// <summary>
        /// Gives the next part of a trip for wood: at the stash the load and the way back, else the walk to the
        /// stash. A load is the amount of one trip, or less when the store of the bench, the stash or the pack holds
        /// less. It is tried before the walk, so nobody walks for wood that it cannot carry: when no wood fits, the
        /// master makes room (<see cref="PackRoom"/>), and without room to make it waits at the bench. While the way
        /// is closed it stands Idle. Null when the first product needs no wood, when the store is full and when the
        /// stash has no wood. Wood that the survivor carries for itself never goes to the bench; when room is made, it
        /// can go to the stash. Wood never goes into a hand, so a weapon there is not in the way.
        /// </summary>
        private CampPolicyOutcome? Fetch(CampBundle bundle, CampActivity activity, CampStructure workshop,
                WorkshopBench bench, BuildingCapacity level)
        {
            int amount = Math.Min(val1: _definitions.Camp.Buildings.WorkshopWoodPerTrip,
                    val2: level.WoodStore - bench.Wood);
            if (amount <= 0 || bench.Queue.IsEmpty
                    || BenchWork.Recipe(definitions: _definitions, productId: bench.Queue[0]) is not { } recipe
                    || bench.Wood >= recipe.Wood || RunStash.StashQuantity(inventory: bundle.Inventory,
                            definitionId: ItemDefinition.WoodId) < 1)
            {
                return null;
            }

            (RunInventory inventory, int moved) Loaded(RunInventory inventory)
            {
                return RunCampSupplies.Withdraw(inventory: inventory, definitions: _definitions,
                        population: bundle.Population, survivorId: _survivor.Id,
                        definitionIds: [ItemDefinition.WoodId], quantity: amount, cargo: Wood(inventory: inventory));
            }

            RoomPlan plan = Room(bundle: bundle, activity: activity, goods: "wood for the bench",
                    fits: inventory => Loaded(inventory: inventory).moved > 0);
            if (!plan.Fits)
            {
                return plan.Walk ?? (plan.Closed ? Idle(bundle: bundle, activity: activity, cargo: [])
                        : Bench(bundle: bundle, activity: activity, workshop: workshop, stage: NoRoomStage,
                                cargo: []));
            }

            if (!RunCampSupplies.AtStash(world: bundle.World, survivor: _survivor) || !Permitted())
            {
                return Open(bundle: bundle) ? new CampPolicyOutcome(candidate: bundle, activity: Record(
                        activity: activity, kind: CampActivityKind.Crafting, targetId: workshop.Id, stage: 0,
                        cargo: []), targetX: RunCampSupplies.StashX(world: bundle.World),
                        reachSubunits: RunCampSupplies.TripReach(world: bundle.World))
                        : Idle(bundle: bundle, activity: activity, cargo: []);
            }

            RunInventory loaded = Loaded(inventory: bundle.Inventory).inventory;
            return Bench(bundle: bundle.WithInventory(inventory: loaded), activity: activity, workshop: workshop,
                    stage: 1, cargo: [.. Wood(inventory: loaded).Except(other: Wood(inventory: bundle.Inventory))
                            .Order()]);
        }

        /// <summary>Gets the ids of all wood that the master carries.</summary>
        private ImmutableHashSet<long> Wood(RunInventory inventory)
        {
            return [.. inventory.CarriedBy(survivorId: _survivor.Id).Where(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.DefinitionId, y: ItemDefinition.WoodId))
                    .Select(selector: item => item.Id)];
        }

        /// <summary>Says whether the goods fit and what makes room for them.</summary>
        private RoomPlan Room(CampBundle bundle, CampActivity activity, string goods, Func<RunInventory, bool> fits,
                bool hands = false)
        {
            return PackRoom.Plan(context: _context with { Candidate = bundle }, survivor: _survivor,
                    activity: activity, goods: goods, fits: fits, hands: hands);
        }

        /// <summary>Is true when the way to the stash is permitted now.</summary>
        private bool Open(CampBundle bundle)
        {
            return RunCampSafety.Permit(camp: bundle.Camp, world: bundle.World, fromX: _x,
                    toX: RunCampSupplies.StashX(world: bundle.World)) is null;
        }

        /// <summary>Is true in reach of the workshop at a spot where work is permitted now.</summary>
        private bool AtBench(CampStructure workshop)
        {
            return RunCampSites.InReach(world: _context.Candidate.World, definitions: _definitions,
                    survivor: _survivor, structure: workshop) && Permitted();
        }

        private bool Permitted()
        {
            return RunCampSafety.Permit(camp: _context.Candidate.Camp, world: _context.Candidate.World, fromX: _x,
                    toX: _x) is null;
        }

        /// <summary>Gives the Crafting record that walks to the bench, one unit inside its reach.</summary>
        private CampPolicyOutcome Bench(CampBundle bundle, CampActivity activity, CampStructure workshop, int stage,
                ImmutableArray<long> cargo)
        {
            return new CampPolicyOutcome(candidate: bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Crafting, targetId: workshop.Id, stage: stage, cargo: cargo),
                    targetX: workshop.X, reachSubunits: RunCampSites.ReachSubunits(definitions: _definitions,
                            world: bundle.World, structure: workshop) - RunWorld.SubunitsPerUnit);
        }

        /// <summary>Gives the Idle record with these goods and no walk. A master holds no reservation.</summary>
        private static CampPolicyOutcome Idle(CampBundle bundle, CampActivity activity, ImmutableArray<long> cargo)
        {
            return new CampPolicyOutcome(candidate: bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Idle, targetId: null, stage: 0, cargo: cargo), targetX: null,
                    reachSubunits: 0);
        }

        private static CampActivity Record(CampActivity activity, CampActivityKind kind, string? targetId, int stage,
                ImmutableArray<long> cargo)
        {
            return new CampActivity(survivorId: activity.SurvivorId, kind: kind, targetId: targetId, stage: stage,
                    reason: null, cargo: cargo, decidedAt: activity.DecidedAt);
        }
    }
}

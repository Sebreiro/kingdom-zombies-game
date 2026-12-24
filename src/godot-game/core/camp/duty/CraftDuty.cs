using System;
using System.Collections.Immutable;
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
/// the place at the bench. <see cref="BenchWork"/> counts the work of a master at stage 2.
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
            return left.IsEmpty ? Serve(bundle: bundle, activity: activity, workshop: workshop, level: level)
                    : Idle(bundle: bundle, activity: activity, cargo: left);
        }

        /// <summary>
        /// Decides a master without goods: first the finished products, when they are due and at least one of them
        /// fits, then the way for wood when the first product of the queue lacks it and wood can be had, else the
        /// place at the bench, where the master works or waits. The products are due in the evening and as soon as
        /// the product store is full, so that the work never waits for the evening. The load is tried before the walk
        /// to the bench, so nobody walks for products that it cannot carry; when none fits, the master asks for room
        /// (<see cref="Unburdened"/>) and goes on.
        /// </summary>
        private CampPolicyOutcome Serve(CampBundle bundle, CampActivity activity, CampStructure workshop,
                BuildingCapacity level)
        {
            var bench = WorkshopBench.Of(state: bundle.Camp.Works, siteId: workshop.Id);
            if (!bench.Products.IsEmpty && (bench.Products.Length >= level.ProductStore
                    || RunCampClock.Evening(state: bundle.Camp.Clock, definitions: _definitions,
                            now: _context.Interval.Now)))
            {
                if (StoreCarry.Products(context: _context with { Candidate = bundle }, survivor: _survivor,
                        activity: activity, workshop: workshop) is { } carry)
                {
                    return AtBench(workshop: workshop) ? carry : Bench(bundle: bundle, activity: activity,
                            workshop: workshop, stage: 2, cargo: []);
                }

                bundle = Unburdened(bundle: bundle, activity: activity);
            }

            return (BenchWork.Workable(definitions: _definitions, bench: bench, capacity: level) ? null
                    : Fetch(bundle: bundle, activity: activity, workshop: workshop, bench: bench, level: level))
                    ?? Bench(bundle: bundle, activity: activity, workshop: workshop, stage: 2, cargo: []);
        }

        /// <summary>
        /// Gives the next part of a trip for wood: at the stash the load and the way back, else the walk to the
        /// stash. A load is the amount of one trip, or less when the store of the bench, the stash or the pack holds
        /// less. It is tried before the walk, so nobody walks for wood that it cannot carry: when no wood fits, the
        /// master stays at the bench and asks for room (<see cref="Unburdened"/>). Null when the first product needs
        /// no wood, when the store is full and when the stash has no wood. Wood that the survivor carries for itself
        /// is never touched.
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

            ImmutableHashSet<long> own = Wood(inventory: bundle.Inventory);
            (RunInventory loaded, int moved) = RunCampSupplies.Withdraw(inventory: bundle.Inventory,
                    definitions: _definitions, population: bundle.Population, survivorId: _survivor.Id,
                    definitionIds: [ItemDefinition.WoodId], quantity: amount, cargo: own);
            if (moved < 1)
            {
                return Bench(bundle: Unburdened(bundle: bundle, activity: activity), activity: activity,
                        workshop: workshop, stage: 2, cargo: []);
            }

            if (!RunCampSupplies.AtStash(world: bundle.World, survivor: _survivor) || !Permitted())
            {
                return new CampPolicyOutcome(candidate: bundle, activity: Record(activity: activity,
                        kind: CampActivityKind.Crafting, targetId: workshop.Id, stage: 0, cargo: []),
                        targetX: RunCampSupplies.StashX(world: bundle.World),
                        reachSubunits: RunCampSupplies.TripReach(world: bundle.World));
            }

            return Bench(bundle: bundle.WithInventory(inventory: loaded), activity: activity, workshop: workshop,
                    stage: 1, cargo: [.. Wood(inventory: loaded).Except(other: own).Order()]);
        }

        /// <summary>Gets the ids of all wood that the master carries.</summary>
        private ImmutableHashSet<long> Wood(RunInventory inventory)
        {
            return [.. inventory.CarriedBy(survivorId: _survivor.Id).Where(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.DefinitionId, y: ItemDefinition.WoodId))
                    .Select(selector: item => item.Id)];
        }

        /// <summary>
        /// Asks for room when the goods of the workshop fit nowhere: a master that still carries gear of another job,
        /// for example weapons that a player gave it, joins the list of the borrowers. The return pass of that list
        /// (<see cref="AlarmReturn"/>) sends it to the stash with this gear as soon as the stash can take it, and
        /// never lets it wait there. The same bundle comes back for a master without such gear or on the list.
        /// </summary>
        private CampBundle Unburdened(CampBundle bundle, CampActivity activity)
        {
            CampWorksState works = bundle.Camp.Works;
            return works.Borrowers.Contains(item: _survivor.Id, equalityComparer: StringComparer.Ordinal)
                    || RoleDuty.Obsolete(inventory: bundle.Inventory, definitions: _definitions, survivor: _survivor,
                            activity: activity).IsEmpty ? bundle
                    : bundle.WithCamp(camp: bundle.Camp.WithWorks(works: works.WithBorrowers(borrowers: [.. works
                            .Borrowers.Add(item: _survivor.Id).Order(comparer: StringComparer.Ordinal)])));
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

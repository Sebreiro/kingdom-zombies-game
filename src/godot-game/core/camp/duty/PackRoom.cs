using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// Makes room for a survivor of any job that cannot take the goods of its job or its food (specification 17.9): what is
/// in the way goes to the stash, with the haul return record of <see cref="StoreCarry.Deliver"/>, so nothing is lost.
/// The least load that helps goes: the goods that its record lists already, then what <see cref="PackSpares"/> gives,
/// in its order. When no load helps, clothes or a bag of the stash with more room do. When nothing helps, the caller
/// decides what the survivor does.
/// <para>
/// Goods that can travel in a hand also need the hand free, whatever is in it (decision U-22). A thing in the hand goes
/// into the pack when it fits there, and the survivor does not walk for that alone. Only when nothing else helps, it
/// goes to the stash with the same walk. The tool of the job never leaves the hand.
/// </para>
/// <para>
/// A survivor that brings goods home already takes its spare things along on the same walk, and then all of that counts
/// as goods (<see cref="RoomWalk.Own"/>). So a thing in a hand is not among them: it gives no room in the pack, and
/// nobody fights with goods.
/// </para>
/// <para>
/// Every help is tried on the inventory before the walk, together with the reserves that the stash gives the survivor
/// back. So a survivor never walks for a help that changes nothing, and the same walk never comes twice in a row. The
/// stash has no end of pages, so it never refuses a load for lack of room; a load that it would refuse does not help in
/// the trial, so nobody walks with it. The answer is remembered (<see cref="CampTrials"/>): the trial runs again only
/// when the things of the survivor, the stash or the goods changed. Nobody walks for this at night or during an alarm:
/// the shelter and the bell come first.
/// </para>
/// </summary>
internal static class PackRoom
{
    /// <summary>
    /// Says whether the goods fit now, and if not, which walk to the stash makes room for them. The walk releases what
    /// the survivor reserved. It asks the safety rule of every stash trip, and only when it is refused the plan is
    /// closed. <paramref name="goods"/> names the goods: it must differ when <paramref name="fits"/> can give another
    /// answer for the same inventory. <paramref name="hands"/> is true when the goods can travel in a hand.
    /// </summary>
    internal static RoomPlan Plan(CampPolicyContext context, RunSurvivor survivor, CampActivity activity, string goods,
            Func<RunInventory, bool> fits, bool hands = false)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        ArgumentNullException.ThrowIfNull(argument: fits);
        CampBundle bundle = context.Candidate;
        if (bundle.Camp.Clock.Night || bundle.Camp.Works.Alarm is not null)
        {
            return new RoomPlan(fits: context.Interval.Trials.Ask(context: context, survivor: survivor,
                    activity: activity, question: "fits " + goods, trial: () => fits(arg: bundle.Inventory)));
        }

        Help help = context.Interval.Trials.Ask(context: context, survivor: survivor, activity: activity,
                question: "room " + goods, trial: () => new Search(context: context, survivor: survivor,
                        activity: activity, fits: fits, hands: hands).Find());
        if (help.Way is Way.Now or Way.Nothing)
        {
            return new RoomPlan(fits: help.Way == Way.Now, held: help.Items);
        }

        return RunCampSafety.Permit(camp: bundle.Camp, world: bundle.World, fromX: RunCampSafety.ContactX(
                world: bundle.World, survivor: survivor), toX: RunCampSupplies.StashX(world: bundle.World)) is null
                ? new RoomPlan(walk: Walk(bundle: bundle, survivor: survivor, activity: activity, help: help))
                : new RoomPlan(closed: true);
    }

    /// <summary>
    /// Gives the inventory with these things of the hands in the pack, or null when one of them does not fit there.
    /// </summary>
    internal static RunInventory? Stowed(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            RunSurvivor survivor, ImmutableArray<long> items)
    {
        RunInventory? stowed = inventory;
        foreach (long id in items)
        {
            stowed = stowed is null ? null : RunCombatRefill.Stow(inventory: stowed, definitions: definitions,
                    population: population, survivorId: survivor.Id, itemId: id);
        }

        return stowed;
    }

    /// <summary>
    /// Gives the walk of the help: the way to the stash with the load, or the equipment visit. The load is marked as
    /// the survivor's own things (<see cref="RoomWalk"/>), unless goods that it already brings home are among them.
    /// </summary>
    private static CampPolicyOutcome Walk(CampBundle bundle, RunSurvivor survivor, CampActivity activity, Help help)
    {
        CampBundle released = bundle.WithCamp(camp: bundle.Camp.WithPeople(people: bundle.Camp.People.Release(
                survivorId: survivor.Id)));
        return help.Way == Way.Load ? StoreCarry.Deliver(bundle: released, activity: activity, cargo: help.Items,
                stage: RoomWalk.Own(activity: activity) ? RoomWalk.Stage : 1)
                : new CampPolicyOutcome(candidate: released, activity: new CampActivity(survivorId: survivor.Id,
                        kind: CampActivityKind.CollectingEquipment, targetId: RunWorld.StashId, stage: 0, reason: null,
                        cargo: activity.Cargo, decidedAt: activity.DecidedAt),
                        targetX: RunCampSupplies.StashX(world: bundle.World),
                        reachSubunits: RunCampSupplies.TripReach(world: bundle.World));
    }

    /// <summary>How the goods get their room.</summary>
    private enum Way { Nothing, Now, Load, Clothes }

    /// <summary>
    /// The remembered answer: the way, and the ids of the load or of the things that go from the hands into the pack.
    /// </summary>
    private sealed record Help
    {
        internal Help(Way way, ImmutableArray<long> items)
        {
            Way = way;
            Items = items;
        }

        internal Way Way { get; }
        internal ImmutableArray<long> Items { get; }
    }

    /// <summary>One trial for one survivor over the step candidate. It changes nothing.</summary>
    private sealed class Search
    {
        internal Search(CampPolicyContext context, RunSurvivor survivor, CampActivity activity,
                Func<RunInventory, bool> fits, bool hands)
        {
            _inventory = context.Candidate.Inventory;
            _population = context.Candidate.Population;
            _definitions = context.Interval.Definitions;
            _survivor = survivor;
            _cargo = RunCampSupplies.Cargo(activity: activity);
            _own = RoomWalk.Own(activity: activity);
            _fits = fits;
            _hands = hands;
        }

        /// <summary>
        /// Finds the first help: none is needed, the hands get free into the pack, the least load, clothes or a bag,
        /// and at last a load with what is in the hands: with the goods of the record, or when that is not enough,
        /// with everything that the survivor can spare.
        /// </summary>
        internal Help Find()
        {
            if (Room(inventory: _inventory) is { } held)
            {
                return new Help(way: Way.Now, items: held);
            }

            ImmutableArray<long> least = [.. _cargo.Order()];
            ImmutableArray<long> load = least;
            int tried = 0;
            foreach (ImmutableArray<long> next in PackSpares.Of(inventory: _inventory, definitions: _definitions,
                    survivor: _survivor, cargo: _cargo).Insert(index: 0, item: []))
            {
                load = [.. load.Concat(second: next.Where(predicate: Goes)).Order()];
                if (load.Length > tried && Helps(inventory: _inventory, load: load))
                {
                    return new Help(way: Way.Load, items: load);
                }

                tried = load.Length;
            }

            if (Dressed(load: load))
            {
                return new Help(way: Way.Clothes, items: []);
            }

            return Sets(inventory: _inventory).SelectMany(selector: held => new[] { least, load }.Select(
                    selector: goods => goods.Union(second: held).Order().ToImmutableArray()))
                    .Where(predicate: goods => Helps(inventory: _inventory, load: goods))
                    .Select(selector: goods => new Help(way: Way.Load, items: goods))
                    .FirstOrDefault() ?? new Help(way: Way.Nothing, items: []);
        }

        private readonly RunInventory _inventory;
        private readonly RunPopulation _population;
        private readonly RunDefinitions _definitions;
        private readonly RunSurvivor _survivor;
        private readonly ImmutableHashSet<long> _cargo;
        private readonly bool _own;
        private readonly Func<RunInventory, bool> _fits;
        private readonly bool _hands;

        /// <summary>
        /// Gives the things of the hands that must go into the pack so that the goods fit, none when they fit at once,
        /// and null when they do not fit in any way.
        /// </summary>
        private ImmutableArray<long>? Room(RunInventory inventory)
        {
            return _fits(arg: inventory) ? [] : Sets(inventory: inventory).Where(predicate: held => Stowed(
                    inventory: inventory, definitions: _definitions, population: _population, survivor: _survivor,
                    items: held) is { } stowed && _fits(arg: stowed)).Cast<ImmutableArray<long>?>().FirstOrDefault();
        }

        /// <summary>
        /// Lists what can leave the hands for goods that need one: each thing alone, the least useful first, and then
        /// both. Empty for goods that need no hand.
        /// </summary>
        private ImmutableArray<ImmutableArray<long>> Sets(RunInventory inventory)
        {
            ImmutableArray<long> held = _hands ? PackSpares.Held(inventory: inventory, definitions: _definitions,
                    survivor: _survivor, cargo: _cargo) : [];
            ImmutableArray<ImmutableArray<long>> single = [.. held.Select(selector: id => ImmutableArray.Create(
                    item: id))];
            return held.Length > 1 ? single.Add(item: held) : single;
        }

        /// <summary>
        /// Is true for a spare thing that may go with the load. Beside goods of the record a thing in a hand stays.
        /// </summary>
        private bool Goes(long id)
        {
            return _own || _inventory.Find(itemId: id) is not { } item || !RunCombatRefill.InHand(item: item);
        }

        private bool Helps(RunInventory inventory, ImmutableArray<long> load)
        {
            return Room(inventory: Unloaded(inventory: inventory, load: load)) is not null;
        }

        /// <summary>
        /// Gives the inventory after the walk: the load lies in the stash, and a survivor that keeps reserves took them
        /// there again. A thing that the stash refuses stays carried.
        /// </summary>
        private RunInventory Unloaded(RunInventory inventory, ImmutableArray<long> load)
        {
            foreach (long id in StoreCarry.InsideFirst(inventory: inventory, items: load))
            {
                if (inventory.PathTo(itemId: id) is { } path && path.IsCarriedBy(survivorId: _survivor.Id)
                        && RunStash.Deposit(inventory: inventory, definitions: _definitions, expected: path)
                                is { } deposited)
                {
                    inventory = deposited;
                }
            }

            return UpkeepDuty.Waits(definitions: _definitions, survivor: _survivor, activity: null) ? inventory
                    : RunCampSupplies.TopUp(inventory: inventory, definitions: _definitions, population: _population,
                            survivor: _survivor, cargo: []);
        }

        /// <summary>
        /// Is true when clothes or a bag of the stash help: the equipment visit of <see cref="UpkeepDuty"/>, tried with
        /// the pack as it is and then with the largest load gone, because the next step can bring the load away. False
        /// when the stash has nothing better, and for an unemployed survivor, which takes no gear from the stash
        /// (creator decision D-26). A visit changes the gear once, so it cannot repeat.
        /// </summary>
        private bool Dressed(ImmutableArray<long> load)
        {
            if (UpkeepDuty.Waits(definitions: _definitions, survivor: _survivor, activity: null)
                    || !CampEquipmentTransfers.Planned(inventory: _inventory, definitions: _definitions,
                            survivor: _survivor, cargo: _cargo, atStash: true))
            {
                return false;
            }

            RunInventory dressed = CampEquipmentTransfers.Fetch(inventory: _inventory, definitions: _definitions,
                    population: _population, survivor: _survivor, cargo: _cargo, atStash: true);
            return !ReferenceEquals(objA: dressed, objB: _inventory) && new[] { [], load }.Any(
                    predicate: next => Helps(inventory: dressed, load: next));
        }
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The second work of a gatherer (specification 17.9, Foraging). By day, when the gathering duty found no plant to
/// pick, an idle gatherer with no goods walks to a spot outside the camp, searches the ground there and brings home
/// what it found.
/// <para>
/// The spot lies outside a camp border at a drawn distance. The border nearer to the gatherer is asked first, then
/// the other one with the same distance. When a barrier or the end of the map lies before the drawn spot, the spot
/// at the least distance takes its place. A trip starts only when the way to the spot is permitted, when the
/// daylight left is enough to walk there, to search and to come back to the border, each at the speed that the load
/// allows, and when at least one thing that can be found fits into the pack. The search gives a find only as far as it
/// fits, and the rest is lost, so a gatherer first makes room for every find (<see cref="PackRoom"/>). When nothing
/// helps, it goes with the room that it has. When no trip can start, no draw is used and the duties after this one get
/// the gatherer; but one that stands outside the camp walks home first, so that nobody waits outside for the night.
/// </para>
/// <para>
/// The Foraging record names no target. Stage 0 is the walk, stage 1 is the search. The time is counted and the find
/// is made in the works slot by <see cref="ForageSearch"/>, which then drops the trip. This duty makes a Foraging
/// record without a trip Idle, and the gathering duty carries the find to the stash like any other cargo. It decides
/// only Idle and Foraging records and never edits the record of another survivor.
/// </para>
/// </summary>
internal static class ForageDuty
{
    /// <summary>
    /// Decides the foraging of the survivor; null keeps the record for the duties after it. A step of no length
    /// decides nothing.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor,
            CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        if (activity.Kind is not (CampActivityKind.Idle or CampActivityKind.Foraging)
                || context.Interval.Now <= context.Interval.Previous)
        {
            return null;
        }

        var trip = new Trip(context: context, survivor: survivor);
        return activity.Kind == CampActivityKind.Foraging ? trip.Continue(activity: activity)
                : trip.Start(activity: activity) ?? trip.Home(activity: activity);
    }

    /// <summary>
    /// The spare time of a trip, in milliseconds: a survivor turns from the walk to the search and from the search to
    /// the way home on whole steps, and this covers these steps.
    /// </summary>
    private const decimal SpareMilliseconds = 1000;

    /// <summary>The decision of one forager over the step candidate.</summary>
    private sealed class Trip
    {
        internal Trip(CampPolicyContext context, RunSurvivor survivor)
        {
            _context = context;
            _survivor = survivor;
            _settings = context.Interval.Definitions.Camp.Buildings.Foraging;
            _bundle = context.Candidate;
            _x = RunCampSafety.ContactX(world: _bundle.World, survivor: survivor);
        }

        /// <summary>
        /// Starts a trip from an Idle record: the trip joins the works section and the draw counter grows by one.
        /// Before it comes the walk that makes room when a find could be too large for the pack. Null when it is
        /// night, when the survivor has goods, when no spot is open and when no find fits.
        /// </summary>
        internal CampPolicyOutcome? Start(CampActivity activity)
        {
            if (_context.Night || !activity.Cargo.IsEmpty || Spot() is not { } spot)
            {
                return null;
            }

            if (Room(activity: activity) is { } room)
            {
                return room;
            }

            if (!_settings.Finds.Any(predicate: find => Fits(inventory: _bundle.Inventory, itemId: find.ItemId,
                    quantity: 1)))
            {
                return null;
            }

            CampWorksState works = _bundle.Camp.Works;
            var trip = new ForageTrip(survivorId: _survivor.Id, x: spot, workMilliseconds: 0);
            ImmutableArray<ForageTrip> trips = [.. works.Trips.Where(predicate: row => !Mine(trip: row)).Append(
                    element: trip).OrderBy(keySelector: row => row.SurvivorId, comparer: StringComparer.Ordinal)];
            RunCamp camp = _bundle.Camp.WithWorks(works: works.WithForage(trips: trips,
                    forageDraws: ForageRandom.Next(counter: works.ForageDraws)));
            return Foraging(bundle: _bundle.WithCamp(camp: camp), activity: activity, spot: spot);
        }

        /// <summary>
        /// Continues a trip. It ends when its row is gone (the search is over or the trip was lost), at night, and
        /// when the camp grew over the spot. The goods stay on the Idle record.
        /// </summary>
        internal CampPolicyOutcome Continue(CampActivity activity)
        {
            ForageTrip? trip = _bundle.Camp.Works.Trips.FirstOrDefault(predicate: Mine);
            return trip is null || _context.Night || RunCampSafety.Interior(world: _bundle.World, x: trip.X)
                    ? Idle(activity: activity, targetX: null, reach: 0)
                    : Foraging(bundle: _bundle, activity: activity, spot: trip.X);
        }

        /// <summary>
        /// Walks an idle gatherer home by day when it stands outside the camp, and goes on until it is at the stash.
        /// Without this an empty search late in the day would leave it outside until nightfall. Null for a gatherer
        /// that stands inside the camp.
        /// </summary>
        internal CampPolicyOutcome? Home(CampActivity activity)
        {
            bool walking = _bundle.Camp.IntentFor(survivorId: _survivor.Id) is { Direction: not 0 };
            return _context.Night || !walking && RunCampSafety.Interior(world: _bundle.World, x: _x) ? null
                    : Idle(activity: activity, targetX: RunCampSupplies.StashX(world: _bundle.World),
                            reach: RunCampSupplies.TripReach(world: _bundle.World));
        }

        private readonly CampPolicyContext _context;
        private readonly RunSurvivor _survivor;
        private readonly ForageSettings _settings;
        private readonly CampBundle _bundle;
        private readonly decimal _x;

        private bool Mine(ForageTrip trip)
        {
            return StringComparer.Ordinal.Equals(x: trip.SurvivorId, y: _survivor.Id);
        }

        /// <summary>
        /// Gives the open spot for the next draw: at the nearer border, the left one on a tie, else at the other
        /// border with the same distance. Null when none is open; then the draw is not used.
        /// </summary>
        private long? Spot()
        {
            CampWorksState works = _bundle.Camp.Works;
            long distance = ForageRandom.Distance(settings: _settings, seed: works.ForageSeed,
                    counter: works.ForageDraws);
            (long left, long right) = _bundle.World.CampBorders;
            return Math.Abs(value: _x - left) <= Math.Abs(value: _x - right)
                    ? Open(border: left, side: -1, distance: distance)
                            ?? Open(border: right, side: 1, distance: distance)
                    : Open(border: right, side: 1, distance: distance)
                            ?? Open(border: left, side: -1, distance: distance);
        }

        /// <summary>
        /// Gives the spot outside one border, at the drawn distance or at the least one when the drawn spot cannot
        /// be walked from the border. Null when the daylight is too short for it or the way is not permitted.
        /// </summary>
        private long? Open(long border, int side, long distance)
        {
            long spot = checked(border + side * distance);
            if (!RunCampTerritory.Passable(world: _bundle.World, fromX: border, toX: spot))
            {
                spot = checked(border + side * _settings.MinimumSubunits);
            }

            return Daylight(border: border, spot: spot) && RunCampSafety.Permit(camp: _bundle.Camp,
                    world: _bundle.World, fromX: _x, toX: spot) is null ? spot : null;
        }

        /// <summary>
        /// Is true when the daylight left is enough for the walk to the spot, the search and the walk back to the
        /// border. The way there is walked with the load of now, and the way back with the heaviest find on top of
        /// it, because the find is not known before the search. A clock without an end of the day is not enough.
        /// </summary>
        private bool Daylight(long border, long spot)
        {
            RunDefinitions definitions = _context.Interval.Definitions;
            decimal load = RunLocomotion.Load(inventory: _bundle.Inventory, definitions: definitions,
                    survivorId: _survivor.Id).Weight;
            decimal find = _settings.Finds.Max(selector: row =>
                    definitions.Items[row.ItemId].WeightKilograms * row.Maximum);
            return _bundle.Camp.Clock.PhaseEndsAt is { } dusk
                    && (decimal)dusk - _context.Interval.Now >= _settings.SearchMilliseconds + SpareMilliseconds
                            + WalkMilliseconds(from: _x, to: spot, load: load)
                            + WalkMilliseconds(from: spot, to: border, load: load + find);
        }

        private decimal WalkMilliseconds(decimal from, decimal to, decimal load)
        {
            LocomotionSettings locomotion = _context.Interval.Definitions.Locomotion;
            return Math.Abs(value: to - from) * 1000 / (locomotion.WalkSpeed * RunLocomotion.Speed(
                    curve: locomotion.Load, weight: load) * RunWorld.SubunitsPerUnit);
        }

        /// <summary>
        /// Gives the walk that makes room for every find at its highest amount. Null when each of them fits now, when
        /// nothing helps and when the way to the stash is not permitted.
        /// </summary>
        private CampPolicyOutcome? Room(CampActivity activity)
        {
            bool Every(RunInventory inventory)
            {
                return _settings.Finds.All(predicate: find => Fits(inventory: inventory, itemId: find.ItemId,
                        quantity: find.Maximum));
            }

            return Every(inventory: _bundle.Inventory) || RunCampSafety.Permit(camp: _bundle.Camp,
                    world: _bundle.World, fromX: _x, toX: RunCampSupplies.StashX(world: _bundle.World)) is not null
                    ? null : PackRoom.Make(bundle: _bundle, definitions: _context.Interval.Definitions,
                            survivor: _survivor, activity: activity, fits: Every);
        }

        private bool Fits(RunInventory inventory, string itemId, int quantity)
        {
            return StoreCarry.Fitting(bundle: _bundle.WithInventory(inventory: inventory),
                    definitions: _context.Interval.Definitions, survivorId: _survivor.Id, definitionId: itemId,
                    quantity: quantity, cargo: []) is not null;
        }

        /// <summary>
        /// Gives the Foraging record and the walk to the spot: stage 1 where the survivor stands and searches, else
        /// stage 0. The walk ends at the spot, less than one step before it, so the search is as far outside the
        /// camp as the draw says. A survivor that searches already goes on anywhere within the reach of the spot.
        /// </summary>
        private CampPolicyOutcome Foraging(CampBundle bundle, CampActivity activity, long spot)
        {
            long reach = ForageSearch.Reach(world: bundle.World);
            if (activity is not { Kind: CampActivityKind.Foraging, Stage: 1 })
            {
                reach = Math.Min(val1: reach, val2: Stride());
            }

            return new CampPolicyOutcome(candidate: bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Foraging, stage: Math.Abs(value: spot - _x) <= reach ? 1 : 0),
                    targetX: spot, reachSubunits: reach);
        }

        /// <summary>
        /// Gets how far a survivor without a load walks in a step like this one, in subunits. A walk that ends within
        /// it never steps over its target and back.
        /// </summary>
        private long Stride()
        {
            decimal milliseconds = _context.Interval.Now - _context.Interval.Previous;
            return (long)decimal.Ceiling(d: milliseconds / 1000
                    * _context.Interval.Definitions.Locomotion.WalkSpeed * RunWorld.SubunitsPerUnit);
        }

        private CampPolicyOutcome Idle(CampActivity activity, long? targetX, long reach)
        {
            return new CampPolicyOutcome(candidate: _bundle, activity: Record(activity: activity,
                    kind: CampActivityKind.Idle, stage: 0), targetX: targetX, reachSubunits: reach);
        }

        private CampActivity Record(CampActivity activity, CampActivityKind kind, int stage)
        {
            return new CampActivity(survivorId: _survivor.Id, kind: kind, targetId: null, stage: stage, reason: null,
                    cargo: activity.Cargo, decidedAt: activity.DecidedAt);
        }
    }
}

using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The search of the foragers in the works slot (specification 17.9, Foraging) and the check of the saved forage
/// state.
/// <para>
/// A forager that stands at its spot gives its trip the daylight time of the step. When the time of a search is
/// full, one draw of <see cref="ForageRandom"/> gives nothing or a find. The find is a real item in the carried
/// storage and joins the cargo of the record; what does not fit is lost. Then the trip is over and its row goes.
/// </para>
/// <para>
/// The row of a survivor that is gone, that a player controls or whose record is not Foraging goes too, with the time
/// searched: a flight, the bell, the night and a new job all end a trip this way. The pass never changes the kind of
/// a record and moves nobody. The foraging duty makes the record Idle in the same step, and the gathering duty
/// brings the find to the stash.
/// </para>
/// </summary>
internal static class ForageSearch
{
    /// <summary>
    /// Refuses a restored forage state that the game never writes. Problem FORAGE_RANDOM: a counter outside 0 to
    /// <see cref="ForageRandom.LastCounter"/>. Problem FORAGE_TRIP: trips that do not ascend strictly by the ordinal
    /// survivor id, so also two trips of one survivor, a survivor that is unknown, dead or hostile, a place outside
    /// the range of a saved place, and a time outside 0 to below the longest search that a configuration may give.
    /// </summary>
    internal static void Validate(RunPublication root, CampWorksState state)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: state);
        RunCamp.Require(valid: state.ForageDraws is >= 0 and <= ForageRandom.LastCounter, problem: "FORAGE_RANDOM");
        string? previous = null;
        foreach (ForageTrip trip in state.Trips)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: trip.SurvivorId)
                    && (previous is null || string.CompareOrdinal(strA: previous, strB: trip.SurvivorId) < 0)
                    && root.Population.Survivors.Any(predicate: survivor => !survivor.Hostile
                            && survivor.Health > 0 && StringComparer.Ordinal.Equals(x: survivor.Id, y: trip.SurvivorId))
                    && RunCamp.ValidX(x: trip.X)
                    && trip.WorkMilliseconds >= 0 && trip.WorkMilliseconds < MaximumSearchMilliseconds,
                    problem: "FORAGE_TRIP");
            previous = trip.SurvivorId;
        }
    }

    /// <summary>
    /// Gets how near a forager must be to its spot to search there, in subunits. It is the reach of hauling and of
    /// hunting: one unit inside the local reach of the world.
    /// </summary>
    internal static long Reach(RunWorld world)
    {
        return (world.Settings.LocalUnits - 1) * RunWorld.SubunitsPerUnit;
    }

    /// <summary>
    /// Runs the pass once in a step over the trips in ordinal order of their survivors. The same bundle comes back
    /// when nothing changes.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        ImmutableArray<ForageTrip> trips = candidate.Camp.Works.Trips;
        if (trips.IsEmpty || interval.Now <= interval.Previous)
        {
            return candidate;
        }

        var pass = new Pass(candidate: candidate, interval: interval);
        foreach (ForageTrip trip in trips)
        {
            pass.Search(trip: trip);
        }

        return pass.Finish();
    }

    /// <summary>
    /// The longest search that a configuration may give, in milliseconds. It does not depend on the configuration of
    /// this run, so a state that was saved under a longer search still restores.
    /// </summary>
    private const decimal MaximumSearchMilliseconds = RunDefinitions.MaximumDurationSeconds * 1000m;

    /// <summary>One pass over a step candidate: the trips, the draw counter, the records and the inventory.</summary>
    private sealed class Pass
    {
        internal Pass(CampBundle candidate, CampInterval interval)
        {
            _candidate = candidate;
            _definitions = interval.Definitions;
            _since = interval.Previous;
            _settings = interval.Definitions.Camp.Buildings.Foraging;
            _daylight = RunCampClock.Daylight(state: candidate.Camp.Clock, interval: interval);
            _survivors = candidate.Population.Ordinary();
            _draws = candidate.Camp.Works.ForageDraws;
            _people = candidate.Camp.People;
            _inventory = candidate.Inventory;
        }

        /// <summary>
        /// Drops the row of a trip that ended, keeps the row of a forager on its way, and gives the daylight time to
        /// a forager at its spot. A full search is finished and loses its row.
        /// </summary>
        internal void Search(ForageTrip trip)
        {
            RunSurvivor? survivor = _survivors.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(
                    x: row.Id, y: trip.SurvivorId));
            CampActivity? activity = _people.ActivityOf(survivorId: trip.SurvivorId);
            if (survivor is null || activity is not { Kind: CampActivityKind.Foraging }
                    || _candidate.Population.Leased(survivorId: trip.SurvivorId))
            {
                return;
            }

            if (_daylight <= 0 || activity.Stage != 1 || survivor.IsDown(now: _since)
                    || !AtSpot(survivor: survivor, spot: trip.X))
            {
                _trips.Add(item: trip);
                return;
            }

            decimal work = Math.Min(val1: trip.WorkMilliseconds, val2: _settings.SearchMilliseconds) + _daylight;
            if (work < _settings.SearchMilliseconds)
            {
                _trips.Add(item: new ForageTrip(survivorId: trip.SurvivorId, x: trip.X, workMilliseconds: work));
                return;
            }

            Draw(activity: activity);
        }

        /// <summary>Writes back the trips, the counter, the records and the inventory.</summary>
        internal CampBundle Finish()
        {
            RunCamp camp = _candidate.Camp.WithWorks(works: _candidate.Camp.Works.WithForage(
                    trips: _trips.ToImmutable(), forageDraws: _draws)).WithPeople(people: _people);
            CampBundle result = ReferenceEquals(objA: camp, objB: _candidate.Camp) ? _candidate
                    : _candidate.WithCamp(camp: camp);
            return ReferenceEquals(objA: _inventory, objB: result.Inventory) ? result
                    : result.WithInventory(inventory: _inventory);
        }

        private readonly CampBundle _candidate;
        private readonly RunDefinitions _definitions;
        private readonly decimal _since;
        private readonly ForageSettings _settings;
        private readonly decimal _daylight;
        private readonly ImmutableArray<RunSurvivor> _survivors;
        private readonly ImmutableArray<ForageTrip>.Builder _trips = ImmutableArray.CreateBuilder<ForageTrip>();
        private long _draws;
        private CampPeopleState _people;
        private RunInventory _inventory;

        /// <summary>
        /// Is true when the survivor is within the reach of the spot and nothing on the ground between them is
        /// blocked or dangerous.
        /// </summary>
        private bool AtSpot(RunSurvivor survivor, long spot)
        {
            RunWorld world = _candidate.World;
            decimal x = RunCampSafety.ContactX(world: world, survivor: survivor);
            return Math.Abs(value: x - spot) <= Reach(world: world)
                    && RunCampTerritory.Passable(world: world, fromX: x, toX: spot)
                    && RunCampSafety.RouteClear(world: world, from: x, to: spot);
        }

        /// <summary>
        /// Ends a search with one draw. A find goes into the carried storage, or the largest smaller amount of it
        /// that fits, and its new items join the cargo.
        /// </summary>
        private void Draw(CampActivity activity)
        {
            (string itemId, int quantity)? found = ForageRandom.Find(settings: _settings,
                    seed: _candidate.Camp.Works.ForageSeed, counter: _draws);
            _draws = ForageRandom.Next(counter: _draws);
            if (found is not { } find)
            {
                return;
            }

            for (int quantity = find.quantity; quantity > 0; quantity--)
            {
                if (Placed(activity: activity, itemId: find.itemId, quantity: quantity) is { } placed)
                {
                    Carry(activity: activity, placed: placed);
                    return;
                }
            }
        }

        /// <summary>
        /// Places the amount in the carried storage and adds it only to stacks of the cargo, so a find never joins
        /// the own food of the survivor. Null when it does not fit in whole.
        /// </summary>
        private RunInventory? Placed(CampActivity activity, string itemId, int quantity)
        {
            try
            {
                return RunStash.PlaceNewCarried(inventory: _inventory, definitions: _definitions,
                        population: _candidate.Population, survivorId: activity.SurvivorId, definitionId: itemId,
                        quantity: quantity, topUp: activity.Cargo);
            }
            catch (OverflowException)
            {
                return null;
            }
        }

        private void Carry(CampActivity activity, RunInventory placed)
        {
            var cargo = activity.Cargo.ToBuilder();
            for (long id = _inventory.NextItemId; id < placed.NextItemId; id++)
            {
                cargo.Add(item: id);
            }

            _inventory = placed;
            _people = _people.WithActivity(activity: new CampActivity(survivorId: activity.SurvivorId,
                    kind: activity.Kind, targetId: activity.TargetId, stage: activity.Stage, reason: activity.Reason,
                    cargo: cargo.ToImmutable(), decidedAt: activity.DecidedAt));
        }
    }
}

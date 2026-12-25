using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The works section of the camp: its first state, its slot in the camp step, its reconcile at every publication,
/// its saved form and its restore check. The slot is a row of passes, one line each, and each pass takes the
/// bundle and gives it back: the bell, then the sawmills, then the workshops, then the search of the foragers.
/// </summary>
internal static class RunCampWorks
{
    /// <summary>Gives the empty works section of a new run, with the forage seed made from its session key.</summary>
    internal static CampWorksState Initial(string sessionKey)
    {
        return new CampWorksState(alarm: null, borrowers: [], stores: [], benches: [], trips: [],
                forageSeed: ForageRandom.Seed(sessionKey: sessionKey), forageDraws: 0);
    }

    /// <summary>
    /// Runs the works slot of the camp step, after the site orders and before the resources, the guards and the
    /// people. The same bundle comes back when no pass changed anything.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        candidate = AlarmWatch.Advance(candidate: candidate, interval: interval);
        candidate = CampSawmill.Advance(candidate: candidate, interval: interval);
        candidate = BenchWork.Advance(candidate: candidate, interval: interval);
        candidate = ForageSearch.Advance(candidate: candidate, interval: interval);
        return candidate;
    }

    /// <summary>
    /// Applies the publish-time pruning: the list of borrowers keeps only the ids of survivors that live and are not
    /// hostile, so a borrower that died leaves the list at that publication, and the trip of a forager that died goes
    /// the same way. The alarm and the stores of the sawmills are not touched, and neither is a bench, because it
    /// names no survivor and no item. The same state comes back when nothing changes.
    /// </summary>
    internal static CampWorksState Reconcile(CampWorksState state, RunPopulation population, RunInventory inventory,
            RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        return state.WithBorrowers(borrowers: [.. state.Borrowers.Where(predicate: id =>
                Lives(population: population, id: id))])
                .WithForage(trips: [.. state.Trips.Where(predicate: trip =>
                        Lives(population: population, id: trip.SurvivorId))], forageDraws: state.ForageDraws);
    }

    internal static CampWorksData Capture(CampWorksState state)
    {
        return new CampWorksData
        {
            Alarm = state.Alarm is null ? null
                    : new CampAlarmData { RungAt = state.Alarm.RungAt, QuietSince = state.Alarm.QuietSince },
            Borrowers = [.. state.Borrowers],
            Stores = [.. state.Stores.Select(selector: row => new SawmillStoreData
            {
                Id = row.Id, Wood = row.Wood, WorkMilliseconds = row.WorkMilliseconds,
            })],
            Benches = [.. state.Benches.Select(selector: row => new WorkshopBenchData
            {
                SiteId = row.SiteId, Wood = row.Wood, Queue = [.. row.Queue], Work = row.Work,
                Products = [.. row.Products.Select(selector: product => new FinishedRecipeData
                {
                    ProductId = product.ProductId, Quantity = product.Quantity,
                })],
            })],
            QueueMoves = state.QueueMoves,
            Trips = [.. state.Trips.OrderBy(keySelector: row => row.SurvivorId, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new ForageTripData
                    {
                        SurvivorId = row.SurvivorId, X = row.X, WorkMilliseconds = row.WorkMilliseconds,
                    })],
            ForageSeed = state.ForageSeed,
            ForageDraws = state.ForageDraws,
        };
    }

    internal static CampWorksState Restore(CampWorksData data)
    {
        return new CampWorksState(
                alarm: data.Alarm is null ? null
                        : new CampAlarm(rungAt: data.Alarm.RungAt, quietSince: data.Alarm.QuietSince),
                borrowers: [.. data.Borrowers],
                stores: [.. data.Stores.Select(selector: row => new SawmillStore(id: row.Id, wood: row.Wood,
                        workMilliseconds: row.WorkMilliseconds))],
                benches: [.. data.Benches.Select(selector: row => new WorkshopBench(siteId: row.SiteId,
                        wood: row.Wood, queue: [.. row.Queue], work: row.Work,
                        products: [.. row.Products.Select(selector: product => new FinishedRecipe(
                                productId: product.ProductId, quantity: product.Quantity))]))],
                trips: [.. data.Trips.Select(selector: row => new ForageTrip(survivorId: row.SurvivorId, x: row.X,
                        workMilliseconds: row.WorkMilliseconds))],
                forageSeed: data.ForageSeed, forageDraws: data.ForageDraws)
        {
            QueueMoves = data.QueueMoves,
        };
    }

    /// <summary>
    /// Validates the restored works section. No check compares a saved number with a balance number of today: what
    /// only disagrees with today's numbers is accepted, and the step brings it into line without a loss
    /// (specification 11.2). Problem WORKS_ALARM: there is no alarm, or the time of the ring lies
    /// from 0 to the elapsed time of the run and the quiet time is null or lies from the ring to the elapsed time.
    /// Problem WORKS_BORROWER: every id of the list is a valid id, the ids are strictly ascending in ordinal
    /// order, so none is named twice, and each names a survivor of the run that lives and is not hostile.
    /// Problem SAWMILL_STORE: see <see cref="CampSawmill.Validate"/>. Problem WORKSHOP_BENCH: see
    /// <see cref="BenchWork.Validate"/>. Problems FORAGE_RANDOM and FORAGE_TRIP: see
    /// <see cref="ForageSearch.Validate"/>.
    /// </summary>
    internal static void Validate(RunPublication root, CampWorksState state)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: state);
        long elapsed = root.ElapsedMilliseconds;
        RunCamp.Require(valid: state.Alarm is not { } alarm || (alarm.RungAt >= 0 && alarm.RungAt <= elapsed
                && (alarm.QuietSince is not { } quiet || (quiet >= alarm.RungAt && quiet <= elapsed))),
                problem: "WORKS_ALARM");
        ImmutableArray<string> ids = state.Borrowers;
        RunCamp.Require(valid: !ids.IsDefault && Enumerable.Range(start: 0, count: ids.Length).All(predicate: index =>
                RunCamp.ValidId(id: ids[index])
                        && (index == 0 || string.CompareOrdinal(strA: ids[index - 1], strB: ids[index]) < 0)
                        && Lives(population: root.Population, id: ids[index])), problem: "WORKS_BORROWER");
        CampSawmill.Validate(root: root, state: state);
        BenchWork.Validate(root: root, state: state);
        ForageSearch.Validate(root: root, state: state);
    }

    private static bool Lives(RunPopulation population, string id)
    {
        return population.Survivors.Any(predicate: survivor => !survivor.Hostile && survivor.Health > 0
                && StringComparer.Ordinal.Equals(x: survivor.Id, y: id));
    }
}

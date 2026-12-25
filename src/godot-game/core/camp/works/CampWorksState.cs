using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The works section of the camp state: what the buildings of the camp do beyond standing. Today it holds the bell
/// of the main building, the wood stores of the sawmills, the benches of the workshops and the forage trips.
/// <para>
/// <see cref="Borrowers"/> lists the survivors that took a weapon from the stash on the bell and have not settled
/// with the stash yet. A survivor whose try to take failed is listed too, so that it does not walk to the stash
/// again. During an alarm nobody leaves the list but the dead. After the alarm a survivor stays in it as long as
/// it carries something that is gear of another job and not of its own.
/// </para>
/// <para>
/// <see cref="Stores"/> has one row for each sawmill with wood in its store or work toward the next wood. The state
/// does not sort the rows: <see cref="CampSawmill"/> keeps them in order and drops the empty ones.
/// </para>
/// <para>
/// <see cref="Benches"/> has one row for each workshop whose bench is not empty. <see cref="WorkshopBench.Put"/>
/// keeps the rows in order. <see cref="QueueMoves"/> changes each time products leave a queue. Only then an entry
/// gets another place, so a place and this number together name one entry and never another one of the same product.
/// </para>
/// <para>
/// <see cref="Trips"/> has one row for each survivor on a forage trip. <see cref="ForageSeed"/> and
/// <see cref="ForageDraws"/> decide the next draw of <see cref="ForageRandom"/>. The seed never changes in a run.
/// </para>
/// </summary>
internal sealed record CampWorksState
{
    /// <summary>
    /// The first number that <see cref="QueueMoves"/> does not reach: it begins at 0 again there. A guest accepts no
    /// higher number in a Works row.
    /// </summary>
    internal const int QueueMovesEnd = 100_000_000;

    internal CampWorksState(CampAlarm? alarm, ImmutableArray<string> borrowers, ImmutableArray<SawmillStore> stores,
            ImmutableArray<WorkshopBench> benches, ImmutableArray<ForageTrip> trips, int forageSeed, long forageDraws)
    {
        Alarm = alarm;
        Borrowers = borrowers.IsDefault ? [] : borrowers;
        Stores = stores.IsDefault ? [] : stores;
        Benches = benches.IsDefault ? [] : benches;
        Trips = trips.IsDefault ? [] : trips;
        ForageSeed = forageSeed;
        ForageDraws = forageDraws;
    }

    /// <summary>Gets the running alarm, or null when no alarm is active.</summary>
    internal CampAlarm? Alarm { get; init; }

    /// <summary>Gets the ids of the borrowers in ordinal order, each once.</summary>
    internal ImmutableArray<string> Borrowers { get; init; }

    /// <summary>Gets the stores of the sawmills in ordinal order of their ids, each once and none empty.</summary>
    internal ImmutableArray<SawmillStore> Stores { get; init; }

    /// <summary>Gets the benches of the workshops in ordinal order of their ids, each once and none empty.</summary>
    internal ImmutableArray<WorkshopBench> Benches { get; init; }

    /// <summary>
    /// Gets how often products left a queue of a workshop in this run: finished, taken back, or lost with the
    /// workshop. Products that leave in one publication count once.
    /// </summary>
    internal int QueueMoves { get; init; }

    /// <summary>Gets the forage trips in ordinal order of their survivors, at most one for each.</summary>
    internal ImmutableArray<ForageTrip> Trips { get; init; }

    /// <summary>Gets the seed of all forage draws of this run.</summary>
    internal int ForageSeed { get; init; }

    /// <summary>Gets how many forage draws the run has used: started trips and finished searches.</summary>
    internal long ForageDraws { get; init; }

    /// <summary>Gives the state with this alarm; the same instance when the alarm is equal.</summary>
    internal CampWorksState WithAlarm(CampAlarm? alarm)
    {
        return Equals(objA: Alarm, objB: alarm) ? this : this with { Alarm = alarm };
    }

    /// <summary>Gives the state with these borrowers; the same instance when the ids are equal in order.</summary>
    internal CampWorksState WithBorrowers(ImmutableArray<string> borrowers)
    {
        return Borrowers.SequenceEqual(second: borrowers, comparer: StringComparer.Ordinal)
                ? this : this with { Borrowers = borrowers };
    }

    /// <summary>Gives the state with these stores; the same instance when the rows are equal in order.</summary>
    internal CampWorksState WithStores(ImmutableArray<SawmillStore> stores)
    {
        return Stores.SequenceEqual(second: stores) ? this : this with { Stores = stores };
    }

    /// <summary>Gives the state with these benches; the same instance when the rows are equal in order.</summary>
    internal CampWorksState WithBenches(ImmutableArray<WorkshopBench> benches)
    {
        return Benches.SequenceEqual(second: benches) ? this : this with { Benches = benches };
    }

    /// <summary>Gives the state with these trips and this counter; the same instance when both are equal.</summary>
    internal CampWorksState WithForage(ImmutableArray<ForageTrip> trips, long forageDraws)
    {
        return ForageDraws == forageDraws && Trips.SequenceEqual(second: trips) ? this
                : this with { Trips = trips, ForageDraws = forageDraws };
    }
}

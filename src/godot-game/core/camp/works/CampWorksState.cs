using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The works section of the camp state: what the buildings of the camp do beyond standing. Today it holds the bell
/// of the main building, the wood stores of the sawmills and the benches of the workshops. The foraging trips add
/// their trips here, as one more member with its own copy method.
/// <para>
/// <see cref="Borrowers"/> lists the survivors that took a weapon from the stash on the bell and have not settled
/// with the stash yet. A survivor whose try to take failed is listed too, so that it does not walk to the stash
/// again. During an alarm nobody leaves the list but the dead. After the alarm a survivor stays in it as long as
/// it carries something that is gear of another job and not of its own. A workshop master whose old gear leaves no
/// room for the goods of the workshop joins the list too, so that the same pass brings that gear to the stash.
/// </para>
/// <para>
/// <see cref="Stores"/> has one row for each sawmill with wood in its store or work toward the next wood. The state
/// does not sort the rows: <see cref="CampSawmill"/> keeps them in order and drops the empty ones.
/// </para>
/// <para>
/// <see cref="Benches"/> has one row for each workshop whose bench is not empty. <see cref="WorkshopBench.Put"/>
/// keeps the rows in order.
/// </para>
/// </summary>
internal sealed record CampWorksState
{
    internal CampWorksState(CampAlarm? alarm, ImmutableArray<string> borrowers, ImmutableArray<SawmillStore> stores,
            ImmutableArray<WorkshopBench> benches)
    {
        Alarm = alarm;
        Borrowers = borrowers.IsDefault ? [] : borrowers;
        Stores = stores.IsDefault ? [] : stores;
        Benches = benches.IsDefault ? [] : benches;
    }

    /// <summary>Gets the running alarm, or null when no alarm is active.</summary>
    internal CampAlarm? Alarm { get; init; }

    /// <summary>Gets the ids of the borrowers in ordinal order, each once.</summary>
    internal ImmutableArray<string> Borrowers { get; init; }

    /// <summary>Gets the stores of the sawmills in ordinal order of their ids, each once and none empty.</summary>
    internal ImmutableArray<SawmillStore> Stores { get; init; }

    /// <summary>Gets the benches of the workshops in ordinal order of their ids, each once and none empty.</summary>
    internal ImmutableArray<WorkshopBench> Benches { get; init; }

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
}

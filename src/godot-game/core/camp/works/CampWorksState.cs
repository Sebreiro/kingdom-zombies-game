using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The works section of the camp state: what the buildings of the camp do beyond standing. Today it holds the bell
/// of the main building. The sawmill, the workshop and the foraging trips add their stores, their bench and their
/// trips here, each as one more member with its own copy method.
/// <para>
/// <see cref="Borrowers"/> lists the survivors that took a weapon from the stash on the bell and have not settled
/// with the stash yet. A survivor whose try to take failed is listed too, so that it does not walk to the stash
/// again. During an alarm nobody leaves the list but the dead. After the alarm a survivor stays in it as long as
/// it carries something that is gear of another job and not of its own.
/// </para>
/// </summary>
internal sealed record CampWorksState
{
    internal CampWorksState(CampAlarm? alarm, ImmutableArray<string> borrowers)
    {
        Alarm = alarm;
        Borrowers = borrowers.IsDefault ? [] : borrowers;
    }

    /// <summary>Gets the running alarm, or null when no alarm is active.</summary>
    internal CampAlarm? Alarm { get; init; }

    /// <summary>Gets the ids of the borrowers in ordinal order, each once.</summary>
    internal ImmutableArray<string> Borrowers { get; init; }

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
}

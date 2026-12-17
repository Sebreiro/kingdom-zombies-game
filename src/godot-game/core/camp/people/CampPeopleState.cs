using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Camp.People;

internal sealed record CampPeopleState
{
    internal CampPeopleState(long nextRecruitOrdinal, ImmutableArray<CampActivity> activities,
            ImmutableArray<CampIntent> intents, ImmutableArray<CampReservation> reservations,
            ImmutableArray<string> jobChanges)
    {
        NextRecruitOrdinal = nextRecruitOrdinal;
        Activities = activities;
        Intents = intents;
        Reservations = reservations;
        JobChanges = jobChanges;
    }

    internal long NextRecruitOrdinal { get; }
    internal ImmutableArray<CampActivity> Activities { get; }
    internal ImmutableArray<CampIntent> Intents { get; }
    internal ImmutableArray<CampReservation> Reservations { get; }

    /// <summary>
    /// Gets the survivors, in ordinal ID order, whose accepted job change still owes the stash their collected
    /// cargo and obsolete role gear; only the ChangeRole commit writes an entry and only Roles clears one.
    /// </summary>
    internal ImmutableArray<string> JobChanges { get; }

    internal CampPeopleState WithActivities(ImmutableArray<CampActivity> activities)
    {
        return new CampPeopleState(nextRecruitOrdinal: NextRecruitOrdinal, activities: activities, intents: Intents,
                reservations: Reservations, jobChanges: JobChanges);
    }

    internal CampPeopleState WithIntents(ImmutableArray<CampIntent> intents)
    {
        return new CampPeopleState(nextRecruitOrdinal: NextRecruitOrdinal, activities: Activities, intents: intents,
                reservations: Reservations, jobChanges: JobChanges);
    }

    /// <summary>Replaces the job-change marker list.</summary>
    internal CampPeopleState WithJobChanges(ImmutableArray<string> jobChanges)
    {
        return new CampPeopleState(nextRecruitOrdinal: NextRecruitOrdinal, activities: Activities, intents: Intents,
                reservations: Reservations, jobChanges: jobChanges);
    }

    /// <summary>Finds the survivor's single activity record, or null.</summary>
    internal CampActivity? ActivityOf(string survivorId)
    {
        return Activities.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(x: row.SurvivorId,
                y: survivorId));
    }

    /// <summary>Replaces or adds the survivor's activity record; the same state when nothing changes.</summary>
    internal CampPeopleState WithActivity(CampActivity activity)
    {
        CampActivity? previous = ActivityOf(survivorId: activity.SurvivorId);
        if (previous == activity)
        {
            return this;
        }

        ImmutableArray<CampActivity> rows = previous is null ? Activities.Add(item: activity)
                : Activities.Replace(oldValue: previous, newValue: activity);
        return WithActivities(activities: [.. rows.OrderBy(keySelector: row => row.SurvivorId,
                comparer: StringComparer.Ordinal)]);
    }

    /// <summary>Sets the survivor's camp intent; direction 0 removes the row.</summary>
    internal CampPeopleState WithIntent(string survivorId, int direction)
    {
        CampIntent? previous = Intents.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(
                x: row.SurvivorId, y: survivorId));
        if (previous?.Direction == direction || previous is null && direction == 0)
        {
            return this;
        }

        ImmutableArray<CampIntent> rows = previous is null ? Intents : Intents.Remove(item: previous);
        if (direction != 0)
        {
            rows = [.. rows.Add(item: new CampIntent(survivorId: survivorId, direction: direction))
                    .OrderBy(keySelector: row => row.SurvivorId, comparer: StringComparer.Ordinal)];
        }

        return WithIntents(intents: rows);
    }

    /// <summary>Releases every reservation the survivor holds; the same state when it holds none.</summary>
    internal CampPeopleState Release(string survivorId)
    {
        if (!Reservations.Any(predicate: row => StringComparer.Ordinal.Equals(x: row.SurvivorId, y: survivorId)))
        {
            return this;
        }

        return new CampPeopleState(nextRecruitOrdinal: NextRecruitOrdinal, activities: Activities, intents: Intents,
                reservations: Reservations.RemoveAll(match: row => StringComparer.Ordinal.Equals(
                        x: row.SurvivorId, y: survivorId)), jobChanges: JobChanges);
    }

    /// <summary>
    /// Adds the survivor's reservation of the item, keeping reservations ordered by item ID, then survivor ID
    /// (ordinal).
    /// </summary>
    internal CampPeopleState Reserve(long itemId, string survivorId, int quantity)
    {
        return WithReservations(reservations: [.. Reservations.Add(item: new CampReservation(itemId: itemId,
                survivorId: survivorId, quantity: quantity)).OrderBy(keySelector: row => row.ItemId)
                .ThenBy(keySelector: row => row.SurvivorId, comparer: StringComparer.Ordinal)]);
    }

    /// <summary>Removes the survivor's reservation of the item; the same state when it holds none.</summary>
    internal CampPeopleState Unreserve(string survivorId, long itemId)
    {
        return !Reservations.Any(predicate: row => Holds(row: row, survivorId: survivorId, itemId: itemId)) ? this
                : WithReservations(reservations: Reservations.RemoveAll(match: row => Holds(row: row,
                        survivorId: survivorId, itemId: itemId)));
    }

    /// <summary>Gets the survivor's reservations in item ID order.</summary>
    internal ImmutableArray<CampReservation> ReservedBy(string survivorId)
    {
        return [.. Reservations.Where(predicate: row => StringComparer.Ordinal.Equals(x: row.SurvivorId,
                y: survivorId)).OrderBy(keySelector: row => row.ItemId)];
    }

    /// <summary>Replaces the reservation rows.</summary>
    internal CampPeopleState WithReservations(ImmutableArray<CampReservation> reservations)
    {
        return new CampPeopleState(nextRecruitOrdinal: NextRecruitOrdinal, activities: Activities, intents: Intents,
                reservations: reservations, jobChanges: JobChanges);
    }

    private static bool Holds(CampReservation row, string survivorId, long itemId)
    {
        return row.ItemId == itemId && StringComparer.Ordinal.Equals(x: row.SurvivorId, y: survivorId);
    }
}

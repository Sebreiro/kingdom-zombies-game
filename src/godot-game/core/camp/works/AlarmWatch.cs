using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The alarm pass of the works slot (specification 17.9, Bell). It times the alarm and ends it; it rings nothing.
/// <para>
/// A hostile is near when it stands inside the camp or within the threat range of a camp border. While one is
/// near, the alarm has no quiet time. When none is near, the quiet time starts at the end of that step. When the
/// quiet time has lasted the calm time without a break, the alarm ends by itself. Both numbers are content of the
/// alarm settings.
/// </para>
/// <para>
/// The end is one commit: every Mustering record becomes Idle with its cargo, also the record of a survivor that a
/// player controls, the alarm is gone, and the event AlarmEnded is written. A Defending record stays: the safety
/// rules end it in the people slot of the same step. It only loses the note that its survivor answered the bell
/// (<see cref="AlarmDuty.Answered"/>), so a survivor that a player controls does not take the note into the next
/// alarm. The end sets no mark and moves no item. The return pass runs after it, in that step and in every step
/// without an alarm, as long as somebody is listed as a borrower.
/// </para>
/// </summary>
internal static class AlarmWatch
{
    /// <summary>
    /// Is true when some hostile stands from the left camp border minus the threat range to the right camp border
    /// plus it. A hostile inside the camp counts.
    /// </summary>
    internal static bool Threatened(RunWorld world, RunDefinitions definitions)
    {
        (long left, long right) = world.CampBorders;
        long range = definitions.Camp.Buildings.Alarm.ThreatRangeSubunits;
        return world.Hostiles.Any(predicate: hostile => hostile.Contact.X >= left - range
                && hostile.Contact.X <= right + range);
    }

    /// <summary>
    /// Runs the alarm pass: it clears, starts or checks the quiet time of a running alarm and ends the alarm after
    /// the calm time. Then, when no alarm is active and somebody is listed as a borrower, it runs the return pass,
    /// also in the step in which the alarm ends. The same bundle comes back when nothing changed.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        CampBundle result = candidate.Camp.Works.Alarm is { } alarm
                ? Timed(candidate: candidate, interval: interval, alarm: alarm) : candidate;
        CampWorksState works = result.Camp.Works;
        return works.Alarm is null && !works.Borrowers.IsEmpty
                ? AlarmReturn.Advance(candidate: result, interval: interval) : result;
    }

    private static CampBundle Timed(CampBundle candidate, CampInterval interval, CampAlarm alarm)
    {
        AlarmSettings settings = interval.Definitions.Camp.Buildings.Alarm;
        if (Threatened(world: candidate.World, definitions: interval.Definitions))
        {
            return Kept(candidate: candidate, alarm: new CampAlarm(rungAt: alarm.RungAt, quietSince: null));
        }

        if (alarm.QuietSince is not { } quiet)
        {
            return Kept(candidate: candidate, alarm: new CampAlarm(rungAt: alarm.RungAt, quietSince: interval.Now));
        }

        return interval.Now - quiet >= settings.CalmMilliseconds
                ? Ended(candidate: candidate, interval: interval) : candidate;
    }

    private static CampBundle Kept(CampBundle candidate, CampAlarm alarm)
    {
        RunCamp camp = candidate.Camp.WithWorks(works: candidate.Camp.Works.WithAlarm(alarm: alarm));
        return ReferenceEquals(objA: camp, objB: candidate.Camp) ? candidate : candidate.WithCamp(camp: camp);
    }

    /// <summary>
    /// Ends the alarm in one commit: every Mustering record becomes Idle with its cargo and its decision time and
    /// loses its walk, a Defending record loses the note of the bell, the alarm is gone, the borrowers stay listed,
    /// and the event AlarmEnded is written at the end of the step with the main building as its subject.
    /// </summary>
    private static CampBundle Ended(CampBundle candidate, CampInterval interval)
    {
        CampPeopleState people = candidate.Camp.People;
        ImmutableArray<CampActivity> mustering = [.. people.Activities.Where(predicate: activity =>
                activity.Kind == CampActivityKind.Mustering)];
        foreach (CampActivity activity in mustering)
        {
            people = people.WithActivity(activity: new CampActivity(survivorId: activity.SurvivorId,
                    kind: CampActivityKind.Idle, targetId: null, stage: 0, reason: null, cargo: activity.Cargo,
                    decidedAt: activity.DecidedAt)).WithIntent(survivorId: activity.SurvivorId, direction: 0);
        }

        foreach (CampActivity activity in people.Activities.Where(predicate: activity =>
                activity is { Kind: CampActivityKind.Defending, Stage: AlarmDuty.Answered }))
        {
            people = people.WithActivity(activity: new CampActivity(survivorId: activity.SurvivorId,
                    kind: activity.Kind, targetId: activity.TargetId, stage: 0, reason: activity.Reason,
                    cargo: activity.Cargo, decidedAt: activity.DecidedAt));
        }

        return candidate.WithCamp(camp: candidate.Camp.WithPeople(people: people)
                .WithWorks(works: candidate.Camp.Works.WithAlarm(alarm: null))
                .WithEvent(kind: CampEventKind.AlarmEnded, at: interval.Now, subject: RunCampSites.MainId));
    }
}

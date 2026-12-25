using System;
using System.Collections.Immutable;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The one table that says for which job an activity record has an owner: a duty or a rule that goes on with the
/// record or ends it. A record without an owner would leave its survivor standing where it is, or walking on, for
/// ever. So the policy asks this table before the duties of the jobs, and such a record becomes Idle.
/// <para>
/// Nothing is lost: the goods stay on the Idle record, and the hauling duty brings them to the stash by day and the
/// night shelter does it at night, for every job. A job change ends the running work itself
/// (<see cref="CampWorkStop"/>), so the table is the net below it, also for a saved run with a record that the game
/// never writes. A new kind of record that only some jobs go on with needs a line here.
/// </para>
/// </summary>
internal static class RecordOwner
{
    /// <summary>
    /// Gives the Idle record of a survivor whose job does not own its record: the goods are kept, the reservations
    /// are released and the walk ends. Null when the record has an owner. It decides on every step, also on a step
    /// of no length. A flight has an owner while its survivor flees (<see cref="HandGoods.Flees"/>), so the flight of a
    /// guard ends here when it can fight again.
    /// </summary>
    internal static CampPolicyOutcome? Decide(CampPolicyContext context, RunSurvivor survivor, CampActivity activity)
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        CampBundle bundle = context.Candidate;
        RunDefinitions definitions = context.Interval.Definitions;
        bool owned = activity.Kind == CampActivityKind.Fleeing
                ? HandGoods.Flees(inventory: bundle.Inventory, definitions: definitions, survivor: survivor,
                        activity: activity)
                : Owned(definitions: definitions, survivor: survivor, kind: activity.Kind,
                        marked: RunCampPeople.Changing(state: bundle.Camp.People, survivorId: survivor.Id));
        if (owned)
        {
            return null;
        }

        RunCamp camp = bundle.Camp.WithPeople(people: bundle.Camp.People.Release(survivorId: survivor.Id));
        return new CampPolicyOutcome(
                candidate: ReferenceEquals(objA: camp, objB: bundle.Camp) ? bundle : bundle.WithCamp(camp: camp),
                activity: new CampActivity(survivorId: survivor.Id, kind: CampActivityKind.Idle, targetId: null,
                        stage: 0, reason: null, cargo: activity.Cargo, decidedAt: activity.DecidedAt),
                targetX: null, reachSubunits: 0);
    }

    /// <summary>
    /// Is true when the job of the survivor owns a record of this kind. <paramref name="marked"/> says whether a job
    /// change is under way: then the role duty owns the walk to the stash and the deposit. A kind without a line has
    /// an owner for every job.
    /// </summary>
    private static bool Owned(RunDefinitions definitions, RunSurvivor survivor, CampActivityKind kind, bool marked)
    {
        ImmutableArray<string> work = definitions.Camp.Jobs.TryGetRole(id: survivor.Role, role: out JobRole? role)
                ? role.Work : [];
        return kind switch
        {
            CampActivityKind.Gathering => Has(work: work, word: JobWork.GatherFood),
            CampActivityKind.Foraging => Has(work: work, word: JobWork.Forage),
            CampActivityKind.Hunting => Has(work: work, word: JobWork.Hunt),
            CampActivityKind.Sawing => Has(work: work, word: JobWork.SawWood),
            CampActivityKind.Crafting => Has(work: work, word: JobWork.Craft),
            CampActivityKind.Delivering => Has(work: work, word: JobWork.GatherFood)
                    || Has(work: work, word: JobWork.Hunt) || Has(work: work, word: JobWork.SawWood),
            CampActivityKind.Building
                    or CampActivityKind.Repairing
                    or CampActivityKind.Clearing => BuildDuty.Worker(definitions: definitions, survivor: survivor),
            CampActivityKind.Returning => marked || Has(work: work, word: JobWork.IdleHauling)
                    || BuildDuty.Worker(definitions: definitions, survivor: survivor),
            CampActivityKind.Depositing => marked,
            CampActivityKind.Retreating => RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role),
            _ => true,
        };
    }

    private static bool Has(ImmutableArray<string> work, string word)
    {
        return work.Contains(item: word, equalityComparer: StringComparer.Ordinal);
    }
}

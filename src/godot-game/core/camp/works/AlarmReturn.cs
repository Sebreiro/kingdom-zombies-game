using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The return pass of the borrower list (specification 17.9, Bell). It runs in the works slot of every step
/// without an alarm, as long as somebody is listed. Only a survivor that took a weapon on the bell brings one
/// back. What it owes the stash is what the job change flow of the role duty would put back: everything it carries
/// that is gear of another job and not of its own.
/// <para>
/// A survivor that owes nothing leaves the list. A survivor that owes something gets the job change mark, and its
/// running work ends, as soon as the stash would take one of these things; the role duty then walks it to the
/// stash and puts the things back, before shelter at night and before work by day.
/// </para>
/// <para>
/// A return that the stash cannot take never stops work. The survivor does not walk to a stash that cannot take
/// the weapon and does not wait there: the mark is set only after a trial of the deposit, and it is taken away as
/// soon as the trial fails. The survivor keeps the weapon and goes to work or to shelter with it. On the first
/// step on which the stash can take the weapon the mark comes back. Until then the survivor stays listed and takes
/// no second weapon. A survivor that a player controls is left alone until the player leaves it. This pass moves
/// no item.
/// </para>
/// </summary>
internal static class AlarmReturn
{
    /// <summary>
    /// Gives the ids of the borrower list, in their order, whose survivor lives and still carries something it
    /// owes the stash. The same array comes back when all stay.
    /// </summary>
    internal static ImmutableArray<string> Carriers(RunCamp camp, RunPopulation population, RunInventory inventory,
            RunDefinitions definitions)
    {
        ImmutableArray<string> listed = camp.Works.Borrowers;
        ImmutableArray<string> kept = [.. listed.Where(predicate: id => Find(population: population, id: id)
                is { } survivor && !Owed(people: camp.People, inventory: inventory, definitions: definitions,
                        survivor: survivor).IsEmpty)];
        return kept.Length == listed.Length ? listed : kept;
    }

    /// <summary>
    /// Runs the return pass: for each listed survivor, in list order, one rule at most. Done: it owes nothing and
    /// leaves the list. Start: no player controls it, it has no mark and the stash would take a thing it owes now,
    /// so it gets the mark and its running work ends. Refused: no player controls it, it has the mark and the stash
    /// would take nothing it owes now, so the mark goes and a walk to the stash or a stay at it becomes Idle. Else
    /// nothing changes. The same bundle comes back when nothing changed.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        RunDefinitions definitions = interval.Definitions;
        ImmutableArray<string> listed = candidate.Camp.Works.Borrowers;
        ImmutableArray<string>.Builder kept = ImmutableArray.CreateBuilder<string>(initialCapacity: listed.Length);
        CampPeopleState people = candidate.Camp.People;
        foreach (string id in listed)
        {
            RunSurvivor? survivor = Find(population: candidate.Population, id: id);
            ImmutableArray<long> owed = survivor is null ? [] : Owed(people: people,
                    inventory: candidate.Inventory, definitions: definitions, survivor: survivor);
            if (survivor is null || owed.IsEmpty)
            {
                continue;
            }

            kept.Add(item: id);
            if (!candidate.Population.Leased(survivorId: id))
            {
                people = Settled(people: people, definitions: definitions, survivor: survivor,
                        takes: Takes(inventory: candidate.Inventory, definitions: definitions, owed: owed));
            }
        }

        RunCamp camp = candidate.Camp.WithPeople(people: people).WithWorks(works: candidate.Camp.Works
                .WithBorrowers(borrowers: kept.Count == listed.Length ? listed : kept.ToImmutable()));
        return ReferenceEquals(objA: camp, objB: candidate.Camp) ? candidate : candidate.WithCamp(camp: camp);
    }

    private static RunSurvivor? Find(RunPopulation population, string id)
    {
        return population.Survivors.FirstOrDefault(predicate: survivor => !survivor.Hostile && survivor.Health > 0
                && StringComparer.Ordinal.Equals(x: survivor.Id, y: id));
    }

    /// <summary>
    /// Lists what the survivor owes the stash: what the role duty lists as gear of another job for it, asked with
    /// its record, or with an Idle record without cargo when it has none.
    /// </summary>
    private static ImmutableArray<long> Owed(CampPeopleState people, RunInventory inventory,
            RunDefinitions definitions, RunSurvivor survivor)
    {
        return RoleDuty.Obsolete(inventory: inventory, definitions: definitions, survivor: survivor,
                activity: people.ActivityOf(survivorId: survivor.Id) ?? new CampActivity(survivorId: survivor.Id,
                        kind: CampActivityKind.Idle, targetId: null, stage: 0, reason: null, cargo: [],
                        decidedAt: null));
    }

    /// <summary>
    /// Is the trial of the deposit: true when the stash would take at least one of the owed things now. It is the
    /// very call that the deposit of the role duty makes, and its result is not kept.
    /// </summary>
    private static bool Takes(RunInventory inventory, RunDefinitions definitions, ImmutableArray<long> owed)
    {
        return owed.Any(predicate: id => inventory.PathTo(itemId: id) is { } path
                && RunStash.Deposit(inventory: inventory, definitions: definitions, expected: path) is not null);
    }

    /// <summary>
    /// Applies the start or the refusal to a survivor that no player controls. A mark that agrees with the trial
    /// stays as it is: the survivor walks to the stash or puts the things down there, or it works or sleeps with
    /// the weapon until the stash has room.
    /// </summary>
    private static CampPeopleState Settled(CampPeopleState people, RunDefinitions definitions, RunSurvivor survivor,
            bool takes)
    {
        if (RunCampPeople.Changing(state: people, survivorId: survivor.Id) == takes)
        {
            return people;
        }

        return takes
                ? CampWorkStop.End(state: RunCampPeople.WithJobChange(state: people, survivorId: survivor.Id),
                        survivorId: survivor.Id,
                        civilian: RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role))
                : Released(people: RunCampPeople.WithoutJobChange(state: people, survivorId: survivor.Id),
                        survivorId: survivor.Id);
    }

    /// <summary>
    /// Turns a refused borrower back: a Returning or Depositing record becomes Idle with its cargo and its
    /// decision time and loses its walk. Every other record stays, so a sleeper sleeps on.
    /// </summary>
    private static CampPeopleState Released(CampPeopleState people, string survivorId)
    {
        return people.ActivityOf(survivorId: survivorId) is
        {
            Kind: CampActivityKind.Returning or CampActivityKind.Depositing,
        } activity
                ? people.WithActivity(activity: new CampActivity(survivorId: survivorId,
                        kind: CampActivityKind.Idle, targetId: null, stage: 0, reason: null, cargo: activity.Cargo,
                        decidedAt: activity.DecidedAt)).WithIntent(survivorId: survivorId, direction: 0)
                : people;
    }
}

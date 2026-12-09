using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.People;

/// <summary>Holds the recruit counter, the single per-survivor activity record and the autonomous intents.</summary>
internal static class RunCampPeople
{
    internal static CampPeopleState Initial(RunDefinitions definitions)
    {
        return new CampPeopleState(nextRecruitOrdinal: checked(definitions.SurvivorCount + 1), activities: [],
                intents: [], reservations: [], jobChanges: []);
    }

    /// <summary>The people slot, last in the tick: the camp policy decides every unleased ordinary survivor.</summary>
    internal static RunCamp.Bundle Advance(RunCamp.Bundle candidate, RunCamp.Interval interval)
    {
        return RunCampPolicy.Decide(candidate: candidate, interval: interval);
    }

    /// <summary>
    /// Publish-time reconcile: a leased survivor loses its intent and reservations but keeps its activity, cargo and
    /// job-change marker, a dead survivor loses every row, the marker of a dead or vanished survivor is dropped,
    /// vanished cargo is pruned and invalid reservations are released, as are corpse and pile reservations of a
    /// survivor that is no longer Hunting or Hauling. The same instance comes back when no row changes.
    /// </summary>
    internal static CampPeopleState Reconcile(CampPeopleState state, RunPopulation population, RunInventory inventory,
            RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        var leased = population.Leases.Select(selector: lease => lease.SurvivorId)
                .ToHashSet(comparer: StringComparer.Ordinal);
        var dead = population.Survivors.Where(predicate: survivor => survivor.Health <= 0)
                .Select(selector: survivor => survivor.Id).ToHashSet(comparer: StringComparer.Ordinal);
        ImmutableArray<CampActivity> activities = [.. state.Activities
                .Where(predicate: row => !dead.Contains(item: row.SurvivorId))
                .Select(selector: row => Pruned(activity: row, inventory: inventory,
                        strict: leased.Contains(item: row.SurvivorId)))];
        ImmutableArray<CampIntent> intents = [.. state.Intents.Where(predicate: row =>
                !dead.Contains(item: row.SurvivorId) && !leased.Contains(item: row.SurvivorId))];
        var overReserved = state.Reservations.GroupBy(keySelector: row => row.ItemId)
                .Where(predicate: group => inventory.Find(itemId: group.Key) is not { } item
                        || group.Sum(selector: row => (long)row.Quantity) > item.Quantity)
                .Select(selector: group => group.Key).ToHashSet();
        ImmutableArray<CampReservation> reservations = [.. state.Reservations.Where(predicate: row =>
                !dead.Contains(item: row.SurvivorId) && !leased.Contains(item: row.SurvivorId)
                        && !overReserved.Contains(item: row.ItemId) && !Orphan(row: row, activities: activities,
                                inventory: inventory))];
        var living = population.Survivors.Where(predicate: survivor => survivor.Health > 0)
                .Select(selector: survivor => survivor.Id).ToHashSet(comparer: StringComparer.Ordinal);
        ImmutableArray<string> changes = [.. state.JobChanges.Where(predicate: living.Contains)];
        bool same = activities.Length == state.Activities.Length
                && activities.Zip(second: state.Activities).All(predicate: pair =>
                        ReferenceEquals(objA: pair.First, objB: pair.Second))
                && intents.Length == state.Intents.Length && reservations.Length == state.Reservations.Length
                && changes.Length == state.JobChanges.Length;
        return same ? state : new CampPeopleState(nextRecruitOrdinal: state.NextRecruitOrdinal, activities: activities,
                intents: intents, reservations: reservations, jobChanges: changes);
    }

    internal static FoundationHeldIntent? IntentFor(CampPeopleState state, string survivorId)
    {
        CampIntent? intent = state.Intents.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.SurvivorId, y: survivorId));
        return intent is null ? null : new FoundationHeldIntent(sequence: 0, direction: intent.Direction);
    }

    internal static CampPeopleData Capture(CampPeopleState state)
    {
        return new CampPeopleData
        {
            NextRecruitOrdinal = state.NextRecruitOrdinal,
            Activities = [.. state.Activities.OrderBy(keySelector: row => row.SurvivorId,
                    comparer: StringComparer.Ordinal).Select(selector: row => new CampActivityData
                    {
                        SurvivorId = row.SurvivorId, Kind = row.Kind, TargetId = row.TargetId, Stage = row.Stage,
                        Reason = row.Reason, Cargo = [.. row.Cargo.Order()], DecidedAt = row.DecidedAt,
                    })],
            Intents = [.. state.Intents.OrderBy(keySelector: row => row.SurvivorId, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new CampIntentData
                    {
                        SurvivorId = row.SurvivorId, Direction = row.Direction,
                    })],
            Reservations = [.. state.Reservations.OrderBy(keySelector: row => row.ItemId)
                    .ThenBy(keySelector: row => row.SurvivorId, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new CampReservationData
                    {
                        ItemId = row.ItemId, SurvivorId = row.SurvivorId, Quantity = row.Quantity,
                    })],
            JobChanges = [.. state.JobChanges.Order(comparer: StringComparer.Ordinal)],
        };
    }

    internal static CampPeopleState Restore(CampPeopleData data)
    {
        return new CampPeopleState(nextRecruitOrdinal: data.NextRecruitOrdinal,
                activities: [.. data.Activities.Select(selector: row => new CampActivity(survivorId: row.SurvivorId,
                        kind: row.Kind, targetId: row.TargetId, stage: row.Stage, reason: row.Reason,
                        cargo: [.. row.Cargo], decidedAt: row.DecidedAt))],
                intents: [.. data.Intents.Select(selector: row => new CampIntent(survivorId: row.SurvivorId,
                        direction: row.Direction))],
                reservations: [.. data.Reservations.Select(selector: row => new CampReservation(itemId: row.ItemId,
                        survivorId: row.SurvivorId, quantity: row.Quantity))],
                jobChanges: data.JobChanges is null ? default : [.. data.JobChanges]);
    }

    internal static ImmutableArray<CampPeopleRow> Rows(FoundationSession.RunPublication root)
    {
        return [.. root.Population.Ordinary()
                .Select(selector: survivor =>
                {
                    CampActivity? activity = root.Camp.People.Activities.FirstOrDefault(predicate: row =>
                            StringComparer.Ordinal.Equals(x: row.SurvivorId, y: survivor.Id));
                    RunPopulation.Lease? lease = root.Population.Leases.FirstOrDefault(predicate: row =>
                            StringComparer.Ordinal.Equals(x: row.SurvivorId, y: survivor.Id));
                    bool atMain = CampEconomyActions.AtMainBuilding(root: root, survivor: survivor);
                    return new CampPeopleRow(survivorId: survivor.Id, role: survivor.Role,
                            activity: activity?.Kind ?? CampActivityKind.Idle, targetId: activity?.TargetId,
                            reason: activity?.Reason, atMainBuilding: atMain, controllerSlot: lease?.Slot);
                })];
    }

    /// <summary>Exposes the derived header counts (D-09); an overflowing fireside is reported unclamped.</summary>
    internal static CampPeopleLimits? Capacity(FoundationSession.RunPublication root)
    {
        return Counts(root: root);
    }

    /// <summary>Takes the next canonical recruit ID and advances the persisted counter (checked).</summary>
    internal static (string id, CampPeopleState state) NextRecruit(CampPeopleState state)
    {
        return (RunPopulation.SurvivorId(ordinal: state.NextRecruitOrdinal), new CampPeopleState(
                nextRecruitOrdinal: checked(state.NextRecruitOrdinal + 1), activities: state.Activities,
                intents: state.Intents, reservations: state.Reservations, jobChanges: state.JobChanges));
    }

    /// <summary>Reads the lowest-ID Main structure's completed tier, or the initial tier while none exists.</summary>
    internal static int CompletedMainTier(FoundationSession.RunPublication root)
    {
        CampStructure? main = root.Camp.Sites.Structures
                .Where(predicate: structure => structure.Kind == SiteKind.Main)
                .OrderBy(keySelector: structure => structure.Id, comparer: StringComparer.Ordinal).FirstOrDefault();
        return main?.CompletedTier ?? root.Definitions.Camp.Opening.InitialMainTier;
    }

    /// <summary>
    /// Derives the fireside and population counts (D-09): the fireside holds unleased ordinary survivors with the
    /// initial role, the population every ordinary survivor; limits come from the completed main tier and the cap.
    /// </summary>
    internal static CampPeopleLimits Counts(FoundationSession.RunPublication root)
    {
        ImmutableArray<RunPopulation.Survivor> ordinary = root.Population.Ordinary();
        int fireside = ordinary.Count(predicate: survivor => StringComparer.Ordinal.Equals(x: survivor.Role,
                y: root.Definitions.InitialRole) && !root.Population.Leased(survivorId: survivor.Id));
        int tier = CompletedMainTier(root: root);
        int limit = tier < 1 ? 0 : root.Definitions.Camp.Jobs.Recruitment.FiresideCapacity(completedMainTier: tier);
        return new CampPeopleLimits(fireside: fireside, firesideLimit: limit, population: ordinary.Length,
                populationCap: root.Definitions.Camp.Opening.PopulationCap);
    }

    /// <summary>
    /// Is true while the survivor's accepted job change still owes the stash its collected cargo and obsolete role
    /// gear (DT-07 <c>assignment.beforeDuties</c>); the marker is a pending flag, never a role copy (B-10).
    /// </summary>
    internal static bool Changing(CampPeopleState state, string survivorId)
    {
        return state.JobChanges.Contains(item: survivorId, equalityComparer: StringComparer.Ordinal);
    }

    /// <summary>Marks the survivor's job change in ordinal order; the same state when it is already marked.</summary>
    internal static CampPeopleState WithJobChange(CampPeopleState state, string survivorId)
    {
        return Changing(state: state, survivorId: survivorId) ? state : state.WithJobChanges(jobChanges: [..
                state.JobChanges.Add(item: survivorId).Order(comparer: StringComparer.Ordinal)]);
    }

    /// <summary>Clears the survivor's job-change marker; the same state when it holds none.</summary>
    internal static CampPeopleState WithoutJobChange(CampPeopleState state, string survivorId)
    {
        return !Changing(state: state, survivorId: survivorId) ? state : state.WithJobChanges(jobChanges: [..
                state.JobChanges.Where(predicate: id => !StringComparer.Ordinal.Equals(x: id, y: survivorId))]);
    }

    /// <summary>Is true for a Hunting or Hauling record, the only holders of corpse and pile reservations.</summary>
    internal static bool Loots(CampActivity? activity)
    {
        return activity?.Kind is CampActivityKind.Hunting or CampActivityKind.Hauling;
    }

    /// <summary>
    /// Is true for a corpse or pile reservation whose holder is no longer Hunting or Hauling (it started eating, an
    /// arrow restock or paid work took over); reservations of other items keep 07-10's rules.
    /// </summary>
    private static bool Orphan(CampReservation row, ImmutableArray<CampActivity> activities, RunInventory inventory)
    {
        return RunCampLoot.InAnySource(inventory: inventory, itemId: row.ItemId) && !Loots(
                activity: activities.FirstOrDefault(predicate: activity => StringComparer.Ordinal.Equals(
                        x: activity.SurvivorId, y: row.SurvivorId)));
    }

    private static CampActivity Pruned(CampActivity activity, RunInventory inventory, bool strict)
    {
        ImmutableArray<long> cargo = [.. activity.Cargo.Where(predicate: id => inventory.PathTo(itemId: id) is { } path
                && (!strict || path.IsCarriedBy(survivorId: activity.SurvivorId)))];
        return cargo.Length == activity.Cargo.Length ? activity : new CampActivity(survivorId: activity.SurvivorId,
                kind: activity.Kind, targetId: activity.TargetId, stage: activity.Stage, reason: activity.Reason,
                cargo: cargo, decidedAt: activity.DecidedAt);
    }
}

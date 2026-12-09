using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Resources;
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

    internal static void Validate(FoundationSession.RunPublication root, CampPeopleState state)
    {
        var survivors = root.Population.Survivors.Select(selector: survivor => survivor.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        var hostile = root.Population.Survivors.Where(predicate: survivor => survivor.Hostile)
                .Select(selector: survivor => survivor.Id).ToHashSet(comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: !state.Activities.Any(predicate: row => hostile.Contains(item: row.SurvivorId))
                && !state.Intents.Any(predicate: row => hostile.Contains(item: row.SurvivorId))
                && !state.Reservations.Any(predicate: row => hostile.Contains(item: row.SurvivorId))
                && (state.JobChanges.IsDefault || !state.JobChanges.Any(predicate: hostile.Contains)),
                problem: "PEOPLE_HOSTILE");
        ValidateJobChanges(root: root, state: state);
        RunCamp.Require(valid: !CampWildlifeResources.AuthoredMap(camp: root.Camp) || root.Population.Survivors.All(
                predicate: survivor => survivor.Hostile || root.Definitions.Camp.Jobs.TryGetRole(id: survivor.Role,
                        role: out _)), problem: "PEOPLE_ROLE");
        RunCamp.Require(valid: root.Population.Ordinary().All(predicate: survivor => RunPopulation.Ordinal(
                id: survivor.Id) is { } ordinal && ordinal < state.NextRecruitOrdinal)
                && survivors.All(predicate: id => RunPopulation.Ordinal(id: id) is not { } ordinal
                        || ordinal < state.NextRecruitOrdinal), problem: "RECRUIT_ORDINAL");
        var active = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (CampActivity activity in state.Activities)
        {
            RunCamp.Require(valid: survivors.Contains(item: activity.SurvivorId)
                    && active.Add(item: activity.SurvivorId) && Enum.IsDefined(value: activity.Kind)
                    && activity.Stage >= 0
                    && (activity.TargetId is null || RunCamp.ValidId(id: activity.TargetId))
                    && (activity.Reason is not { } reason || Enum.IsDefined(value: reason))
                    && (activity.DecidedAt is not { } decided || decided >= 0 && decided <= root.ElapsedMilliseconds)
                    && activity.Cargo.Distinct().Count() == activity.Cargo.Length
                    && activity.Cargo.All(predicate: id => root.Inventory.Find(itemId: id) is not null),
                    problem: "ACTIVITY");
        }

        var moving = new HashSet<string>(comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: state.Intents.All(predicate: intent => survivors.Contains(item: intent.SurvivorId)
                && moving.Add(item: intent.SurvivorId) && intent.Direction is >= -1 and <= 1), problem: "INTENT");
        bool reserved = state.Reservations.GroupBy(keySelector: row => row.ItemId).All(predicate: group =>
                root.Inventory.Find(itemId: group.Key) is { } item
                        && group.Sum(selector: row => (long)row.Quantity) <= item.Quantity);
        RunCamp.Require(valid: reserved && state.Reservations.All(predicate: row =>
                survivors.Contains(item: row.SurvivorId) && row.Quantity >= 1), problem: "RESERVATION");
        ValidateLoot(inventory: root.Inventory, state: state);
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

    /// <summary>
    /// Rejects a restored marker list that is missing, unsorted, duplicated, or names an invalid, unknown or dead
    /// survivor (<c>PEOPLE_JOB_CHANGE</c>); a Hostile entry has already failed <c>PEOPLE_HOSTILE</c>.
    /// </summary>
    private static void ValidateJobChanges(FoundationSession.RunPublication root, CampPeopleState state)
    {
        RunCamp.Require(valid: !state.JobChanges.IsDefault, problem: "PEOPLE_JOB_CHANGE");
        string? previous = null;
        foreach (string id in state.JobChanges)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: id)
                    && root.Population.Survivors.Any(predicate: survivor => survivor.Health > 0
                            && StringComparer.Ordinal.Equals(x: survivor.Id, y: id))
                    && (previous is null || StringComparer.Ordinal.Compare(x: previous, y: id) < 0),
                    problem: "PEOPLE_JOB_CHANGE");
            previous = id;
        }
    }

    /// <summary>
    /// Gets the highest stage the host writes for an activity kind (07-29 1B-IN-02): a hunt's three stages, the
    /// walk-then-act stage of hauling, gathering, the D-26 meal trip, equipment collection and the three work kinds,
    /// and stage 0 for every other kind.
    /// </summary>
    private static int MaximumStage(CampActivityKind kind)
    {
        return kind switch
        {
            CampActivityKind.Hunting => 2,
            CampActivityKind.Hauling or CampActivityKind.Gathering or CampActivityKind.RestockingFood
                    or CampActivityKind.CollectingEquipment or CampActivityKind.Building or CampActivityKind.Repairing
                    or CampActivityKind.Clearing => 1,
            _ => 0,
        };
    }

    /// <summary>
    /// Rejects restored hunting and hauling state (AC-43): Hunting stages outside 0 to 2 or Hauling stages outside 0 to
    /// 1 (<c>PEOPLE_HAUL_STAGE</c>), any other kind's stage above the stages the host writes for it
    /// (<c>PEOPLE_STAGE</c>, <see cref="MaximumStage"/>), a reservation of meat inside a living animal
    /// (<c>PEOPLE_RESERVED_REMAINS</c>), of an item already listed in a cargo (<c>PEOPLE_RESERVED_CARGO</c>), or of a
    /// corpse or pile item held by a survivor that is neither Hunting nor Hauling (<c>PEOPLE_RESERVATION_OWNER</c>).
    /// </summary>
    private static void ValidateLoot(RunInventory inventory, CampPeopleState state)
    {
        RunCamp.Require(valid: state.Activities.All(predicate: row => row.Kind is not (CampActivityKind.Hunting
                or CampActivityKind.Hauling) || row.Stage <= MaximumStage(kind: row.Kind)),
                problem: "PEOPLE_HAUL_STAGE");
        RunCamp.Require(valid: state.Activities.All(predicate: row => row.Stage <= MaximumStage(kind: row.Kind)),
                problem: "PEOPLE_STAGE");
        RunCamp.Require(valid: !state.Reservations.Any(predicate: row => RunCampLoot.Root(inventory: inventory,
                itemId: row.ItemId) is RunInventory.AnimalBody), problem: "PEOPLE_RESERVED_REMAINS");
        HashSet<long> cargo = [.. state.Activities.SelectMany(selector: row => row.Cargo)];
        RunCamp.Require(valid: !state.Reservations.Any(predicate: row => cargo.Contains(item: row.ItemId)),
                problem: "PEOPLE_RESERVED_CARGO");
        RunCamp.Require(valid: state.Reservations.All(predicate: row => !RunCampLoot.InAnySource(inventory: inventory,
                itemId: row.ItemId) || Loots(activity: state.ActivityOf(survivorId: row.SurvivorId))),
                problem: "PEOPLE_RESERVATION_OWNER");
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

    /// <summary>Is true for a Hunting or Hauling record, the only holders of corpse and pile reservations.</summary>
    private static bool Loots(CampActivity? activity)
    {
        return activity?.Kind is CampActivityKind.Hunting or CampActivityKind.Hauling;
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

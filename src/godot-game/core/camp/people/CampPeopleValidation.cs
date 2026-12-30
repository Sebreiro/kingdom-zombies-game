using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using static KingdomZombies.Core.Camp.People.RunCampPeople;

namespace KingdomZombies.Core.Camp.People;

/// <summary>
/// Validates restored people state in a fixed order: hostile rows, job-change markers, roles and recruit ordinals,
/// activities, intents and reservations, then the hunting and hauling claims, then the inside rule of the buildings
/// (<see cref="CampShelter.Validate"/>, <c>INSIDE</c>).
/// </summary>
internal static class CampPeopleValidation
{
    internal static void Validate(RunPublication root, CampPeopleState state)
    {
        var survivors = root.Population.Survivors.Select(selector: survivor => survivor.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        var hostile = root.Population.Survivors.Where(predicate: survivor => survivor.Hostile)
                .Select(selector: survivor => survivor.Id).ToHashSet(comparer: StringComparer.Ordinal);
        ValidateHostile(state: state, hostile: hostile);
        ValidateJobChanges(root: root, state: state);
        ValidateRoster(root: root, state: state, survivors: survivors);
        ValidateActivities(root: root, state: state, survivors: survivors);
        ValidateClaims(root: root, state: state, survivors: survivors);
        ValidateLoot(inventory: root.Inventory, state: state);
        CampShelter.Validate(root: root);
    }

    /// <summary>
    /// Rejects a Hostile survivor in an activity, intent, reservation or job-change row (<c>PEOPLE_HOSTILE</c>).
    /// </summary>
    private static void ValidateHostile(CampPeopleState state, HashSet<string> hostile)
    {
        RunCamp.Require(valid: !state.Activities.Any(predicate: row => hostile.Contains(item: row.SurvivorId))
                && !state.Intents.Any(predicate: row => hostile.Contains(item: row.SurvivorId))
                && !state.Reservations.Any(predicate: row => hostile.Contains(item: row.SurvivorId))
                && (state.JobChanges.IsDefault || !state.JobChanges.Any(predicate: hostile.Contains)),
                problem: "PEOPLE_HOSTILE");
    }

    /// <summary>
    /// Rejects a restored marker list that is missing, unsorted, duplicated, or names an invalid, unknown or dead
    /// survivor (<c>PEOPLE_JOB_CHANGE</c>); a Hostile entry has already failed <c>PEOPLE_HOSTILE</c>.
    /// </summary>
    private static void ValidateJobChanges(RunPublication root, CampPeopleState state)
    {
        RunCamp.Require(valid: !state.JobChanges.IsDefault, problem: "PEOPLE_JOB_CHANGE");
        string? previous = null;
        foreach (string id in state.JobChanges)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: id)
                    && root.Population.Find(id: id) is { Health: > 0 }
                    && (previous is null || StringComparer.Ordinal.Compare(x: previous, y: id) < 0),
                    problem: "PEOPLE_JOB_CHANGE");
            previous = id;
        }
    }

    /// <summary>
    /// Rejects, on the authored map, a non-Hostile survivor with an unknown role (<c>PEOPLE_ROLE</c>), and an ordinary
    /// survivor without an ordinal or any survivor whose ordinal is not below the recruit counter
    /// (<c>RECRUIT_ORDINAL</c>).
    /// </summary>
    private static void ValidateRoster(RunPublication root, CampPeopleState state,
            HashSet<string> survivors)
    {
        RunCamp.Require(valid: !CampWildlifeResources.AuthoredMap(camp: root.Camp) || root.Population.Survivors.All(
                predicate: survivor => survivor.Hostile || root.Definitions.Camp.Jobs.TryGetRole(id: survivor.Role,
                        role: out _)), problem: "PEOPLE_ROLE");
        RunCamp.Require(valid: root.Population.Ordinary().All(predicate: survivor => RunPopulation.Ordinal(
                id: survivor.Id) is { } ordinal && ordinal < state.NextRecruitOrdinal)
                && survivors.All(predicate: id => RunPopulation.Ordinal(id: id) is not { } ordinal
                        || ordinal < state.NextRecruitOrdinal), problem: "RECRUIT_ORDINAL");
    }

    /// <summary>
    /// Rejects an activity of an unknown or repeated survivor, or with an undefined kind or reason, a negative stage,
    /// an invalid target ID, a decision time outside the elapsed run, or repeated or missing cargo (<c>ACTIVITY</c>).
    /// </summary>
    private static void ValidateActivities(RunPublication root, CampPeopleState state,
            HashSet<string> survivors)
    {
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
    }

    /// <summary>
    /// Rejects an intent of an unknown or repeated survivor or with a direction outside -1 to 1 (<c>INTENT</c>), and
    /// reservations of a missing item or beyond its quantity, of an unknown survivor, or of less than one
    /// (<c>RESERVATION</c>).
    /// </summary>
    private static void ValidateClaims(RunPublication root, CampPeopleState state,
            HashSet<string> survivors)
    {
        var moving = new HashSet<string>(comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: state.Intents.All(predicate: intent => survivors.Contains(item: intent.SurvivorId)
                && moving.Add(item: intent.SurvivorId) && intent.Direction is >= -1 and <= 1), problem: "INTENT");
        bool reserved = state.Reservations.GroupBy(keySelector: row => row.ItemId).All(predicate: group =>
                root.Inventory.Find(itemId: group.Key) is { } item
                        && group.Sum(selector: row => (long)row.Quantity) <= item.Quantity);
        RunCamp.Require(valid: reserved && state.Reservations.All(predicate: row =>
                survivors.Contains(item: row.SurvivorId) && row.Quantity >= 1), problem: "RESERVATION");
    }

    /// <summary>
    /// Gets the highest stage the host writes for an activity kind (07-29 1B-IN-02): a hunt's three stages, the way
    /// for wood, the way back, the place at the bench and the wait for room there of a workshop master, the
    /// walk-then-act stage of hauling and the walk that makes room (<see cref="RoomWalk"/>), the
    /// walk-then-act stage of gathering, the D-26 meal trip, equipment collection and the three work kinds, the walk
    /// and then the stay inside of the night shelter and of the sawmill, the wait for room of a lumberjack at
    /// the sawmill, the walk and then the search of a forager, a defender that answered the bell
    /// (<see cref="AlarmDuty.Answered"/>), and stage 0 for every other kind.
    /// </summary>
    private static int MaximumStage(CampActivityKind kind)
    {
        return kind switch
        {
            CampActivityKind.Hunting => 2,
            CampActivityKind.Crafting => CraftDuty.NoRoomStage,
            CampActivityKind.Hauling => RoomWalk.Stage,
            CampActivityKind.Gathering or CampActivityKind.RestockingFood
                    or CampActivityKind.CollectingEquipment or CampActivityKind.Building or CampActivityKind.Repairing
                    or CampActivityKind.Clearing or CampActivityKind.Sheltering => 1,
            CampActivityKind.Sawing => SawDuty.NoRoomStage,
            CampActivityKind.Foraging => 1,
            CampActivityKind.Defending => AlarmDuty.Answered,
            _ => 0,
        };
    }

    /// <summary>
    /// Rejects restored hunting and hauling state (AC-43): Hunting stages outside 0 to 2 or Hauling stages outside 0 to
    /// 2 (<c>PEOPLE_HAUL_STAGE</c>), any other kind's stage above the stages the host writes for it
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
                itemId: row.ItemId) is AnimalBody), problem: "PEOPLE_RESERVED_REMAINS");
        HashSet<long> cargo = [.. state.Activities.SelectMany(selector: row => row.Cargo)];
        RunCamp.Require(valid: !state.Reservations.Any(predicate: row => cargo.Contains(item: row.ItemId)),
                problem: "PEOPLE_RESERVED_CARGO");
        var activities = state.Activities.ToDictionary(keySelector: row => row.SurvivorId,
                comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: state.Reservations.All(predicate: row => !RunCampLoot.InAnySource(inventory: inventory,
                itemId: row.ItemId) || Loots(activity: activities.GetValueOrDefault(key: row.SurvivorId))),
                problem: "PEOPLE_RESERVATION_OWNER");
    }
}

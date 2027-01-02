using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The one rule of "inside a building" (specification 17.9, Night shelter and Sawmill). The activity record says
/// what a survivor does; <see cref="RunSurvivor.InsideId"/> only follows it, and <see cref="Settle"/> is its one
/// writer.
/// <para>
/// A survivor is inside the building that its record names when all of this holds: it lives, it is not hostile, its
/// job is no guard job, no player controls it, the record admits the building (a Sheltering record at stage 1 with
/// the main building or a barracks; a Sawing record at stage 1 with a sawmill), the building stands (completed and
/// living), the survivor stands in reach of it, a lumberjack carries a usable axe, and the building has a place for
/// it. In every other case the survivor is outside. A lumberjack inside a sawmill is inside like a sleeper. A
/// Sheltering record lets a survivor in only at night, and a Sawing record only by day. At the other time each of them
/// only keeps one inside that is there already: the duties keep such a record while a hostile is near
/// (<see cref="ShelterDuty.Early"/>).
/// </para>
/// <para>
/// The place rule: a barracks never holds more people inside than it has places, and a sawmill never more than the
/// workers of its level. A survivor that is inside keeps its place. A survivor that comes in needs a place that no
/// other record holds. The main building has no such limit, because it takes everybody for whom no place is left.
/// </para>
/// <para>
/// So nobody has to take a survivor out. A duty writes another record, or the world changes, and the next
/// publication puts the survivor outside, unharmed, where it stands. The sawmill duty and the bell reuse this rule
/// and add no second one.
/// </para>
/// </summary>
internal static class CampShelter
{
    /// <summary>
    /// Writes the inside rule into the population: every survivor gets the id of the building it is inside, or null.
    /// One that goes inside loses the blow that it has in the air. Both publications call it after the camp is
    /// reconciled. The same instance comes back when nothing differs.
    /// It never throws for a missing record, structure or Defense row.
    /// </summary>
    internal static RunPopulation Settle(RunPopulation population, RunCamp camp, RunInventory inventory,
            RunWorld world, RunDefinitions definitions)
    {
        RunPopulation settled = population;
        foreach ((RunSurvivor survivor, string? inside) in Rule(population: population, camp: camp,
                inventory: inventory, world: world, definitions: definitions))
        {
            if (!StringComparer.Ordinal.Equals(x: survivor.InsideId, y: inside))
            {
                settled = settled.Replace(previous: survivor, current: survivor with
                {
                    InsideId = inside,
                    LandsAt = inside is null ? survivor.LandsAt : null,
                });
            }
        }

        return settled;
    }

    /// <summary>Counts the survivors that are inside the building. Every count of people inside uses it.</summary>
    internal static int Inside(RunPopulation population, string buildingId)
    {
        return population.Survivors.Count(predicate: survivor => StringComparer.Ordinal.Equals(
                x: survivor.InsideId, y: buildingId));
    }

    /// <summary>
    /// Chooses the night building of the survivor, or null when no building stands. It is the nearest of the main
    /// building and the standing barracks that has a free place and that the survivor may reach: it stands in reach
    /// of it already, or the walk to it is permitted. Ties go by ordinal id. When none is free the main building
    /// takes the survivor, also when the walk to it is refused now: then the survivor waits where it is.
    /// </summary>
    internal static CampStructure? Choose(CampBundle bundle, RunDefinitions definitions, RunSurvivor survivor)
    {
        RunWorld world = bundle.World;
        decimal x = RunCampSafety.ContactX(world: world, survivor: survivor);
        CampStructure[] standing = [.. bundle.Camp.Sites.Structures
                .Where(predicate: structure => structure.Kind is SiteKind.Main or SiteKind.Barracks
                        && Stands(world: world, definitions: definitions, structure: structure))
                .OrderBy(keySelector: structure => Math.Abs(value: structure.X - x))
                .ThenBy(keySelector: structure => structure.Id, comparer: StringComparer.Ordinal)];
        foreach (CampStructure structure in standing)
        {
            bool open = RunCampSites.InReach(world: world, definitions: definitions, survivor: survivor,
                    structure: structure)
                    || RunCampSafety.Permit(camp: bundle.Camp, world: world, fromX: x, toX: structure.X) is null;
            if (open && Free(population: bundle.Population, camp: bundle.Camp, world: world,
                    definitions: definitions, structure: structure, survivorId: survivor.Id))
            {
                return structure;
            }
        }

        return standing.FirstOrDefault(predicate: structure => structure.Kind == SiteKind.Main);
    }

    /// <summary>
    /// Is true when the building has a place for the survivor: its places are above the records of others that
    /// hold one. The night shelter, the sawmill duty and the inside rule all ask this, so a survivor that a duty
    /// sends to a building always gets in.
    /// </summary>
    internal static bool Free(RunPopulation population, RunCamp camp, RunWorld world, RunDefinitions definitions,
            CampStructure structure, string survivorId)
    {
        return Places(world: world, definitions: definitions, structure: structure) > Taken(
                activities: camp.People.Activities, population: population, definitions: definitions,
                buildingId: structure.Id, survivorId: survivorId);
    }

    /// <summary>
    /// Refuses a restored run with a survivor inside a building that no configuration lets it into (<c>INSIDE</c>):
    /// it is dead, hostile, a guard or controlled by a player, its record does not name the building or does not
    /// admit it, or the building does not stand (<see cref="Admitted"/>).
    /// <para>
    /// The places, the workers and the reach of a building are numbers of today, so they are not asked here
    /// (specification 11.2), and neither is the axe. <see cref="Settle"/> brings such a run into line at the next
    /// publication: a building with fewer places keeps the first survivors in ordinal id order, and the others stand
    /// outside, unharmed, and look for another place. A survivor that is outside is always accepted: with more places
    /// or a longer reach the same rule lets it in.
    /// </para>
    /// </summary>
    internal static void Validate(RunPublication root)
    {
        var activities = root.Camp.People.Activities.ToDictionary(keySelector: row => row.SurvivorId,
                comparer: StringComparer.Ordinal);
        foreach (RunSurvivor survivor in root.Population.Survivors.Where(predicate: row => row.InsideId is not null))
        {
            RunCamp.Require(valid: !root.Population.Leased(survivorId: survivor.Id)
                    && activities.TryGetValue(key: survivor.Id, value: out CampActivity? activity)
                    && StringComparer.Ordinal.Equals(x: activity.TargetId, y: survivor.InsideId)
                    && Admitted(survivor: survivor, activity: activity, camp: root.Camp, world: root.World,
                            definitions: root.Definitions) is not null, problem: "INSIDE");
        }
    }

    /// <summary>
    /// Gives the inside rule for every survivor, in ordinal id order. First each survivor gets the building whose
    /// door it stands at (<see cref="Door"/>). Then the places are given out: a survivor that is inside that
    /// building already stays, in id order, while the building has places; a survivor that comes in needs a place
    /// that no other record of the building holds. The main building is not counted.
    /// </summary>
    private static ImmutableArray<(RunSurvivor survivor, string? inside)> Rule(RunPopulation population,
            RunCamp camp, RunInventory inventory, RunWorld world, RunDefinitions definitions)
    {
        ImmutableArray<(RunSurvivor survivor, CampStructure? door)> doors = Doors(population: population,
                camp: camp, inventory: inventory, world: world, definitions: definitions);
        var seated = new Dictionary<string, int>(comparer: StringComparer.Ordinal);
        var inside = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach ((RunSurvivor survivor, CampStructure? door) in doors)
        {
            if (door is null || !StringComparer.Ordinal.Equals(x: survivor.InsideId, y: door.Id))
            {
                continue;
            }

            _ = seated.TryGetValue(key: door.Id, value: out int before);
            if (door.Kind == SiteKind.Main
                    || before < Places(world: world, definitions: definitions, structure: door))
            {
                seated[door.Id] = before + 1;
                _ = inside.Add(item: survivor.Id);
            }
        }

        foreach ((RunSurvivor survivor, CampStructure? door) in doors)
        {
            if (door is not null && !StringComparer.Ordinal.Equals(x: survivor.InsideId, y: door.Id)
                    && (door.Kind == SiteKind.Main
                            || Free(population: population, camp: camp, world: world, definitions: definitions,
                                    structure: door, survivorId: survivor.Id)))
            {
                _ = inside.Add(item: survivor.Id);
            }
        }

        return [.. doors.Select(selector: row => (row.survivor,
                inside.Contains(item: row.survivor.Id) ? row.door?.Id : null))];
    }

    /// <summary>
    /// Lists every survivor in ordinal id order with the building whose door it stands at, or null. The records
    /// are read once: only a record at stage 1 can admit, and a survivor that a player controls stands at no door.
    /// Neither does a lumberjack without a usable axe, so no wood is sawn without one, not even for one step.
    /// </summary>
    private static ImmutableArray<(RunSurvivor survivor, CampStructure? door)> Doors(RunPopulation population,
            RunCamp camp, RunInventory inventory, RunWorld world, RunDefinitions definitions)
    {
        var records = new Dictionary<string, CampActivity>(comparer: StringComparer.Ordinal);
        foreach (CampActivity row in camp.People.Activities)
        {
            if (row.Stage == 1)
            {
                _ = records.TryAdd(key: row.SurvivorId, value: row);
            }
        }

        var leased = population.Leases.Select(selector: lease => lease.SurvivorId)
                .ToHashSet(comparer: StringComparer.Ordinal);
        return [.. population.Survivors
                .OrderBy(keySelector: survivor => survivor.Id, comparer: StringComparer.Ordinal)
                .Select(selector: survivor => (survivor, records.TryGetValue(key: survivor.Id,
                        value: out CampActivity? activity) && !leased.Contains(item: survivor.Id)
                        && (activity.Kind != CampActivityKind.Sawing || RoleEssentials.Equipped(inventory: inventory,
                                definitions: definitions, survivor: survivor))
                        ? Door(survivor: survivor, activity: activity, camp: camp, world: world,
                                definitions: definitions) : null))];
    }

    /// <summary>
    /// Gives the building that the record of one survivor lets it into, before the reach and the places are asked:
    /// the survivor lives, is not hostile and has no guard job, and the record names a structure that it admits and
    /// that stands. So a sleeper that gets a guard job is outside at the publication of the job change, before its
    /// record ends. At night a Sawing record, and by day a Sheltering record, counts only for a survivor that is inside
    /// that building already, so a record left over from the night or from the day puts nobody inside. Else null. No
    /// balance number decides here, also not the danger range, so <see cref="Validate"/> can ask it of a saved run.
    /// </summary>
    private static CampStructure? Admitted(RunSurvivor survivor, CampActivity activity, RunCamp camp, RunWorld world,
            RunDefinitions definitions)
    {
        if (survivor.Hostile || survivor.Health <= 0 || activity.TargetId is not { } target
                || !RunCampSafety.IsCivilian(definitions: definitions, role: survivor.Role)
                || activity.Kind == (camp.Clock.Night ? CampActivityKind.Sawing : CampActivityKind.Sheltering)
                        && !StringComparer.Ordinal.Equals(x: survivor.InsideId, y: target))
        {
            return null;
        }

        return RunCampSites.Find(state: camp.Sites, id: target) is { } structure
                && Admits(activity: activity, structure: structure)
                && Stands(world: world, definitions: definitions, structure: structure) ? structure : null;
    }

    /// <summary>
    /// Gives the building whose door the survivor stands at: the one that its record lets it into
    /// (<see cref="Admitted"/>) while it stands in reach of it, else null.
    /// </summary>
    private static CampStructure? Door(RunSurvivor survivor, CampActivity activity, RunCamp camp, RunWorld world,
            RunDefinitions definitions)
    {
        return Admitted(survivor: survivor, activity: activity, camp: camp, world: world, definitions: definitions)
                is { } structure && RunCampSites.InReach(world: world, definitions: definitions, survivor: survivor,
                        structure: structure) ? structure : null;
    }

    /// <summary>
    /// Is true when the record lets its survivor into the structure: the record is at stage 1, and it is a
    /// Sheltering record with the main building or a barracks, or a Sawing record with a sawmill. This is the one
    /// place that says which record goes with which kind of building.
    /// </summary>
    private static bool Admits(CampActivity activity, CampStructure structure)
    {
        return activity.Stage == 1 && activity.Kind switch
        {
            CampActivityKind.Sheltering => structure.Kind is SiteKind.Main or SiteKind.Barracks,
            CampActivityKind.Sawing => structure.Kind == SiteKind.Sawmill,
            _ => false,
        };
    }

    /// <summary>
    /// Is true when the building stands: its completed level is 1 or more and its Defense row lives. A frame, a
    /// destroyed building and an unbuilt site do not stand. During an upgrade the old level stands.
    /// </summary>
    private static bool Stands(RunWorld world, RunDefinitions definitions, CampStructure structure)
    {
        return structure.Kind == SiteKind.Main
                ? structure.CompletedTier >= 1
                        && RunCampSites.DefenseOf(world: world, id: structure.Id) is { Living: true }
                : CampBuildingSites.Capacity(world: world, definitions: definitions, structure: structure)
                        is not null;
    }

    /// <summary>
    /// Gets the places of a building: the places of the completed main building level, the places of the completed
    /// living level of a barracks, or the workers of the completed living level of a sawmill. Every other case
    /// gives 0.
    /// </summary>
    private static int Places(RunWorld world, RunDefinitions definitions, CampStructure structure)
    {
        if (structure.Kind != SiteKind.Main)
        {
            BuildingCapacity? level = CampBuildingSites.Capacity(world: world, definitions: definitions,
                    structure: structure);
            return (structure.Kind == SiteKind.Sawmill ? level?.Workers : level?.Places) ?? 0;
        }

        return structure.CompletedTier < 1 ? 0
                : definitions.Camp.Jobs.Recruitment.Places(completedMainTier: structure.CompletedTier);
    }

    /// <summary>
    /// Counts the places of a building that others hold: the Sheltering and the Sawing records, on the walk or
    /// inside, that name the building and belong to another survivor that no player controls and that has no guard
    /// job. A record that a controlled survivor or a new guard left behind holds no place, because these two are
    /// never inside.
    /// </summary>
    private static int Taken(ImmutableArray<CampActivity> activities, RunPopulation population,
            RunDefinitions definitions, string buildingId, string survivorId)
    {
        var holders = population.Survivors.Where(predicate: survivor => RunCampSafety.IsCivilian(
                definitions: definitions, role: survivor.Role)).Select(selector: survivor => survivor.Id)
                .Except(second: population.Leases.Select(selector: lease => lease.SurvivorId),
                        comparer: StringComparer.Ordinal)
                .ToHashSet(comparer: StringComparer.Ordinal);
        return activities.Count(predicate: row => row.Kind is CampActivityKind.Sheltering or CampActivityKind.Sawing
                && StringComparer.Ordinal.Equals(x: row.TargetId, y: buildingId)
                && !StringComparer.Ordinal.Equals(x: row.SurvivorId, y: survivorId)
                && holders.Contains(item: row.SurvivorId));
    }
}

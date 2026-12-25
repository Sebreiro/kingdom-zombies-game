using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// Builds the public collection Works: one row for the main building, always, and one row for every structure
/// record of a barracks, a sawmill or a workshop, in ordinal id order. A camp without such a record has no row for
/// it. Each kind of row has its own private method, so a change to one kind of building touches one method.
/// </summary>
internal static class CampWorksRows
{
    /// <summary>Lists the rows in ordinal id order. Nothing throws for a missing record or Defense row.</summary>
    internal static ImmutableArray<WorksRow> Rows(RunPublication root)
    {
        return [.. root.Camp.Sites.Structures
                .Where(predicate: structure => structure.Kind is SiteKind.Barracks or SiteKind.Sawmill
                        or SiteKind.Workshop)
                .Select(selector: structure => structure.Kind switch
                {
                    SiteKind.Barracks => Barracks(root: root, structure: structure),
                    SiteKind.Sawmill => Sawmill(root: root, structure: structure),
                    _ => Workshop(root: root, structure: structure),
                })
                .Append(element: Main(root: root))
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)];
    }

    /// <summary>
    /// Writes every row as a JSON object with the fifteen members in their fixed order. A member that is not set is
    /// written as null, a product as an object with its definition id and its quantity, and the wait as its word.
    /// </summary>
    internal static ImmutableArray<JsonElement> Public(RunPublication root)
    {
        return [.. Rows(root: root).Select(selector: row => JsonSerializer.SerializeToElement(value: new
        {
            row.Id,
            row.Inside,
            row.Places,
            row.Alarm,
            row.Workers,
            row.WorkerLimit,
            row.Working,
            row.Wood,
            row.WoodLimit,
            row.Queue,
            row.QueueMoves,
            Products = row.Products?.Select(selector: product => new { product.DefinitionId, product.Quantity }),
            row.Progress,
            row.StashWood,
            Waiting = row.Waiting?.ToString(),
        }))];
    }

    /// <summary>
    /// Gives the row of the main building: the people inside it, the places of its completed level, counted as
    /// the places of the camp count them, and the flag of the bell: true from an accepted ring until the alarm
    /// ends, else false.
    /// </summary>
    private static WorksRow Main(RunPublication root)
    {
        int tier = RunCampPeople.CompletedMainTier(root: root);
        return new WorksRow(id: RunCampSites.MainId)
        {
            Inside = CampShelter.Inside(population: root.Population, buildingId: RunCampSites.MainId),
            Places = tier < 1 ? 0 : root.Definitions.Camp.Jobs.Recruitment.Places(completedMainTier: tier),
            Alarm = root.Camp.Works.Alarm is not null,
        };
    }

    /// <summary>
    /// Gives the row of a barracks: the people inside it and the places of its completed living level, 0 for a
    /// site that is unbuilt, a frame or destroyed.
    /// </summary>
    private static WorksRow Barracks(RunPublication root, CampStructure structure)
    {
        return new WorksRow(id: structure.Id)
        {
            Inside = CampShelter.Inside(population: root.Population, buildingId: structure.Id),
            Places = CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions,
                    structure: structure)?.Places ?? 0,
        };
    }

    /// <summary>
    /// Gives the row of a sawmill: the people inside it, the survivors with a job of the sawmill and their limit,
    /// whether it works at this moment, the wood in its store, the size of the store, and what stops its lumberjacks
    /// (<see cref="WorksWait"/>). Each member but the last is set on every row: a sawmill that does not stand has the
    /// limits and the wood 0 and does not work. It has no places.
    /// </summary>
    private static WorksRow Sawmill(RunPublication root, CampStructure structure)
    {
        BuildingCapacity? level = CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions,
                structure: structure);
        return new WorksRow(id: structure.Id)
        {
            Inside = CampShelter.Inside(population: root.Population, buildingId: structure.Id),
            Workers = CampJobLimits.Workers(root: root, kind: SiteKind.Sawmill),
            WorkerLimit = level?.Workers ?? 0,
            Working = CampSawmill.Working(root: root, structure: structure),
            Wood = level is null ? 0 : CampSawmill.Wood(state: root.Camp.Works, id: structure.Id),
            WoodLimit = level?.WoodStore ?? 0,
            Waiting = WorksWait.Of(root: root, structure: structure),
        };
    }

    /// <summary>
    /// Gives the row of a workshop: the survivors with its job and their limit, whether the product in work gets work
    /// at this moment, the wood on the bench and its limit, the queue with the product in work first and its counter,
    /// the finished products in items, how much of the product in work is done, the wood in the stash as the master
    /// counts it, and
    /// what stops the master (<see cref="WorksWait"/>). Each member but the last is set on every row: a workshop that
    /// does not stand has the limits 0 and an empty bench, and the wood in the stash is what it is. Nobody goes inside
    /// it and it has no places.
    /// </summary>
    private static WorksRow Workshop(RunPublication root, CampStructure structure)
    {
        BuildingCapacity? level = CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions,
                structure: structure);
        var bench = WorkshopBench.Of(state: level is null ? root.Camp.Works.WithBenches(benches: [])
                : root.Camp.Works, siteId: structure.Id);
        return new WorksRow(id: structure.Id)
        {
            Workers = CampJobLimits.Workers(root: root, kind: SiteKind.Workshop),
            WorkerLimit = level?.Workers ?? 0,
            Working = BenchWork.Working(root: root, structure: structure),
            Wood = bench.Wood,
            WoodLimit = level?.WoodStore ?? 0,
            Queue = bench.Queue,
            QueueMoves = root.Camp.Works.QueueMoves,
            Products = [.. bench.Products
                    .GroupBy(keySelector: product => product.ProductId, comparer: StringComparer.Ordinal)
                    .OrderBy(keySelector: group => group.Key, comparer: StringComparer.Ordinal)
                    .Select(selector: group => (group.Key, group.Sum(selector: product => product.Quantity)))],
            Progress = BenchWork.Progress(definitions: root.Definitions, bench: bench),
            StashWood = RunStash.StashQuantity(inventory: root.Inventory, definitionId: ItemDefinition.WoodId),
            Waiting = WorksWait.Of(root: root, structure: structure),
        };
    }
}

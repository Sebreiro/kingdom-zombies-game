using System;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The rules of a workshop bench (specification 17.9, Workshop), its pass in the works slot and its check at a
/// restore. Every number comes from buildings.json.
/// <para>
/// The master at the bench gives the daylight time of the step as work to the first product of the queue. When the
/// work reaches the time of the recipe, the wood is used up and the product joins the finished ones. The count is
/// exact: there is no chance and no clock of the machine in it, so the same inputs give the same products at the
/// same times. Nothing is made at night.
/// </para>
/// <para>
/// A workshop that does not stand loses its bench at the next step: the wood, the queue, the work and the finished
/// products.
/// </para>
/// </summary>
internal static class BenchWork
{
    /// <summary>Finds the recipe that makes the product, or null.</summary>
    internal static WorkshopRecipe? Recipe(RunDefinitions definitions, string productId)
    {
        return definitions.Camp.Buildings.Recipes.FirstOrDefault(predicate: recipe => StringComparer.Ordinal.Equals(
                x: recipe.ProductId, y: productId));
    }

    /// <summary>
    /// Is true when the first product of the queue can be worked on now: its wood is on the bench and the product
    /// store has room for one more finished recipe.
    /// </summary>
    internal static bool Workable(RunDefinitions definitions, WorkshopBench bench, BuildingCapacity capacity)
    {
        return !bench.Queue.IsEmpty && bench.Products.Length < capacity.ProductStore
                && Recipe(definitions: definitions, productId: bench.Queue[0]) is { } recipe
                && bench.Wood >= recipe.Wood;
    }

    /// <summary>Gets how much of the first product of the queue is done, as a whole percent rounded down.</summary>
    internal static int Progress(RunDefinitions definitions, WorkshopBench bench)
    {
        return !bench.Queue.IsEmpty && Recipe(definitions: definitions, productId: bench.Queue[0]) is { } recipe
                ? (int)Math.Clamp(value: decimal.Floor(d: bench.Work * 100 / recipe.Milliseconds), min: 0, max: 100)
                : 0;
    }

    /// <summary>
    /// Is true exactly while the product in work gets work: it is day, the workshop stands, the first product can be
    /// worked on and a master is at the bench.
    /// </summary>
    internal static bool Working(RunPublication root, CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: structure);
        return !root.Camp.Clock.Night
                && CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions, structure: structure)
                        is { } level
                && Workable(definitions: root.Definitions, bench: WorkshopBench.Of(state: root.Camp.Works,
                        siteId: structure.Id), capacity: level)
                && Masters(world: root.World, definitions: root.Definitions, population: root.Population,
                        people: root.Camp.People, structure: structure) > 0;
    }

    /// <summary>
    /// Runs the pass once in a step. It runs before the people slot, so it reads the records that the last step
    /// wrote. The same bundle comes back when no bench changes.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        decimal daylight = RunCampClock.Daylight(state: candidate.Camp.Clock, interval: interval);
        CampWorksState works = candidate.Camp.Works;
        foreach (WorkshopBench bench in candidate.Camp.Works.Benches)
        {
            works = WorkshopBench.Put(state: works, bench: Worked(candidate: candidate,
                    definitions: interval.Definitions, bench: bench, daylight: daylight));
        }

        RunCamp camp = candidate.Camp.WithWorks(works: works);
        return ReferenceEquals(objA: camp, objB: candidate.Camp) ? candidate : candidate.WithCamp(camp: camp);
    }

    /// <summary>
    /// Refuses restored benches that the game never writes (<c>WORKSHOP_BENCH</c>): site ids that do not ascend
    /// strictly in ordinal order or that name no workshop record, and a bench that breaks its own rules
    /// (<see cref="Sound"/>). While the workshop stands, its wood and its finished recipes must fit its stores. A
    /// workshop that does not stand is not measured, because its bench is dropped one step after the fall.
    /// </summary>
    internal static void Validate(RunPublication root, CampWorksState state)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: state);
        RunCamp.Require(valid: !state.Benches.IsDefault, problem: "WORKSHOP_BENCH");
        string? previous = null;
        foreach (WorkshopBench bench in state.Benches)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: bench.SiteId)
                    && (previous is null || string.CompareOrdinal(strA: previous, strB: bench.SiteId) < 0)
                    && Sound(definitions: root.Definitions, bench: bench), problem: "WORKSHOP_BENCH");
            CampStructure? site = RunCampSites.Find(state: root.Camp.Sites, id: bench.SiteId);
            RunCamp.Require(valid: site is { Kind: SiteKind.Workshop }
                    && (CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions, structure: site)
                            is not { } level
                            || bench.Wood <= level.WoodStore && bench.Products.Length <= level.ProductStore),
                    problem: "WORKSHOP_BENCH");
            previous = bench.SiteId;
        }
    }

    /// <summary>
    /// Gives the bench of one workshop after the step: an empty one when the workshop does not stand. The masters at
    /// the bench are counted up to the workers of the level. Time that is left after a finished product goes on into
    /// the next one only while that one can be worked on, so one long step and many short ones make the same.
    /// </summary>
    private static WorkshopBench Worked(CampBundle candidate, RunDefinitions definitions, WorkshopBench bench,
            decimal daylight)
    {
        if (RunCampSites.Find(state: candidate.Camp.Sites, id: bench.SiteId) is not { } workshop
                || CampBuildingSites.Capacity(world: candidate.World, definitions: definitions, structure: workshop)
                        is not { } level)
        {
            return new WorkshopBench(siteId: bench.SiteId, wood: 0, queue: [], work: 0, products: []);
        }

        decimal time = daylight <= 0 ? 0 : daylight * Math.Min(val1: level.Workers, val2: Masters(
                world: candidate.World, definitions: definitions, population: candidate.Population,
                people: candidate.Camp.People, structure: workshop));
        while (time > 0 && Workable(definitions: definitions, bench: bench, capacity: level)
                && Recipe(definitions: definitions, productId: bench.Queue[0]) is { } recipe)
        {
            decimal need = recipe.Milliseconds - bench.Work;
            if (time < need)
            {
                return bench.Advanced(work: bench.Work + time);
            }

            time -= need;
            bench = bench.Finished(recipe: recipe);
        }

        return bench;
    }

    /// <summary>
    /// Counts the masters at the bench of the workshop: living survivors whose job crafts, that no player controls,
    /// with a Crafting record at stage 2 that names the workshop, and that stand in reach of it.
    /// </summary>
    private static int Masters(RunWorld world, RunDefinitions definitions, RunPopulation population,
            CampPeopleState people, CampStructure structure)
    {
        return population.Ordinary().Count(predicate: survivor => people.ActivityOf(survivorId: survivor.Id)
                is { Kind: CampActivityKind.Crafting, Stage: 2 } activity
                && StringComparer.Ordinal.Equals(x: activity.TargetId, y: structure.Id)
                && !population.Leased(survivorId: survivor.Id)
                && definitions.Camp.Jobs.TryGetRole(id: survivor.Role, role: out JobRole? role)
                && role.Work.Contains(item: JobWork.Craft, equalityComparer: StringComparer.Ordinal)
                && RunCampSites.InReach(world: world, definitions: definitions, survivor: survivor,
                        structure: structure));
    }

    /// <summary>
    /// Is true for a bench that the game can write, whatever its workshop is: it is not empty, its numbers are not
    /// below 0 and not above the highest store of a level, the queue is no longer than its limit, every product has a
    /// recipe, and the work is below the time of the first recipe, or 0 without a queue.
    /// </summary>
    private static bool Sound(RunDefinitions definitions, WorkshopBench bench)
    {
        decimal time = bench.Queue.IsEmpty ? 0
                : Recipe(definitions: definitions, productId: bench.Queue[0])?.Milliseconds ?? 0;
        return !bench.Empty && bench.Wood is >= 0 and <= CampBuildingsReader.MaximumStore
                && bench.Products.Length <= CampBuildingsReader.MaximumStore
                && bench.Queue.Length <= definitions.Camp.Buildings.QueueLimit
                && bench.Queue.Concat(second: bench.Products).All(predicate: product =>
                        Recipe(definitions: definitions, productId: product) is not null)
                && (bench.Queue.IsEmpty ? bench.Work == 0 : bench.Work >= 0 && bench.Work < time);
    }
}

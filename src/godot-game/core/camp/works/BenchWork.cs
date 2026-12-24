using System;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The rules of a workshop bench (specification 17.9, Workshop) and its check at a restore. Every number comes from
/// buildings.json. There is no chance and no clock of the machine in it.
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

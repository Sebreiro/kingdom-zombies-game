using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The bench of one workshop (specification 17.9, Workshop): the wood on it, the queue of products, the work done on
/// the first product of the queue and the finished recipes that wait for the way to the stash.
/// <para>
/// The wood of a recipe is used up when the product is finished, not when the work begins. So a product that leaves
/// the queue before that costs no wood, and only the time worked on it is lost.
/// </para>
/// <para>
/// The bench names no survivor and no item. So a new job, a death or a player who takes the master leaves no claim
/// on it, and the next master goes on where the last one stopped. An empty bench has no row in the works section.
/// </para>
/// </summary>
internal sealed record WorkshopBench
{
    /// <summary>Creates a bench.</summary>
    internal WorkshopBench(string siteId, int wood, ImmutableArray<string> queue, decimal work,
            ImmutableArray<FinishedRecipe> products)
    {
        SiteId = siteId;
        Wood = wood;
        Queue = queue.IsDefault ? [] : queue;
        Work = work;
        Products = products.IsDefault ? [] : products;
    }

    /// <summary>Gets the ID of the workshop record.</summary>
    internal string SiteId { get; }

    /// <summary>Gets the wood on the bench.</summary>
    internal int Wood { get; }

    /// <summary>Gets the product ids that wait to be made; the first one is the product in work.</summary>
    internal ImmutableArray<string> Queue { get; }

    /// <summary>Gets the work done on the first product of the queue, in exact milliseconds.</summary>
    internal decimal Work { get; }

    /// <summary>Gets the finished recipes, one entry for each, the oldest first.</summary>
    internal ImmutableArray<FinishedRecipe> Products { get; }

    /// <summary>Gets whether the bench holds nothing at all, so that it needs no row.</summary>
    internal bool Empty => Wood == 0 && Queue.IsEmpty && Work == 0 && Products.IsEmpty;

    /// <summary>Gives the bench with the product at the end of the queue.</summary>
    internal WorkshopBench Queued(string productId)
    {
        return new WorkshopBench(siteId: SiteId, wood: Wood, queue: Queue.Add(item: productId), work: Work,
                products: Products);
    }

    /// <summary>Gives the bench with this much more wood on it.</summary>
    internal WorkshopBench Stocked(int wood)
    {
        return new WorkshopBench(siteId: SiteId, wood: checked(Wood + wood), queue: Queue, work: Work,
                products: Products);
    }

    /// <summary>Gives the bench with this work done on the first product of the queue.</summary>
    internal WorkshopBench Advanced(decimal work)
    {
        return new WorkshopBench(siteId: SiteId, wood: Wood, queue: Queue, work: work, products: Products);
    }

    /// <summary>
    /// Gives the bench after the first product of the queue is finished: the wood of the recipe is used up, the
    /// product joins the finished ones and the work starts at 0 again. The caller checked that the bench has the wood.
    /// </summary>
    internal WorkshopBench Finished(WorkshopRecipe recipe)
    {
        return new WorkshopBench(siteId: SiteId, wood: Wood - recipe.Wood, queue: Queue.RemoveAt(index: 0), work: 0,
                products: Products.Add(item: new FinishedRecipe(productId: recipe.ProductId,
                        quantity: recipe.Quantity)));
    }

    /// <summary>Gives the bench without the finished recipe at this place.</summary>
    internal WorkshopBench Taken(int index)
    {
        return new WorkshopBench(siteId: SiteId, wood: Wood, queue: Queue, work: Work,
                products: Products.RemoveAt(index: index));
    }

    /// <summary>
    /// Gives the bench without the queue entry at this place. The work belongs to the first entry, so it is lost with
    /// it and stays when a later entry leaves. The wood stays on the bench in any case.
    /// </summary>
    internal WorkshopBench Unqueued(int index)
    {
        return new WorkshopBench(siteId: SiteId, wood: Wood, queue: Queue.RemoveAt(index: index),
                work: index == 0 ? 0 : Work, products: Products);
    }

    /// <summary>Gets the bench of the workshop, or an empty one when it has no row.</summary>
    internal static WorkshopBench Of(CampWorksState state, string siteId)
    {
        return state.Benches.FirstOrDefault(predicate: row => StringComparer.Ordinal.Equals(x: row.SiteId, y: siteId))
                ?? new WorkshopBench(siteId: siteId, wood: 0, queue: [], work: 0, products: []);
    }

    /// <summary>
    /// Gives the works section with this bench in its ordinal place. An empty bench loses its row. A shorter queue
    /// moves <see cref="CampWorksState.QueueMoves"/> on, whatever the reason is. The same instance comes back when the
    /// section already says so.
    /// </summary>
    internal static CampWorksState Put(CampWorksState state, WorkshopBench bench)
    {
        bool left = bench.Queue.Length < Of(state: state, siteId: bench.SiteId).Queue.Length;
        CampWorksState counted = left
                ? state with { QueueMoves = (state.QueueMoves + 1) % CampWorksState.QueueMovesEnd } : state;
        return counted.WithBenches(benches: [.. state.Benches
                .Where(predicate: row => !StringComparer.Ordinal.Equals(x: row.SiteId, y: bench.SiteId))
                .Append(element: bench).Where(predicate: row => !row.Empty)
                .OrderBy(keySelector: row => row.SiteId, comparer: StringComparer.Ordinal)]);
    }
}

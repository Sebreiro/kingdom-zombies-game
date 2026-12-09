using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One structure tier with its prices, work, valuation, fee, prerequisites and guard sockets.</summary>
internal sealed record StructureTier
{
    internal StructureTier(string id, StructureKind kind, int tier, decimal maximumHealth, int price,
            decimal workerMilliseconds, int? rebuildPrice, decimal? rebuildWorkerMilliseconds, int fullValuation,
            int repairFee, int requiredCompletedMainTier, string? previousTierId, ImmutableArray<string> socketIds,
            string? guardProfileId, PixelRect? collisionPixels = null)
    {
        Id = id;
        Kind = kind;
        Tier = tier;
        MaximumHealth = maximumHealth;
        Price = price;
        WorkerMilliseconds = workerMilliseconds;
        RebuildPrice = rebuildPrice;
        RebuildWorkerMilliseconds = rebuildWorkerMilliseconds;
        FullValuation = fullValuation;
        RepairFee = repairFee;
        RequiredCompletedMainTier = requiredCompletedMainTier;
        PreviousTierId = previousTierId;
        SocketIds = socketIds;
        GuardProfileId = guardProfileId;
        CollisionPixels = collisionPixels;
    }

    internal string Id { get; }
    internal StructureKind Kind { get; }
    internal int Tier { get; }
    internal decimal MaximumHealth { get; }
    internal int Price { get; }
    internal decimal WorkerMilliseconds { get; }
    internal int? RebuildPrice { get; }
    internal decimal? RebuildWorkerMilliseconds { get; }
    internal int FullValuation { get; }
    internal int RepairFee { get; }
    internal int RequiredCompletedMainTier { get; }
    internal string? PreviousTierId { get; }
    internal ImmutableArray<string> SocketIds { get; }
    internal string? GuardProfileId { get; }

    /// <summary>
    /// Gets the gameplay body of the tier in its authored art frame (DT-10 <c>collision.rect</c>; walls and
    /// towers only). Its bottom-centre stands on the structure contact; RunCampGuards uses it for the C-07
    /// socket conversion.
    /// </summary>
    internal PixelRect? CollisionPixels { get; }
}

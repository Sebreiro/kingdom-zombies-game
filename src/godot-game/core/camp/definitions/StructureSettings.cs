using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>DT-10 tiers, clearing prices and the construction and repair rules.</summary>
internal sealed record StructureSettings
{
    internal StructureSettings(ImmutableArray<StructureTier> tiers, ImmutableArray<ClearingPrice> clearingPrices,
            decimal unfinishedHealthFraction, decimal repairFraction, int minimumRepairFee,
            decimal repairHealthPerWorkerSecond, int startingMainValuation)
    {
        Tiers = tiers;
        ClearingPrices = clearingPrices;
        UnfinishedHealthFraction = unfinishedHealthFraction;
        RepairFraction = repairFraction;
        MinimumRepairFee = minimumRepairFee;
        RepairHealthPerWorkerSecond = repairHealthPerWorkerSecond;
        StartingMainValuation = startingMainValuation;
    }

    internal ImmutableArray<StructureTier> Tiers { get; }
    internal ImmutableArray<ClearingPrice> ClearingPrices { get; }
    internal decimal UnfinishedHealthFraction { get; }
    internal decimal RepairFraction { get; }
    internal int MinimumRepairFee { get; }
    internal decimal RepairHealthPerWorkerSecond { get; }
    internal int StartingMainValuation { get; }

    internal StructureTier Tier(StructureKind kind, int tier)
    {
        return Tiers.FirstOrDefault(predicate: candidate => candidate.Kind == kind && candidate.Tier == tier)
                ?? throw new InvalidOperationException(message: kind + " tier " + tier);
    }
}

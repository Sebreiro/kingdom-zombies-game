namespace KingdomZombies.Core.Camp.Resources;

/// <summary>The detached form of one harvest row.</summary>
internal sealed class CampHarvestData
{
    /// <summary>Gets the gatherer's survivor ID.</summary>
    public required string SurvivorId { get; init; }

    /// <summary>Gets the worked plant's ID.</summary>
    public required string PlantId { get; init; }

    /// <summary>Gets the work toward the next unit, in milliseconds.</summary>
    public required decimal WorkMilliseconds { get; init; }
}

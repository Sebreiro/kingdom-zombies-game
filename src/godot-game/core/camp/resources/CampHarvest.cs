namespace KingdomZombies.Core.Camp.Resources;

/// <summary>
/// One gatherer's uncollected work at one plant. Work progress lives with the work target, like an order's
/// WorkDone; the survivor's activity record stays its single activity record (C-14).
/// </summary>
internal sealed record CampHarvest
{
    /// <summary>Creates a harvest row.</summary>
    internal CampHarvest(string survivorId, string plantId, decimal workMilliseconds)
    {
        SurvivorId = survivorId;
        PlantId = plantId;
        WorkMilliseconds = workMilliseconds;
    }

    /// <summary>Gets the gatherer's survivor ID.</summary>
    internal string SurvivorId { get; }

    /// <summary>Gets the worked plant's ID.</summary>
    internal string PlantId { get; }

    /// <summary>Gets the work done toward the next unit, in exact milliseconds.</summary>
    internal decimal WorkMilliseconds { get; }
}

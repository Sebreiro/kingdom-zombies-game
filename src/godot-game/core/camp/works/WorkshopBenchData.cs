namespace KingdomZombies.Core.Camp.Works;

/// <summary>The saved form of one workshop bench.</summary>
internal sealed class WorkshopBenchData
{
    /// <summary>Gets the ID of the workshop record.</summary>
    public required string SiteId { get; init; }

    /// <summary>Gets the wood on the bench.</summary>
    public required int Wood { get; init; }

    /// <summary>Gets the product ids of the queue, the product in work first.</summary>
    public required string[] Queue { get; init; }

    /// <summary>Gets the work done on the first product of the queue, in milliseconds.</summary>
    public required decimal Work { get; init; }

    /// <summary>Gets the product ids of the finished recipes, the oldest first.</summary>
    public required string[] Products { get; init; }
}

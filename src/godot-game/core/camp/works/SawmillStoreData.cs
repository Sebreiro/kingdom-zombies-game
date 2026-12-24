namespace KingdomZombies.Core.Camp.Works;

/// <summary>The saved form of one sawmill store.</summary>
internal sealed class SawmillStoreData
{
    /// <summary>Gets the ID of the sawmill record.</summary>
    public required string Id { get; init; }

    /// <summary>Gets the wood in the store.</summary>
    public required int Wood { get; init; }

    /// <summary>Gets the work toward the next wood, in milliseconds.</summary>
    public required decimal WorkMilliseconds { get; init; }
}

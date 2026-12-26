namespace KingdomZombies.Core.Campaign.Portals;

/// <summary>
/// The health and the defense history of one portal. Whether it closes the way for survivors stands only in the
/// territory row with the same ID. Times are milliseconds of the run.
/// </summary>
internal sealed record CampaignPortal
{
    public required string Id { get; init; }

    /// <summary>Is 0 exactly when <see cref="DestroyedAt"/> has a value.</summary>
    public required decimal Health { get; init; }

    public required long? DestroyedAt { get; init; }
    public required long? LastDefenseAt { get; init; }

    /// <summary>The number of defense waves so far. It numbers the next one.</summary>
    public required int Defenses { get; init; }
}

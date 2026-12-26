namespace KingdomZombies.Foundation.Campaign;

/// <summary>One player who controls a living survivor.</summary>
internal sealed record CampaignPlayer
{
    /// <summary>Gets the player number, 1 to 4.</summary>
    internal int Slot { get; init; }

    internal string Name { get; init; } = "";

    internal string SurvivorId { get; init; } = "";

    internal double X { get; init; }

    /// <summary>Gets whether this is the player of this computer.</summary>
    internal bool Own { get; init; }
}

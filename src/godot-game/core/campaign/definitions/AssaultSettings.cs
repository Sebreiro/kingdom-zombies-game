namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>The DT-15 rules of warriors and squads: ranges in subunits, the interval in milliseconds.</summary>
internal sealed record AssaultSettings
{
    internal AssaultSettings(int price, int squadSize, int preferredMelee, int preferredArchers, long insideWall,
            long interactionRange, long threatEngagement, long archerFiring, decimal rebalanceInterval)
    {
        Price = price;
        SquadSize = squadSize;
        PreferredMelee = preferredMelee;
        PreferredArchers = preferredArchers;
        InsideWall = insideWall;
        InteractionRange = interactionRange;
        ThreatEngagement = threatEngagement;
        ArcherFiring = archerFiring;
        RebalanceInterval = rebalanceInterval;
    }

    internal int Price { get; }
    internal int SquadSize { get; }
    internal int PreferredMelee { get; }
    internal int PreferredArchers { get; }
    internal long InsideWall { get; }
    internal long InteractionRange { get; }
    internal long ThreatEngagement { get; }
    internal long ArcherFiring { get; }
    internal decimal RebalanceInterval { get; }
}

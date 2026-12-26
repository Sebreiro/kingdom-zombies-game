using KingdomZombies.Core.Camp.Sites;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>The side that one warrior guards, left or right.</summary>
internal sealed record WarriorSide
{
    public required string SurvivorId { get; init; }
    public required SiteSide Side { get; init; }
}

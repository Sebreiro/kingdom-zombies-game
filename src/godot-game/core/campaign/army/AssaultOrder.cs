using System.Collections.Immutable;
using KingdomZombies.Core.Camp.Sites;

namespace KingdomZombies.Core.Campaign.Army;

/// <summary>
/// The paid squad order of one side, left or right. Two orders with equal members can be unequal, because an array
/// is compared by reference.
/// </summary>
internal sealed record AssaultOrder
{
    public required string Id { get; init; }
    public required SiteSide Side { get; init; }
    public required string PortalId { get; init; }
    public required AssaultPhase Phase { get; init; }
    public required ImmutableArray<string> Members { get; init; }

    /// <summary>The survivor who paid.</summary>
    public required string Payer { get; init; }

    public required long StartedAt { get; init; }
}

namespace KingdomZombies.Core.Camp.Sites;

internal sealed class CampStructureData
{
    public required string Id { get; init; }
    public required SiteKind Kind { get; init; }
    public required SiteSide Side { get; init; }
    public required long X { get; init; }
    public required int CompletedTier { get; init; }
    public required int LastCompletedTier { get; init; }
    public required SiteOrderData? Order { get; init; }
}

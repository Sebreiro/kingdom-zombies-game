namespace KingdomZombies.Core.Camp.Sites;

internal sealed record CampStructure
{
    internal CampStructure(string id, SiteKind kind, SiteSide side, long x, int completedTier, int lastCompletedTier,
            SiteOrder? order)
    {
        Id = id;
        Kind = kind;
        Side = side;
        X = x;
        CompletedTier = completedTier;
        LastCompletedTier = lastCompletedTier;
        Order = order;
    }

    internal string Id { get; }
    internal SiteKind Kind { get; }
    internal SiteSide Side { get; }
    internal long X { get; }
    internal int CompletedTier { get; }
    internal int LastCompletedTier { get; }
    internal SiteOrder? Order { get; }

    internal CampStructure WithOrder(SiteOrder? order)
    {
        return new CampStructure(id: Id, kind: Kind, side: Side, x: X, completedTier: CompletedTier,
                lastCompletedTier: LastCompletedTier, order: order);
    }
}

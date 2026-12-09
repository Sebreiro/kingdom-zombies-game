using KingdomZombies.Core.Camp.Sites;

namespace KingdomZombies.Core.Camp.Territory;

internal sealed record TerritoryClearing
{
    internal TerritoryClearing(string id, SiteSide side, long x, bool cleared, SiteOrder? order)
    {
        Id = id;
        Side = side;
        X = x;
        Cleared = cleared;
        Order = order;
    }

    internal string Id { get; }
    internal SiteSide Side { get; }
    internal long X { get; }
    internal bool Cleared { get; }
    internal SiteOrder? Order { get; }

    /// <summary>Returns a copy with the order replaced and every other member kept.</summary>
    internal TerritoryClearing WithOrder(SiteOrder? order)
    {
        return new TerritoryClearing(id: Id, side: Side, x: X, cleared: Cleared, order: order);
    }
}

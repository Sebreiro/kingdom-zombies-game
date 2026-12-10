namespace KingdomZombies.Core.Camp.Sites;

internal sealed record CampSiteRow
{
    internal CampSiteRow(string id, SiteKind kind, SiteSide side, long x, int tier, SiteState state, decimal? health,
            decimal? maximum, SiteOrderKind? order, int? orderTier, decimal? workDone, decimal? workTotal, int workers,
            SiteWaiting? waiting)
    {
        Id = id;
        Kind = kind;
        Side = side;
        X = x;
        Tier = tier;
        State = state;
        Health = health;
        Maximum = maximum;
        Order = order;
        OrderTier = orderTier;
        WorkDone = workDone;
        WorkTotal = workTotal;
        Workers = workers;
        Waiting = waiting;
    }

    internal string Id { get; }
    internal SiteKind Kind { get; }
    internal SiteSide Side { get; }
    internal long X { get; }
    internal int Tier { get; }
    internal SiteState State { get; }
    internal decimal? Health { get; }
    internal decimal? Maximum { get; }
    internal SiteOrderKind? Order { get; }
    internal int? OrderTier { get; }
    internal decimal? WorkDone { get; }
    internal decimal? WorkTotal { get; }
    internal int Workers { get; }
    internal SiteWaiting? Waiting { get; }
}

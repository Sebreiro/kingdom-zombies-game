using KingdomZombies.Core.Camp.Sites;

namespace KingdomZombies.Core.Camp.Territory;

internal sealed record TerritoryPortal
{
    internal TerritoryPortal(string id, SiteSide side, long x, bool active)
    {
        Id = id;
        Side = side;
        X = x;
        Active = active;
    }

    internal string Id { get; }
    internal SiteSide Side { get; }
    internal long X { get; }
    internal bool Active { get; }
}

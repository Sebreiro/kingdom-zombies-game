namespace KingdomZombies.Core.Camp.Territory;

internal sealed record PortalRow
{
    internal PortalRow(string id, long x, bool active)
    {
        Id = id;
        X = x;
        Active = active;
    }

    internal string Id { get; }
    internal long X { get; }
    internal bool Active { get; }
}

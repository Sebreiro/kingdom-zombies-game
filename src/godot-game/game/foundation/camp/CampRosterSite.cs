namespace KingdomZombies.Foundation.Camp;

internal sealed record CampRosterSite
{
    internal CampRosterSite(string id, string kind, string side, long x)
    {
        Id = id;
        Kind = kind;
        Side = side;
        X = x;
    }

    internal string Id { get; init; }
    internal string Kind { get; init; }
    internal string Side { get; init; }
    internal long X { get; init; }
}

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// One public Sites row with 07-05's fields (enum names as strings). Side is Left, Right or Center: the side of the
/// camp the site stands on.
/// </summary>
internal sealed record CampCueSite
{
    internal CampCueSite(string id, string kind, string side, long x, int tier, string state, double? health,
            double? maximum, string? order, int? orderTier, double? workDone, double? workTotal, int workers,
            string? waiting)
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

    internal string Id { get; init; }
    internal string Kind { get; init; }
    internal string Side { get; init; }
    internal long X { get; init; }
    internal int Tier { get; init; }
    internal string State { get; init; }
    internal double? Health { get; init; }
    internal double? Maximum { get; init; }
    internal string? Order { get; init; }
    internal int? OrderTier { get; init; }
    internal double? WorkDone { get; init; }
    internal double? WorkTotal { get; init; }
    internal int Workers { get; init; }
    internal string? Waiting { get; init; }
}

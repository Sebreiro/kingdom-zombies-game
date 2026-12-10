namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The archers, range, damage and interval of one guard profile tier.</summary>
internal sealed record GuardProfile
{
    internal GuardProfile(string id, int tier, int archers, long rangeSubunits, decimal damage,
            decimal intervalMilliseconds)
    {
        Id = id;
        Tier = tier;
        Archers = archers;
        RangeSubunits = rangeSubunits;
        Damage = damage;
        IntervalMilliseconds = intervalMilliseconds;
    }

    internal string Id { get; }
    internal int Tier { get; }
    internal int Archers { get; }
    internal long RangeSubunits { get; }
    internal decimal Damage { get; }
    internal decimal IntervalMilliseconds { get; }
}

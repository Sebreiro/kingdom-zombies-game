using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// The rules of foraging: the search time, the nearest and farthest distance outside the camp border, the weight
/// of finding nothing, and the finds in authored order.
/// </summary>
internal sealed record ForageSettings
{
    internal ForageSettings(decimal searchMilliseconds, long minimumSubunits, long maximumSubunits,
            int nothingWeight, ImmutableArray<ForageFind> finds)
    {
        SearchMilliseconds = searchMilliseconds;
        MinimumSubunits = minimumSubunits;
        MaximumSubunits = maximumSubunits;
        NothingWeight = nothingWeight;
        Finds = finds;
    }

    internal decimal SearchMilliseconds { get; }
    internal long MinimumSubunits { get; }
    internal long MaximumSubunits { get; }
    internal int NothingWeight { get; }
    internal ImmutableArray<ForageFind> Finds { get; }
}

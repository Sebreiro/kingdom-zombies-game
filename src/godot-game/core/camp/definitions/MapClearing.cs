using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>A forest clearing with the sites it unlocks and its trees.</summary>
internal sealed record MapClearing
{
    internal MapClearing(string id, MapSide side, int ordinal, long xSubunits, long extentSubunits,
            ImmutableArray<string> unlocks, ImmutableArray<ClearingTree> trees)
    {
        Id = id;
        Side = side;
        Ordinal = ordinal;
        XSubunits = xSubunits;
        ExtentSubunits = extentSubunits;
        Unlocks = unlocks;
        Trees = trees;
    }

    internal string Id { get; }
    internal MapSide Side { get; }
    internal int Ordinal { get; }
    internal long XSubunits { get; }
    internal long ExtentSubunits { get; }
    internal ImmutableArray<string> Unlocks { get; }
    internal ImmutableArray<ClearingTree> Trees { get; }
}

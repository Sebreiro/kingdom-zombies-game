using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Territory;

internal sealed record CampTerritoryState
{
    internal CampTerritoryState(ImmutableArray<TerritoryPortal> portals, ImmutableArray<TerritoryClearing> clearings)
    {
        Portals = portals;
        Clearings = clearings;
    }

    internal ImmutableArray<TerritoryPortal> Portals { get; }
    internal ImmutableArray<TerritoryClearing> Clearings { get; }
}

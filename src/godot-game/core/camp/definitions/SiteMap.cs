using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The DT-09 camp map: edges, portals, wall and tower sites, clearings, plants and zones.</summary>
internal sealed record SiteMap
{
    internal SiteMap(long leftEdgeSubunits, long rightEdgeSubunits, ImmutableArray<MapPortal> portals,
            ImmutableArray<StructureSite> walls, ImmutableArray<StructureSite> towers,
            ImmutableArray<MapClearing> clearings, ImmutableArray<PlantSite> plants,
            ImmutableArray<WildlifeZone> wildlifeZones)
    {
        LeftEdgeSubunits = leftEdgeSubunits;
        RightEdgeSubunits = rightEdgeSubunits;
        Portals = portals;
        Walls = walls;
        Towers = towers;
        Clearings = clearings;
        Plants = plants;
        WildlifeZones = wildlifeZones;
    }

    internal long LeftEdgeSubunits { get; }
    internal long RightEdgeSubunits { get; }
    internal ImmutableArray<MapPortal> Portals { get; }
    internal ImmutableArray<StructureSite> Walls { get; }
    internal ImmutableArray<StructureSite> Towers { get; }
    internal ImmutableArray<MapClearing> Clearings { get; }
    internal ImmutableArray<PlantSite> Plants { get; }
    internal ImmutableArray<WildlifeZone> WildlifeZones { get; }
}

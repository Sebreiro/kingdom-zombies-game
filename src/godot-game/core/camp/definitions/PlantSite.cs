namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>A placed food plant of one DT-08 kind.</summary>
internal sealed record PlantSite
{
    internal PlantSite(string id, MapSide side, string kind, long xSubunits, long interactionRadiusSubunits)
    {
        Id = id;
        Side = side;
        Kind = kind;
        XSubunits = xSubunits;
        InteractionRadiusSubunits = interactionRadiusSubunits;
    }

    internal string Id { get; }
    internal MapSide Side { get; }
    internal string Kind { get; }
    internal long XSubunits { get; }
    internal long InteractionRadiusSubunits { get; }
}

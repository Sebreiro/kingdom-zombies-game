namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>A wildlife zone, the closed interval of its centre plus or minus half its width.</summary>
internal sealed record WildlifeZone
{
    internal WildlifeZone(string id, MapSide side, long centerSubunits, long widthSubunits)
    {
        Id = id;
        Side = side;
        CenterSubunits = centerSubunits;
        WidthSubunits = widthSubunits;
    }

    internal string Id { get; }
    internal MapSide Side { get; }
    internal long CenterSubunits { get; }
    internal long WidthSubunits { get; }
}

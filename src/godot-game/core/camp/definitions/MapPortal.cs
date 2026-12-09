namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>A portal with its rank from the main building on its side and its survivor blocker.</summary>
internal sealed record MapPortal
{
    internal MapPortal(string id, MapSide side, int ordinal, long xSubunits, SubunitRect blocker,
            long interactionRadiusSubunits)
    {
        Id = id;
        Side = side;
        Ordinal = ordinal;
        XSubunits = xSubunits;
        Blocker = blocker;
        InteractionRadiusSubunits = interactionRadiusSubunits;
    }

    internal string Id { get; }
    internal MapSide Side { get; }
    internal int Ordinal { get; }
    internal long XSubunits { get; }
    internal SubunitRect Blocker { get; }
    internal long InteractionRadiusSubunits { get; }
}

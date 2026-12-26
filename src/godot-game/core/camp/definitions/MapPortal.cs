namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// A portal with its rank from the main building on its side, its survivor blocker, its hit box above the ground and
/// the place where its zombies appear.
/// </summary>
internal sealed record MapPortal
{
    internal MapPortal(string id, MapSide side, int ordinal, long xSubunits, SubunitRect blocker,
            long interactionRadiusSubunits, long spawnXSubunits, SubunitRect hitBox)
    {
        Id = id;
        Side = side;
        Ordinal = ordinal;
        XSubunits = xSubunits;
        Blocker = blocker;
        InteractionRadiusSubunits = interactionRadiusSubunits;
        SpawnXSubunits = spawnXSubunits;
        HitBox = hitBox;
    }

    internal string Id { get; }
    internal MapSide Side { get; }
    internal int Ordinal { get; }
    internal long XSubunits { get; }
    internal SubunitRect Blocker { get; }
    internal long InteractionRadiusSubunits { get; }
    internal long SpawnXSubunits { get; }
    internal SubunitRect HitBox { get; }
}

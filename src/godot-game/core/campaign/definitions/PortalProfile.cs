using KingdomZombies.Core.Camp.Definitions;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>One portal of the map with the DT-15 row of its rank on its side; positions are subunits.</summary>
internal sealed record PortalProfile
{
    internal PortalProfile(string id, MapSide side, int ordinal, long x, decimal health, int defenders,
            int minimumStage, long spawnX, SubunitRect hitBox)
    {
        Id = id;
        Side = side;
        Ordinal = ordinal;
        X = x;
        Health = health;
        Defenders = defenders;
        MinimumStage = minimumStage;
        SpawnX = spawnX;
        HitBox = hitBox;
    }

    internal string Id { get; }
    internal MapSide Side { get; }
    internal int Ordinal { get; }
    internal long X { get; }
    internal decimal Health { get; }
    internal int Defenders { get; }
    internal int MinimumStage { get; }

    /// <summary>The place on the outer side of the portal where its zombies appear.</summary>
    internal long SpawnX { get; }

    /// <summary>Relative to the portal on the ground; y points down.</summary>
    internal SubunitRect HitBox { get; }
}

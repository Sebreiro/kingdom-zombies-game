using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>A wall or tower site with its clearing and the portals that must be destroyed first.</summary>
internal sealed record StructureSite
{
    internal StructureSite(string id, MapSide side, int ordinal, long xSubunits, string? clearingId,
            ImmutableArray<string> requiredDestroyedPortals, SubunitRect collision, bool blocksZombies,
            long interactionRadiusSubunits)
    {
        Id = id;
        Side = side;
        Ordinal = ordinal;
        XSubunits = xSubunits;
        ClearingId = clearingId;
        RequiredDestroyedPortals = requiredDestroyedPortals;
        Collision = collision;
        BlocksZombies = blocksZombies;
        InteractionRadiusSubunits = interactionRadiusSubunits;
    }

    internal string Id { get; }
    internal MapSide Side { get; }
    internal int Ordinal { get; }
    internal long XSubunits { get; }
    internal string? ClearingId { get; }
    internal ImmutableArray<string> RequiredDestroyedPortals { get; }
    internal SubunitRect Collision { get; }
    internal bool BlocksZombies { get; }
    internal long InteractionRadiusSubunits { get; }
}

using KingdomZombies.Core.Camp.Sites;

namespace KingdomZombies.Core.Camp.Territory;

internal sealed class TerritoryPortalData
{
    public required string Id { get; init; }
    public required SiteSide Side { get; init; }
    public required long X { get; init; }
    public required bool Active { get; init; }
}

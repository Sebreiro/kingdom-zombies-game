namespace KingdomZombies.Core.Camp.Territory;

internal sealed class CampTerritoryData
{
    public required TerritoryPortalData[] Portals { get; init; }
    public required TerritoryClearingData[] Clearings { get; init; }
}

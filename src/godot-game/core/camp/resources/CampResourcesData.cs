namespace KingdomZombies.Core.Camp.Resources;

internal sealed class CampResourcesData
{
    public required CampPlantData[] Plants { get; init; }
    public required CampAnimalData[] Animals { get; init; }
    public required int WildlifeSeed { get; init; }
    public required long WildlifeDraw { get; init; }
    public required int WildlifeDay { get; init; }

    /// <summary>Gets the last applied plant refill day.</summary>
    public required int PlantDay { get; init; }

    /// <summary>Gets the uncollected gathering work rows.</summary>
    public required CampHarvestData[] Harvests { get; init; }

    public required string RuntimeContract { get; init; }
}

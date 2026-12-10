using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Resources;

internal sealed record CampResourcesState
{
    internal CampResourcesState(ImmutableArray<CampPlant> plants, ImmutableArray<CampAnimal> animals, int wildlifeSeed,
            long wildlifeDraw, int wildlifeDay, int plantDay, ImmutableArray<CampHarvest> harvests)
    {
        Plants = plants;
        Animals = animals;
        WildlifeSeed = wildlifeSeed;
        WildlifeDraw = wildlifeDraw;
        WildlifeDay = wildlifeDay;
        PlantDay = plantDay;
        Harvests = harvests;
    }

    internal ImmutableArray<CampPlant> Plants { get; }
    internal ImmutableArray<CampAnimal> Animals { get; }
    internal int WildlifeSeed { get; }
    internal long WildlifeDraw { get; }

    /// <summary>Gets the last dawn day whose wildlife batch this section applied; 0 before the first.</summary>
    internal int WildlifeDay { get; }

    /// <summary>Gets the last dawn day whose plant refill this section applied; 0 before the first.</summary>
    internal int PlantDay { get; }

    /// <summary>Gets the uncollected gathering work, one row per gatherer at most, by survivor ID.</summary>
    internal ImmutableArray<CampHarvest> Harvests { get; }

    internal CampResourcesState WithPlants(ImmutableArray<CampPlant> plants)
    {
        return Copy(plants: plants);
    }

    internal CampResourcesState WithAnimals(ImmutableArray<CampAnimal> animals, long wildlifeDraw)
    {
        return Copy(animals: animals, wildlifeDraw: wildlifeDraw);
    }

    internal CampResourcesState WithWildlifeDay(int wildlifeDay)
    {
        return Copy(wildlifeDay: wildlifeDay);
    }

    /// <summary>Returns this state with the given applied plant refill day.</summary>
    internal CampResourcesState WithPlantDay(int plantDay)
    {
        return Copy(plantDay: plantDay);
    }

    /// <summary>Returns this state with the given harvest rows.</summary>
    internal CampResourcesState WithHarvests(ImmutableArray<CampHarvest> harvests)
    {
        return Copy(harvests: harvests);
    }

    private CampResourcesState Copy(ImmutableArray<CampPlant>? plants = null,
            ImmutableArray<CampAnimal>? animals = null, long? wildlifeDraw = null, int? wildlifeDay = null,
            int? plantDay = null, ImmutableArray<CampHarvest>? harvests = null)
    {
        return new CampResourcesState(plants: plants ?? Plants, animals: animals ?? Animals, wildlifeSeed: WildlifeSeed,
                wildlifeDraw: wildlifeDraw ?? WildlifeDraw, wildlifeDay: wildlifeDay ?? WildlifeDay,
                plantDay: plantDay ?? PlantDay, harvests: harvests ?? Harvests);
    }
}

namespace KingdomZombies.Core.Camp.People;

/// <summary>
/// The people of the camp and their limit. The limit is the smaller of the places of the camp and the total cap.
/// </summary>
internal sealed record CampPeopleLimits
{
    internal CampPeopleLimits(int population, int populationCap)
    {
        Population = population;
        PopulationCap = populationCap;
    }

    internal int Population { get; }
    internal int PopulationCap { get; }
}

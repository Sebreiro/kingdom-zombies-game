namespace KingdomZombies.Core.Camp.People;

internal sealed record CampPeopleLimits
{
    internal CampPeopleLimits(int fireside, int firesideLimit, int population, int populationCap)
    {
        Fireside = fireside;
        FiresideLimit = firesideLimit;
        Population = population;
        PopulationCap = populationCap;
    }

    internal int Fireside { get; }
    internal int FiresideLimit { get; }
    internal int Population { get; }
    internal int PopulationCap { get; }
}

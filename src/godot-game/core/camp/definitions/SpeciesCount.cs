namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The number of one prey species introduced in each zone at dawn.</summary>
internal sealed record SpeciesCount
{
    internal SpeciesCount(string species, int count)
    {
        Species = species;
        Count = count;
    }

    internal string Species { get; }
    internal int Count { get; }
}

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One clearing tree with the middle of its trunk, from the clearing centre.</summary>
internal sealed record ClearingTree
{
    internal ClearingTree(long offsetSubunits, string species)
    {
        OffsetSubunits = offsetSubunits;
        Species = species;
    }

    internal long OffsetSubunits { get; }
    internal string Species { get; }
}

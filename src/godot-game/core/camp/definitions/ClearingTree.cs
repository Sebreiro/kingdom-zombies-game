namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// One clearing tree: the middle of its trunk, from the clearing centre, and the width of the wood where the axe of a
/// person meets it.
/// </summary>
internal sealed record ClearingTree
{
    internal ClearingTree(long offsetSubunits, long widthSubunits, string species)
    {
        OffsetSubunits = offsetSubunits;
        WidthSubunits = widthSubunits;
        Species = species;
    }

    internal long OffsetSubunits { get; }
    internal long WidthSubunits { get; }
    internal string Species { get; }
}

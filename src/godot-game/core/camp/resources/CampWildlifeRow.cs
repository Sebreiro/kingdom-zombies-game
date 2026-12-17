namespace KingdomZombies.Core.Camp.Resources;

internal sealed record CampWildlifeRow
{
    internal CampWildlifeRow(string id, string species, decimal x, int facing)
    {
        Id = id;
        Species = species;
        X = x;
        Facing = facing;
    }

    internal string Id { get; }
    internal string Species { get; }
    internal decimal X { get; }
    internal int Facing { get; }
}

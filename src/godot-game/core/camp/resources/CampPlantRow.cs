namespace KingdomZombies.Core.Camp.Resources;

internal sealed record CampPlantRow
{
    internal CampPlantRow(string id, string food, long x, int stock)
    {
        Id = id;
        Food = food;
        X = x;
        Stock = stock;
    }

    internal string Id { get; }
    internal string Food { get; }
    internal long X { get; }
    internal int Stock { get; }
}

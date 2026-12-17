namespace KingdomZombies.Core.Camp.Resources;

internal sealed record CampAnimal
{
    internal CampAnimal(string id, string species, string zone, int day, decimal x, int facing, decimal health)
    {
        Id = id;
        Species = species;
        Zone = zone;
        Day = day;
        X = x;
        Facing = facing;
        Health = health;
    }

    internal string Id { get; }
    internal string Species { get; }
    internal string Zone { get; }
    internal int Day { get; }
    internal decimal X { get; }
    internal int Facing { get; }
    internal decimal Health { get; }
}

namespace KingdomZombies.Core.World;

internal readonly record struct WorldHostile
{
    internal WorldHostile(string id, WorldPoint contact)
    {
        Id = id;
        Contact = contact;
    }

    internal string Id { get; }
    internal WorldPoint Contact { get; }
}

namespace KingdomZombies.Core.World;

internal readonly record struct WorldAnchor
{
    internal WorldAnchor(string id, WorldPoint contact, WorldAccess kind)
    {
        Id = id;
        Contact = contact;
        Kind = kind;
    }

    internal string Id { get; }
    internal WorldPoint Contact { get; }
    internal WorldAccess Kind { get; }
}

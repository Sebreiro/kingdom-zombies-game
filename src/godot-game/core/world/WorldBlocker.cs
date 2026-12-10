namespace KingdomZombies.Core.World;

internal readonly record struct WorldBlocker
{
    internal WorldBlocker(string id, WorldPoint minimum, WorldPoint maximum)
    {
        Id = id;
        Minimum = minimum;
        Maximum = maximum;
    }

    internal string Id { get; }
    internal WorldPoint Minimum { get; }
    internal WorldPoint Maximum { get; }
}

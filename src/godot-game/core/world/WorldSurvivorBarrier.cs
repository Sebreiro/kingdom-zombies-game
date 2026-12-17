namespace KingdomZombies.Core.World;

/// <summary>
/// A survivor-only movement barrier of an active portal. Arrows, melee, access and borders ignore it; non-hostile
/// survivor collision at its faces belongs to 07-10.
/// </summary>
internal readonly record struct WorldSurvivorBarrier
{
    internal WorldSurvivorBarrier(string id, WorldPoint minimum, WorldPoint maximum)
    {
        Id = id;
        Minimum = minimum;
        Maximum = maximum;
    }

    internal string Id { get; }
    internal WorldPoint Minimum { get; }
    internal WorldPoint Maximum { get; }
}

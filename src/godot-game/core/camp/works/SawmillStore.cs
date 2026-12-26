namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The store of one sawmill: the wood in it and the work toward the next wood. A sawmill has a row only while one
/// of the two is above 0.
/// </summary>
internal sealed record SawmillStore
{
    /// <summary>Creates a store row.</summary>
    internal SawmillStore(string id, int wood, decimal workMilliseconds)
    {
        Id = id;
        Wood = wood;
        WorkMilliseconds = workMilliseconds;
    }

    /// <summary>Gets the ID of the sawmill record.</summary>
    internal string Id { get; }

    /// <summary>Gets the wood in the store.</summary>
    internal int Wood { get; }

    /// <summary>Gets the work done toward the next wood, in exact milliseconds of one lumberjack.</summary>
    internal decimal WorkMilliseconds { get; }
}

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// One running forage trip of one survivor (specification 17.9, Foraging): the spot outside the camp and the
/// daylight time that the survivor has searched there.
/// </summary>
internal sealed record ForageTrip
{
    internal ForageTrip(string survivorId, long x, decimal workMilliseconds)
    {
        SurvivorId = survivorId;
        X = x;
        WorkMilliseconds = workMilliseconds;
    }

    /// <summary>Gets the ID of the survivor that forages.</summary>
    internal string SurvivorId { get; }

    /// <summary>Gets the place of the spot on the ground, in world subunits.</summary>
    internal long X { get; }

    /// <summary>Gets the daylight time searched at the spot, in exact milliseconds.</summary>
    internal decimal WorkMilliseconds { get; }
}

namespace KingdomZombies.Inspection.Camp;

/// <summary>The numbers of one level of a camp building, as the definitions of the camp document give them.</summary>
internal sealed record CampSiteLevel
{
    /// <summary>Gets the full health.</summary>
    internal required int Health { get; init; }

    /// <summary>Gets the money for the level. A destroyed building costs the same again.</summary>
    internal required int Price { get; init; }

    /// <summary>Gets the fixed fee of a repair.</summary>
    internal required int Repair { get; init; }

    /// <summary>Gets the paid work in worker-seconds.</summary>
    internal required int Work { get; init; }

    /// <summary>Gets the wood that the building stores, or 0 for a building without a store.</summary>
    internal required int Wood { get; init; }
}

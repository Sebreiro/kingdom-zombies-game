namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// The numbers of the fight effects from <c>content/config/presentation.json</c>. Times are milliseconds, distances
/// between bodies are units, and sizes are pixels of the world layer.
/// </summary>
internal sealed record FightNumbers
{
    /// <summary>Gets up to which distance an impact shows in full.</summary>
    internal required double FullRange { get; init; }

    /// <summary>Gets the distance from which on an impact shows nothing.</summary>
    internal required double Range { get; init; }

    internal required FightColour Person { get; init; }
    internal required FightColour Zombie { get; init; }

    /// <summary>Gets the colour of the acid, which is also what a bloater bleeds.</summary>
    internal required FightColour Acid { get; init; }

    internal required DropNumbers Drops { get; init; }
    internal required SpotNumbers Spots { get; init; }
    internal required PuffNumbers Mist { get; init; }
    internal required SparkNumbers Sparks { get; init; }
    internal required PuffNumbers Dust { get; init; }
    internal required SparkNumbers Fibers { get; init; }

    /// <summary>Gets how many puffs of mist and dust and how many fibres exist at once.</summary>
    internal required int DustLimit { get; init; }

    /// <summary>Gets how many sparks exist at once.</summary>
    internal required int SparkLimit { get; init; }
    internal required StainNumbers Stains { get; init; }

    /// <summary>Gets how long a hit holds the drawn time of attacker and victim.</summary>
    internal required double HitPause { get; init; }
    internal required KickNumbers Kick { get; init; }
}

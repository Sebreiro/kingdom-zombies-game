using System.Collections.Immutable;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>
/// The table values of a wave, copied when the wave was triggered, so a later stage or table does not change it.
/// Two records with equal weights can be unequal, because an array is compared by reference.
/// </summary>
internal sealed record WaveInputs
{
    public required int Stage { get; init; }
    public required int Count { get; init; }
    public required long WindowMs { get; init; }

    /// <summary>One weight for each archetype, in archetype order.</summary>
    public required ImmutableArray<int> Weights { get; init; }

    public required string Quality { get; init; }
}

using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Sound.Library;

/// <summary>One action's sound: its variants and its place in the mix.</summary>
internal sealed record SoundCue
{
    internal required string Id { get; init; }

    /// <summary>Gets the linear volume from 0 to 1, before the volume buses.</summary>
    internal required double Gain { get; init; }

    /// <summary>Gets the random share by which the pitch goes up or down.</summary>
    internal required double Pitch { get; init; }

    /// <summary>Gets the random share by which the volume goes down.</summary>
    internal required double Spread { get; init; }

    internal required ImmutableArray<SoundSample> Samples { get; init; }
}

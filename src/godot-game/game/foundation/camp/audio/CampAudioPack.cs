using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>One parsed sample pack: its bank and its samples.</summary>
internal sealed record CampAudioPack
{
    internal CampAudioPack(CampAudioBank bank, ImmutableArray<CampAudioSample> samples)
    {
        Bank = bank;
        Samples = samples;
    }

    internal CampAudioBank Bank { get; }
    internal ImmutableArray<CampAudioSample> Samples { get; }
}

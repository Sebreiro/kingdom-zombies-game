namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>The catalog's global concurrent-play limit. The volume percentages belong to the volume buses.</summary>
internal sealed record CampAudioMix
{
    internal CampAudioMix(int concurrentLimit)
    {
        ConcurrentLimit = concurrentLimit;
    }

    internal int ConcurrentLimit { get; }
}

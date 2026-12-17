namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>The catalog's default volumes and its global concurrent-play limit.</summary>
internal sealed record CampAudioMix
{
    internal CampAudioMix(double masterPercent, double effectsPercent, double ambiencePercent, int concurrentLimit)
    {
        MasterPercent = masterPercent;
        EffectsPercent = effectsPercent;
        AmbiencePercent = ambiencePercent;
        ConcurrentLimit = concurrentLimit;
    }

    internal double MasterPercent { get; }
    internal double EffectsPercent { get; }
    internal double AmbiencePercent { get; }
    internal int ConcurrentLimit { get; }
}

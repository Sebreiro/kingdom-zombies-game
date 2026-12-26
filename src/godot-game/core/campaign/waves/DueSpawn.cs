namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>One zombie that leaves its portal: the wave, its place in the wave from 0 and the instant.</summary>
internal readonly record struct DueSpawn
{
    internal DueSpawn(CampaignWave wave, int index, long at)
    {
        Wave = wave;
        Index = index;
        At = at;
    }

    internal CampaignWave Wave { get; }
    internal int Index { get; }
    internal long At { get; }
}

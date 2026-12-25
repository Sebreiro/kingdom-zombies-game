using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Campaign.Definitions;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Holds how many waves and waiting zombies one run may have, in play and in a restored save.</summary>
internal static class WaveLimits
{
    internal const int MaximumWaves = 256;

    /// <summary>
    /// The most zombies that the waves of a run may still hold back. Without this limit a small damaged save could
    /// release 256,000 zombies in its first step. The packaged tables keep below 700: the two waves of a night have 50
    /// zombies each. Two retaliations for each of four fallen portals have 32 each. Each portal has at most four
    /// waiting defenses, because one comes every 30 s and the longest other wave holds the portal for 90 s; the six
    /// portals have 60 defenders together. The limit is ten waves of the largest size that a table may have, so the two
    /// waves of a night and the eight retaliations of every accepted table fit.
    /// </summary>
    internal const int MaximumWaiting = 10 * ProgressionReader.MaximumWaveCount;

    /// <summary>
    /// Is true while a run can take one more wave of the size and be saved and loaded again. Each rule that adds a wave
    /// asks this first, so also a run with extreme tables never writes a save that is refused. With the packaged tables
    /// there is always room.
    /// </summary>
    internal static bool HasRoom(IReadOnlyCollection<CampaignWave> waves, long trigger, int count)
    {
        return trigger < CampaignChecks.MaximumIssued && waves.Count < MaximumWaves
                && Waiting(waves: waves) + count <= MaximumWaiting;
    }

    /// <summary>Counts the zombies that the waves still hold back.</summary>
    internal static int Waiting(IEnumerable<CampaignWave> waves)
    {
        return waves.Sum(selector: wave => wave.Inputs.Count - wave.Released);
    }
}

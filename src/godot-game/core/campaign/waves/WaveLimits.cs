using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Campaign.Definitions;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>Holds how many waves and waiting zombies one run may have, in play and in a restored save.</summary>
internal static class WaveLimits
{
    internal const int MaximumWaves = 256;

    /// <summary>
    /// The most zombies that the waves of a run may still hold back: ten waves of the largest size. Without this limit
    /// a small damaged save could release 256,000 zombies in its first step. The loader refuses tables that can pass
    /// it, see <see cref="Highest"/>. The packaged tables stay below 700.
    /// </summary>
    internal const int MaximumWaiting = 10 * ProgressionReader.MaximumWaveCount;

    /// <summary>
    /// Is true while a run can take one more wave of the size and be saved and loaded again. Each rule that adds a wave
    /// asks this first, so also a run that began with other tables never writes a save that is refused. While one table
    /// stays in use there is always room, because the loader refuses a table that can need more.
    /// </summary>
    internal static bool HasRoom(IReadOnlyCollection<CampaignWave> waves, long trigger, int count)
    {
        return trigger < CampaignChecks.MaximumIssued && waves.Count < MaximumWaves
                && Waiting(waves: waves) + count <= MaximumWaiting;
    }

    /// <summary>
    /// Gets the most waves of one moment, and the most zombies in them that still wait, for a cooldown that is at least
    /// as long as the release of a defense. The worst moment has the two waves of a night, two retaliations for each
    /// fallen portal while both sides still have one, and the waiting defenses of each living portal. Only the nearest
    /// portal of a side sends other waves. Such a wave starts only while no defense is ready, so every defense that
    /// waits behind it was provoked after its start or within the delay before. From its end the portal lets out at
    /// least as many defenses as come.
    /// </summary>
    internal static (long waves, long zombies) Highest(PortalSettings portals, ProgressionSettings progression)
    {
        long regular = progression.Stages.Max(selector: stage => stage.Regular);
        long retaliation = progression.Stages.Max(selector: stage => stage.Retaliation);
        decimal own = decimal.Ceiling(d: portals.DefenseDelay) + decimal.Ceiling(d: portals.DefenseRelease);
        decimal other = decimal.Ceiling(d: Math.Max(val1: portals.RetaliationRelease,
                val2: progression.RegularRelease));
        decimal pace = decimal.Ceiling(d: portals.DefenseCooldown);
        long far = decimal.ToInt64(d: decimal.Ceiling(d: own / pace));
        long near = decimal.ToInt64(d: decimal.Ceiling(d: (own + other) / pace));
        long[] defenders = [.. portals.Profiles.Values.Select(selector: profile => (long)profile.Defenders)
                .OrderDescending()];
        (long waves, long zombies)[] cases = [.. Enumerable.Range(start: 0, count: defenders.Length - 1).Select(
                selector: fallen => (2 + (2L * fallen) + (2 * near) + ((defenders.Length - fallen - 2) * far),
                        (2 * regular) + (2 * fallen * retaliation) + (near * defenders.Take(count: 2).Sum())
                                + (far * defenders.Skip(count: 2).Take(count: defenders.Length - fallen - 2).Sum())))];
        return (cases.Max(selector: row => row.waves), cases.Max(selector: row => row.zombies));
    }

    /// <summary>Counts the zombies that the waves still hold back.</summary>
    internal static int Waiting(IEnumerable<CampaignWave> waves)
    {
        return waves.Sum(selector: wave => wave.Inputs.Count - wave.Released);
    }
}

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Campaign.Waves;

/// <summary>
/// Lets the zombies of the waves out, one source and one wave at a time. Every time follows from the waves alone, so
/// the length of a step changes nothing, and the number of living zombies has no part in it.
/// </summary>
internal static class ReleaseQueue
{
    /// <summary>
    /// Spawns every zombie that is due up to the given instant, each at its own exact time. At a dusk or dawn the
    /// instant itself is excluded, so a release due exactly at dawn has expired. The last call of a moment runs after
    /// the new waves and includes the end of the moment. Waves of a source that does not live are dropped.
    /// </summary>
    internal static CampaignFrame Release(CampaignFrame frame, long until, bool inclusive)
    {
        ImmutableArray<CampaignWave> waves = frame.Campaign.Waves;
        if (waves.IsEmpty)
        {
            return frame;
        }

        var living = frame.Campaign.Portals.Where(predicate: portal => portal.DestroyedAt is null)
                .Select(selector: portal => portal.Id).ToHashSet(comparer: StringComparer.Ordinal);
        List<CampaignWave> kept = [];
        List<DueSpawn> due = [];
        foreach (IGrouping<string, CampaignWave> line in waves.Where(predicate: wave =>
                living.Contains(item: wave.SourceId)).GroupBy(keySelector: wave => wave.SourceId,
                        comparer: StringComparer.Ordinal))
        {
            kept.AddRange(collection: Drain(line: line, last: inclusive ? until : until - 1, due: due));
        }

        if (due.Count == 0 && kept.Count == waves.Length)
        {
            return frame;
        }

        frame = frame.WithCampaign(campaign: frame.Campaign.WithWaves(waves: [.. kept.OrderBy(
                keySelector: wave => wave.Id, comparer: StringComparer.Ordinal)]));
        return ZombieSpawner.Spawn(frame: frame, due: [.. due.OrderBy(keySelector: spawn => spawn.At)
                .ThenBy(keySelector: spawn => spawn.Wave.SourceId, comparer: StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Runs the waves of one source up to an instant and gives those that are left. A wave holds its source for its
    /// whole window, so it stays after its last zombie. The free instant of a source needs no place in the state:
    /// every start that was possible has happened, so later a waiting wave is not ready yet or its source is busy.
    /// </summary>
    private static List<CampaignWave> Drain(IEnumerable<CampaignWave> line, long last, List<DueSpawn> due)
    {
        List<CampaignWave> waves = [.. line];
        long free = 0;
        while (Next(waves: waves, free: free, last: last) is { StartedAt: { } start } wave)
        {
            _ = waves.RemoveAll(match: other => StringComparer.Ordinal.Equals(x: other.Id, y: wave.Id));
            int released = wave.Released;
            for (long at = TimeOf(inputs: wave.Inputs, start: start, index: released);
                    released < wave.Inputs.Count && at <= last;
                    at = TimeOf(inputs: wave.Inputs, start: start, index: released))
            {
                due.Add(item: new DueSpawn(wave: wave, index: released, at: at));
                released++;
            }

            free = start + wave.Inputs.WindowMs;
            if (free > last)
            {
                waves.Add(item: wave with { Released = released });
                break;
            }
        }

        return waves;
    }

    /// <summary>
    /// Gets the wave that holds the source, or starts one when the source is free: at the first instant with a ready
    /// wave, and there the first by kind and trigger. A wave that is not ready yet holds back no other.
    /// </summary>
    private static CampaignWave? Next(List<CampaignWave> waves, long free, long last)
    {
        CampaignWave? running = waves.Find(match: wave => wave.StartedAt is not null);
        if (running is not null || waves.Count == 0)
        {
            return running;
        }

        long at = Math.Max(val1: free, val2: waves.Min(selector: wave => wave.ReadyAt));
        CampaignWave first = waves.Where(predicate: wave => wave.ReadyAt <= at)
                .OrderBy(keySelector: wave => wave.Kind).ThenBy(keySelector: wave => wave.Trigger).First();
        return at > last ? null : first with { StartedAt = at };
    }

    /// <summary>Spreads the zombies evenly over the window, in whole milliseconds and rounded down.</summary>
    private static long TimeOf(WaveInputs inputs, long start, int index)
    {
        return start + (index * inputs.WindowMs / inputs.Count);
    }
}

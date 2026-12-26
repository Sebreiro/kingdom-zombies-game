using System;
using System.Collections.Generic;
using System.Linq;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// Decides in which saw cycles a working sawmill moves its saw. Every cycle starts at a whole multiple of the cycle
/// time on the world clock Elapsed, so every player sees and hears the same stroke. The state at the start of a cycle
/// counts for the whole cycle: work that begins in the middle of a cycle waits for the next one, so the first stroke
/// starts at the first frame, and work that ends in the middle of a stroke lets that stroke end. The picture and the
/// sound keep an object of their own; with the same rows and the same clock both give the same answer.
/// </summary>
internal sealed class CampSawStrokes
{
    /// <summary>Gets the number of the cycle that holds a moment of the world clock; before 0 it is cycle 0.</summary>
    internal static long Cycle(long elapsed, long cycleMilliseconds)
    {
        return Math.Max(val1: elapsed, val2: 0) / cycleMilliseconds;
    }

    /// <summary>
    /// Is true while a stroke of the building runs. Call it once for each building and world frame with the flag
    /// Working of its Works row. A building that is seen for the first time in the middle of a cycle waits for the next
    /// one too.
    /// </summary>
    internal bool Runs(string id, bool working, long elapsed, long cycleMilliseconds)
    {
        long cycle = Cycle(elapsed: elapsed, cycleMilliseconds: cycleMilliseconds);
        if (_strokes.TryGetValue(key: id, value: out (long Cycle, bool Runs) stroke) && stroke.Cycle == cycle)
        {
            return stroke.Runs;
        }

        bool start = _strokes.ContainsKey(key: id) || Math.Max(val1: elapsed, val2: 0) % cycleMilliseconds == 0;
        _strokes[id] = (cycle, start && working);
        return start && working;
    }

    /// <summary>
    /// Gets the working frame that is drawn over a sawmill now, or null while it stands still: its Works row says
    /// whether it works, and the frame is the place of the world clock inside the cycle
    /// (<see cref="CampBuildingArt.Working"/>). Any other building, and a catalog without the building pack, gives
    /// null.
    /// </summary>
    internal CampArtPart? Picture(CampCueSite site, CampBuildingArt? buildings, CampWorldScene scene)
    {
        if (site.Kind is not "Sawmill" || buildings is null)
        {
            return null;
        }

        bool working = scene.Works.Any(predicate: row => StringComparer.Ordinal.Equals(x: row.Id, y: site.Id)
                && row.Working is true);
        bool runs = Runs(id: site.Id, working: working, elapsed: scene.Elapsed,
                cycleMilliseconds: buildings.SawCycleMilliseconds);
        return buildings.Working(site: site, working: runs, elapsed: scene.Elapsed);
    }

    private readonly Dictionary<string, (long Cycle, bool Runs)> _strokes = new(comparer: StringComparer.Ordinal);
}

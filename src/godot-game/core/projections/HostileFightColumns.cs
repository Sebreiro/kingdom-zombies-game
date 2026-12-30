using System.Collections.Generic;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Collects what a fight does to the zombies of one chunk, as short rows that start with the index of the zombie. A
/// list without a row is null, so that a chunk of idle zombies does not grow.
/// </summary>
internal sealed class HostileFightColumns
{
    /// <summary>
    /// Gets the last hits: the index, the time, the look, the push in tenths of a unit and the number of the hit. The
    /// look holds the <see cref="HitKind"/> (0 to 5), a heavy blow (8), the right side (16) and the
    /// <see cref="HitEffect"/> (0, 32 or 64).
    /// </summary>
    internal List<decimal[]>? Hits { get; private set; }

    /// <summary>
    /// Gets the falls: the index, the time of the throw, the time when the body acts again and the side from which the
    /// blow came.
    /// </summary>
    internal List<decimal[]>? Falls { get; private set; }

    /// <summary>Gets the blows with a wind-up: the index, the beginning and the landing time.</summary>
    internal List<decimal[]>? WindUps { get; private set; }

    internal void Add(int index, RunSurvivor row, decimal now)
    {
        if (FightProjections.Shown(survivor: row, now: now) is { } hit)
        {
            Hits ??= [];
            Hits.Add(item: [index, hit.At, (int)FightProjections.Kind(by: hit.By) | (hit.Heavy ? 8 : 0)
                    | (hit.Side > 0 ? 16 : 0) | ((int)hit.Effect << 5), FightProjections.Tenths(hit: hit), row.Hits]);
        }

        if (row.IsDown(now: now) && row.DownAt is { } since && row.ActsAt is { } until)
        {
            Falls ??= [];
            Falls.Add(item: [index, since, until, row.DownSide]);
        }

        if (row.StrikeAim is null && row.StrikeAt is { } begun && FightProjections.Lands(survivor: row, since: begun,
                until: FightProjections.StrikeUntil(zombie: row), now: now) is { } lands)
        {
            WindUps ??= [];
            WindUps.Add(item: [index, begun, lands]);
        }
    }
}

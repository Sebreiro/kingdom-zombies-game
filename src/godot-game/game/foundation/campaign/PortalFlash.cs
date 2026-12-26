using System;
using System.Collections.Generic;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Remembers when a portal last lost health, so that it gets brighter for a moment. A player who joins later misses no
/// fact, because the damage step shows the state. <see cref="PortalStage.Brightness"/> lets the flicker rest after a
/// flash, and the times of both belong together: never change only one of them.
/// </summary>
internal sealed class PortalFlash
{
    /// <summary>
    /// Gets how bright the flash is, from 1 at the loss down to 0. The first sight of a portal, more health than
    /// before, a destroyed portal and an earlier time than before, as after a restore, start none.
    /// </summary>
    internal double Strength(string portalId, decimal health, bool living, long elapsed)
    {
        if (!living)
        {
            _ = _seen.Remove(key: portalId);
            return 0;
        }

        long? start = null;
        if (_seen.TryGetValue(key: portalId, value: out (decimal health, long elapsed, long? start) last)
                && elapsed >= last.elapsed)
        {
            bool ready = last.start is not { } flash || elapsed - flash >= PauseMilliseconds;
            start = health < last.health && ready ? elapsed : last.start;
        }

        _seen[key: portalId] = (health, elapsed, start);
        return start is { } since ? Math.Max(val1: 0, val2: 1 - ((elapsed - since) / FlashMilliseconds)) : 0;
    }

    /// <summary>Gets the run time at which the last flash of a portal started, or null.</summary>
    internal long? LastStart(string portalId)
    {
        return _seen.TryGetValue(key: portalId, value: out (decimal health, long elapsed, long? start) last)
                ? last.start : null;
    }

    internal void Clear()
    {
        _seen.Clear();
    }

    private const double FlashMilliseconds = 150;

    /// <summary>The shortest time from one start to the next.</summary>
    private const long PauseMilliseconds = 500;

    private readonly Dictionary<string, (decimal health, long elapsed, long? start)> _seen =
            new(comparer: StringComparer.Ordinal);
}

using System;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Says when every player must read that an alarm started or ended: once for each start and once for each end. It
/// follows the connection to the run and not the survivor, so a player without a survivor reads both notices, and a
/// new survivor repeats none. The first flag of a connection is no news: a player who comes during an alarm sees the
/// steady sign of the HUD.
/// </summary>
internal sealed class CampAlarmWatch
{
    /// <summary>How long the notice stays: longer than other camp notices, because it comes without a press.</summary>
    internal const long NoticeMilliseconds = 4000;

    /// <summary>
    /// Takes the flag of this frame and gets the text row to show, or null for no news. A frame without the flag
    /// changes nothing. Another <paramref name="run"/> forgets what was seen, and so does null, which stands for no
    /// connection to a run.
    /// </summary>
    internal string? Observe(bool? alarm, string? run)
    {
        if (!StringComparer.Ordinal.Equals(x: run, y: _run))
        {
            _run = run;
            _seen = null;
        }

        if (run is null || alarm is not { } now || now == _seen)
        {
            return null;
        }

        bool first = _seen is null;
        _seen = now;
        return first ? null : now ? "camp.bell.active" : "camp.bell.ended";
    }

    private string? _run;
    private bool? _seen;
}

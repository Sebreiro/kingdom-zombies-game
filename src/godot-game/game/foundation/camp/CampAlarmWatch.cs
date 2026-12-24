namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Says when every player must read that an alarm started or ended. It sees the alarm flag of each frame. A player who
/// comes during an alarm reads that it is on; a player who comes to a calm camp reads nothing.
/// </summary>
internal sealed class CampAlarmWatch
{
    /// <summary>How long the notice stays: longer than other camp notices, because it comes without a press.</summary>
    internal const long NoticeMilliseconds = 4000;

    /// <summary>
    /// Takes the flag of this frame and gets the text row to show, or null for no news. A frame without the flag
    /// changes nothing, and a new epoch forgets what was seen.
    /// </summary>
    internal string? Observe(bool? alarm, long epoch)
    {
        if (epoch != _epoch)
        {
            _epoch = epoch;
            _seen = null;
        }

        if (alarm is not { } now || now == _seen)
        {
            return null;
        }

        bool first = _seen is null;
        _seen = now;
        return now ? "camp.bell.active" : first ? null : "camp.bell.ended";
    }

    private long _epoch;
    private bool? _seen;
}

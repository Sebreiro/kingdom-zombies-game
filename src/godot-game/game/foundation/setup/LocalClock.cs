using System;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Knows how far the clock on the wall was from the world time at a given moment.</summary>
internal static class LocalClock
{
    /// <summary>
    /// Gets the seconds that a place adds to the world time at a moment in Unix seconds. A moment in summer has the
    /// shift of the summer, also when the player reads it in winter.
    /// </summary>
    internal static long Shift(long seconds, TimeZoneInfo zone)
    {
        var day = DateOnly.FromDayNumber(dayNumber: checked((int)(seconds / SecondsPerDay)) + FirstDay);
        var time = new TimeOnly(ticks: seconds % SecondsPerDay * TimeSpan.TicksPerSecond);
        return (long)zone.GetUtcOffset(dateTime: day.ToDateTime(time: time, kind: DateTimeKind.Utc)).TotalSeconds;
    }

    private const long SecondsPerDay = 86_400;

    /// <summary>The number of the day 1970-01-01.</summary>
    private const int FirstDay = 719_162;
}

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The running alarm of the bell (specification 17.9, Bell). It exists from an accepted ring until the alarm ends
/// by itself. Both times are whole milliseconds of the run.
/// </summary>
internal sealed record CampAlarm
{
    internal CampAlarm(long rungAt, long? quietSince)
    {
        RungAt = rungAt;
        QuietSince = quietSince;
    }

    /// <summary>Gets the time at which the bell was rung.</summary>
    internal long RungAt { get; }

    /// <summary>
    /// Gets the time since which no hostile has been near the camp, or null while one is near. The alarm ends when
    /// this quiet time has lasted the calm time of the alarm settings.
    /// </summary>
    internal long? QuietSince { get; }
}

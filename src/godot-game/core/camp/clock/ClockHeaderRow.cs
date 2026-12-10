namespace KingdomZombies.Core.Camp.Clock;

internal sealed record ClockHeaderRow
{
    internal ClockHeaderRow(int day, bool night, long phaseStartedAt, long? phaseEndsAt)
    {
        Day = day;
        Night = night;
        PhaseStartedAt = phaseStartedAt;
        PhaseEndsAt = phaseEndsAt;
    }

    internal int Day { get; }
    internal bool Night { get; }
    internal long PhaseStartedAt { get; }
    internal long? PhaseEndsAt { get; }
}

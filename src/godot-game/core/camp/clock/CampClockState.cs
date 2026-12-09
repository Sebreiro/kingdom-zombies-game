using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Clock;

internal sealed record CampClockState
{
    internal CampClockState(int day, bool night, long phaseStartedAt, long? phaseEndsAt,
            ImmutableArray<string> processed)
    {
        Day = day;
        Night = night;
        PhaseStartedAt = phaseStartedAt;
        PhaseEndsAt = phaseEndsAt;
        Processed = processed;
    }

    internal int Day { get; }
    internal bool Night { get; }
    internal long PhaseStartedAt { get; }
    internal long? PhaseEndsAt { get; }
    internal ImmutableArray<string> Processed { get; }

    internal CampClockState WithPhase(int day, bool night, long phaseStartedAt, long? phaseEndsAt)
    {
        return new CampClockState(day: day, night: night, phaseStartedAt: phaseStartedAt, phaseEndsAt: phaseEndsAt,
                processed: Processed);
    }

    internal CampClockState WithProcessed(ImmutableArray<string> processed)
    {
        return new CampClockState(day: Day, night: Night, phaseStartedAt: PhaseStartedAt, phaseEndsAt: PhaseEndsAt,
                processed: processed);
    }
}

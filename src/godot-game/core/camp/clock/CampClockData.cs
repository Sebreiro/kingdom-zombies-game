namespace KingdomZombies.Core.Camp.Clock;

internal sealed class CampClockData
{
    public required int Day { get; init; }
    public required bool Night { get; init; }
    public required long PhaseStartedAt { get; init; }
    public required long? PhaseEndsAt { get; init; }
    public required string[] Processed { get; init; }
}

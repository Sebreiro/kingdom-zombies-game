namespace KingdomZombies.Core.Camp.Works;

/// <summary>The saved form of a running alarm: the time of the ring and the start of the quiet time.</summary>
internal sealed class CampAlarmData
{
    public required long RungAt { get; init; }
    public required long? QuietSince { get; init; }
}

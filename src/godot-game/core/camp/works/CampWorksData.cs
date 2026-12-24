namespace KingdomZombies.Core.Camp.Works;

/// <summary>The saved form of the works section: the running alarm, or null, and the ids of the borrowers.</summary>
internal sealed class CampWorksData
{
    public required CampAlarmData? Alarm { get; init; }
    public required string[] Borrowers { get; init; }
}

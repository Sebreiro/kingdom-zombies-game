namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The saved form of the works section: the running alarm, or null, the ids of the borrowers, the stores of the
/// sawmills and the benches of the workshops.
/// </summary>
internal sealed class CampWorksData
{
    public required CampAlarmData? Alarm { get; init; }
    public required string[] Borrowers { get; init; }
    public required SawmillStoreData[] Stores { get; init; }
    public required WorkshopBenchData[] Benches { get; init; }
}

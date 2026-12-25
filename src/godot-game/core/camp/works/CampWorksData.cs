namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The saved form of the works section: the running alarm, or null, the ids of the borrowers, the stores of the
/// sawmills, the benches of the workshops with the counter of their queues, and the trips, the seed and the draw
/// counter of foraging.
/// </summary>
internal sealed class CampWorksData
{
    public required CampAlarmData? Alarm { get; init; }
    public required string[] Borrowers { get; init; }
    public required SawmillStoreData[] Stores { get; init; }
    public required WorkshopBenchData[] Benches { get; init; }
    public required int QueueMoves { get; init; }
    public required ForageTripData[] Trips { get; init; }
    public required int ForageSeed { get; init; }
    public required long ForageDraws { get; init; }
}

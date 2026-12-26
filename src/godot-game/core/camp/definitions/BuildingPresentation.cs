namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// The two timings that only the client uses: the time of one full saw movement and the time between two
/// workshop sounds, both in milliseconds.
/// </summary>
internal sealed record BuildingPresentation
{
    internal BuildingPresentation(int sawCycleMilliseconds, int workshopSoundMilliseconds)
    {
        SawCycleMilliseconds = sawCycleMilliseconds;
        WorkshopSoundMilliseconds = workshopSoundMilliseconds;
    }

    internal int SawCycleMilliseconds { get; }
    internal int WorkshopSoundMilliseconds { get; }
}

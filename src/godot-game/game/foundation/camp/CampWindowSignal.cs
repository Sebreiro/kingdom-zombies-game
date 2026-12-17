namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the main-building signal of one control epoch.</summary>
internal sealed record CampWindowSignal
{
    internal CampWindowSignal(long epoch, bool atMainBuilding)
    {
        Epoch = epoch;
        AtMainBuilding = atMainBuilding;
    }

    internal long Epoch { get; init; }
    internal bool AtMainBuilding { get; init; }
}

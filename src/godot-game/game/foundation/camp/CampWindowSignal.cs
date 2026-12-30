namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the main-building signal of one control epoch, and how much E finds there.</summary>
internal sealed record CampWindowSignal
{
    internal CampWindowSignal(long epoch, bool atMainBuilding)
    {
        Epoch = epoch;
        AtMainBuilding = atMainBuilding;
    }

    internal long Epoch { get; init; }
    internal bool AtMainBuilding { get; init; }

    /// <summary>
    /// Gets how many targets E finds now, or 0 when it is not known. With two or more of them E opens their list, so no
    /// panel may take the key for itself.
    /// </summary>
    internal int Targets { get; init; }
}

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the main-building signal of one control epoch, and the rally that takes E there.</summary>
internal sealed record CampWindowSignal
{
    internal CampWindowSignal(long epoch, bool atMainBuilding)
    {
        Epoch = epoch;
        AtMainBuilding = atMainBuilding;
    }

    internal long Epoch { get; init; }
    internal bool AtMainBuilding { get; init; }

    /// <summary>Gets the rally that E uses now, or null. The building sites are silent while one is set.</summary>
    internal string? Rally { get; init; }
}

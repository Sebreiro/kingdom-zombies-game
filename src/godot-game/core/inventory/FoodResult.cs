using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Inventory;

internal sealed record FoodResult
{
    internal FoodResult(FoodStatus status, RunSurvivor? survivor, bool replayed = false)
    {
        Status = status;
        Survivor = survivor;
        Replayed = replayed;
    }

    internal FoodStatus Status { get; }
    internal RunSurvivor? Survivor { get; }
    internal bool Replayed { get; }
}

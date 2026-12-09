using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Inventory;

internal sealed record FoodResult
{
    internal FoodResult(FoodStatus status, RunPopulation.Survivor? survivor, bool replayed = false)
    {
        Status = status;
        Survivor = survivor;
        Replayed = replayed;
    }

    internal FoodStatus Status { get; }
    internal RunPopulation.Survivor? Survivor { get; }
    internal bool Replayed { get; }
}

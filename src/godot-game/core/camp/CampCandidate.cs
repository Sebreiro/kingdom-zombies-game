using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

internal sealed record CampCandidate
{
    internal CampCandidate(RunCamp camp, RunPopulation? population = null, RunInventory? inventory = null,
            RunWorld? world = null)
    {
        Camp = camp;
        Population = population;
        Inventory = inventory;
        World = world;
    }

    internal RunCamp Camp { get; }
    internal RunPopulation? Population { get; }
    internal RunInventory? Inventory { get; }
    internal RunWorld? World { get; }
}

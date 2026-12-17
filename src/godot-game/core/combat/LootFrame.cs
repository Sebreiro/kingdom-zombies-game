using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

internal sealed class LootFrame
{
    internal LootFrame(RunWorld world, RunPopulation population, RunInventory inventory, LootState state)
    {
        World = world;
        Population = population;
        Inventory = inventory;
        Loot = state;
    }

    internal RunWorld World { get; set; }
    internal RunPopulation Population { get; set; }
    internal RunInventory Inventory { get; set; }
    internal LootState Loot { get; set; }
}

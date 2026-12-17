using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

internal sealed class ProjectileFrame
{
    internal ProjectileFrame(RunWorld world, RunPopulation population, RunInventory inventory, CombatState combat,
            LootState loot)
    {
        World = world;
        Population = population;
        Inventory = inventory;
        Combat = combat;
        Loot = loot;
    }

    internal RunWorld World { get; set; }
    internal RunPopulation Population { get; set; }
    internal RunInventory Inventory { get; set; }
    internal CombatState Combat { get; set; }
    internal LootState Loot { get; set; }
}

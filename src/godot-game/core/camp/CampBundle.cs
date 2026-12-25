using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp;

internal sealed record CampBundle
{
    internal CampBundle(RunCamp camp, RunPopulation population, RunInventory inventory, RunWorld world,
            CombatState combat)
    {
        Camp = camp;
        Population = population;
        Inventory = inventory;
        World = world;
        Combat = combat;
    }

    internal RunCamp Camp { get; }
    internal RunPopulation Population { get; }
    internal RunInventory Inventory { get; }
    internal RunWorld World { get; }
    internal CombatState Combat { get; }

    internal CampBundle WithCamp(RunCamp camp)
    {
        return new CampBundle(camp: camp, population: Population, inventory: Inventory, world: World, combat: Combat);
    }

    internal CampBundle WithPopulation(RunPopulation population)
    {
        return new CampBundle(camp: Camp, population: population, inventory: Inventory, world: World, combat: Combat);
    }

    internal CampBundle WithInventory(RunInventory inventory)
    {
        return new CampBundle(camp: Camp, population: Population, inventory: inventory, world: World, combat: Combat);
    }
}

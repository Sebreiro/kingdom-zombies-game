using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

internal sealed class RunPublication
{
    internal RunPublication(FoundationSnapshot snapshot, RunWorld world, long elapsedMilliseconds,
            RunDefinitions definitions, RunPopulation population, RunInventory inventory, RunCombat.State combat,
            RunDeathAndLoot.State loot, RunSuccession.State succession, RunCamp camp)
    {
        Snapshot = snapshot;
        World = RunCampTerritory.WithBarriers(world: world, state: camp.Territory, map: definitions.Camp.Sites);
        ElapsedMilliseconds = elapsedMilliseconds;
        Definitions = definitions;
        Population = population;
        Inventory = inventory;
        Combat = combat;
        Loot = loot;
        Succession = succession;
        Camp = camp;
    }

    internal FoundationSnapshot Snapshot { get; }
    internal RunWorld World { get; }
    internal long ElapsedMilliseconds { get; }
    internal RunDefinitions Definitions { get; }
    internal RunPopulation Population { get; }
    internal RunInventory Inventory { get; }
    internal RunCombat.State Combat { get; }
    internal RunDeathAndLoot.State Loot { get; }
    internal RunSuccession.State Succession { get; }
    internal RunCamp Camp { get; }
}

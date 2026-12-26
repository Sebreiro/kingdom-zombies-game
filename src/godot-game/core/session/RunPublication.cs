using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign;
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
            RunDefinitions definitions, RunPopulation population, RunInventory inventory, CombatState combat,
            LootState loot, SuccessionState succession, RunCamp camp, RunCampaign campaign)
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
        Campaign = campaign;
    }

    internal FoundationSnapshot Snapshot { get; }
    internal RunWorld World { get; }
    internal long ElapsedMilliseconds { get; }
    internal RunDefinitions Definitions { get; }
    internal RunPopulation Population { get; }
    internal RunInventory Inventory { get; }
    internal CombatState Combat { get; }
    internal LootState Loot { get; }
    internal SuccessionState Succession { get; }
    internal RunCamp Camp { get; }
    internal RunCampaign Campaign { get; }
}

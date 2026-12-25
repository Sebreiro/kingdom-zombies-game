using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;

namespace KingdomZombies.Core.Campaign;

/// <summary>The campaign section of a run snapshot. Its rows are the records of the state itself.</summary>
internal sealed class CampaignData
{
    public required string Secret { get; init; }
    public required string RuntimeContract { get; init; }
    public required long NextTrigger { get; init; }
    public required long LastZombie { get; init; }
    public required long LastOrder { get; init; }
    public required int LastNightDay { get; init; }
    public required int LastDawnDay { get; init; }
    public required long LastMark { get; init; }
    public required CampaignPortal[] Portals { get; init; }
    public required CampaignWave[] Waves { get; init; }
    public required ZombieRecord[] Zombies { get; init; }
    public required WarriorSide[] Warriors { get; init; }
    public required AssaultOrder[] Orders { get; init; }
    public required ExploredSpan[] Explored { get; init; }
    public required CampaignOutcome Outcome { get; init; }
}

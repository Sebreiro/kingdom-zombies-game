using System.Collections.Immutable;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

internal sealed class CombatCandidate
{
    internal CombatCandidate(RunWorld world, RunPopulation population, RunInventory inventory, CombatState state,
            ImmutableArray<DamageHit> hits, long? arrowId = null)
    {
        World = world;
        Population = population;
        Inventory = inventory;
        Combat = state;
        Hits = hits;
        ArrowId = arrowId;
    }

    /// <summary>Gets the world of the attack; a pushed hostile has its contact at its new place there.</summary>
    internal RunWorld World { get; }
    internal RunPopulation Population { get; }
    internal RunInventory Inventory { get; }
    internal CombatState Combat { get; }
    internal ImmutableArray<DamageHit> Hits { get; }
    internal long? ArrowId { get; }
}

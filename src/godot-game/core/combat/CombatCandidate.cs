using System.Collections.Immutable;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Combat;

internal sealed class CombatCandidate
{
    internal CombatCandidate(RunPopulation population, RunInventory inventory, CombatState state,
            ImmutableArray<DamageHit> hits, long? arrowId = null)
    {
        Population = population;
        Inventory = inventory;
        Combat = state;
        Hits = hits;
        ArrowId = arrowId;
    }

    internal RunPopulation Population { get; }
    internal RunInventory Inventory { get; }
    internal CombatState Combat { get; }
    internal ImmutableArray<DamageHit> Hits { get; }
    internal long? ArrowId { get; }
}

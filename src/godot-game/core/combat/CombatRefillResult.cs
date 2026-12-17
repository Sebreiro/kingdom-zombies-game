using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>The inventory and world after a drop or fallback; World changes only when a pile was used.</summary>
internal sealed record CombatRefillResult
{
    /// <summary>Creates a result.</summary>
    internal CombatRefillResult(RunInventory inventory, RunWorld world)
    {
        Inventory = inventory;
        World = world;
    }

    /// <summary>Gets the inventory after the operation.</summary>
    internal RunInventory Inventory { get; }

    /// <summary>Gets the world after the operation.</summary>
    internal RunWorld World { get; }
}

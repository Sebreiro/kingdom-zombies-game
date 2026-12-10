using System.Collections.Immutable;
using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Camp;

/// <summary>One pickup's result: the inventory, the carried IDs that received units, and whether it left.</summary>
internal sealed record LootPickup
{
    /// <summary>Creates a pickup result.</summary>
    internal LootPickup(RunInventory inventory, ImmutableArray<long> received, bool whole)
    {
        Inventory = inventory;
        Received = received;
        Whole = whole;
    }

    /// <summary>Gets the inventory after the pickup.</summary>
    internal RunInventory Inventory { get; }

    /// <summary>Gets the cargo stacks merged into, then the moved item ID when it moved.</summary>
    internal ImmutableArray<long> Received { get; }

    /// <summary>Gets whether the item left its source.</summary>
    internal bool Whole { get; }
}

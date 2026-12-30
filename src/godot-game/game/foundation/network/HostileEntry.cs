using System.Collections.Immutable;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Network;

/// <summary>One living or dead zombie out of a chunk of the public world.</summary>
internal sealed record HostileEntry
{
    internal required string Id { get; init; }

    /// <summary>Gets the ID of the corpse, which is also the loot target; none for a living zombie.</summary>
    internal string? Corpse { get; init; }

    internal required string Archetype { get; init; }
    internal required (double x, double y) At { get; init; }
    internal required int Facing { get; init; }
    internal required string Movement { get; init; }
    internal required bool ArrowReady { get; init; }

    /// <summary>Gets whether a living zombie holds the shield of its left hand up.</summary>
    internal bool LeftShieldUp { get; init; }

    /// <summary>Gets whether a living zombie holds the shield of its right hand up.</summary>
    internal bool RightShieldUp { get; init; }

    /// <summary>Gets the worn and held items from the head to the right hand.</summary>
    internal required ImmutableArray<EquipmentProjectionLayer> Layers { get; init; }

    internal (double since, double until)? Strike { get; init; }
    internal (double x, double y)? Aim { get; init; }

    /// <summary>
    /// Gets how many melee strikes were accepted so far while one shows; it chooses the hand and the blow. It can be
    /// below zero, and it is 0 while none shows.
    /// </summary>
    internal int Blow { get; init; }

    internal double? FlinchAt { get; init; }

    /// <summary>Gets the blow that winds up or landed a moment ago; none when it was cancelled.</summary>
    internal EquipmentProjectionWindUp? WindUp { get; init; }

    internal EquipmentProjectionHit? Hit { get; init; }
    internal EquipmentProjectionFall? Fall { get; init; }

    /// <summary>Gets whether a living zombie has so little health that everybody sees it.</summary>
    internal bool Hurt { get; init; }
    internal double? DiedAt { get; init; }
}

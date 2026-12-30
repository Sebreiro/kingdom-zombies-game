using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Fight;

/// <summary>One blow of an attacker that met a body.</summary>
internal sealed record FightBlow
{
    /// <summary>Gets the attacker as it was at the hit.</summary>
    internal required EquipmentProjectionSubject Actor { get; init; }

    /// <summary>Gets whether the right hand struck.</summary>
    internal required bool Right { get; init; }

    /// <summary>Gets whether it was a kick, which uses no hand.</summary>
    internal bool Kick { get; init; }

    /// <summary>Gets the item with which the hand struck, or null for a fist and a kick.</summary>
    internal string? Item { get; init; }

    /// <summary>Gets the run time at which the attack began, which tells one attack from the next.</summary>
    internal required double Start { get; init; }

    /// <summary>Gets the run time at which the drawn blow touches the body.</summary>
    internal required double Contact { get; init; }

    /// <summary>
    /// Gets the name under which the stain of the weapon is remembered: the item, or the hand of a fist. A kick has
    /// none.
    /// </summary>
    internal string? Stained => Kick ? null : Item ?? StainMemory.Fist(right: Right);
}

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// A living character that was thrown down. The host shows it from the throw until the character acts again: it lies
/// first and then gets up.
/// </summary>
internal sealed record EquipmentProjectionFall
{
    /// <summary>Gets the run time in milliseconds at which the body was thrown down.</summary>
    internal required double At { get; init; }

    /// <summary>Gets the run time at which it stands and acts again.</summary>
    internal required double Until { get; init; }

    /// <summary>
    /// Gets the side from which the blow came that threw it down: -1 for the left and 1 for the right. With the facing
    /// it tells whether the body lies on its back or on its face. A later hit on the lying body does not change it.
    /// </summary>
    internal required int Side { get; init; }
}

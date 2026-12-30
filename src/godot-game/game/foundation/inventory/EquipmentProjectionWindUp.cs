namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// A melee blow that needs time before it lands: the blow of a zombie or the heavy blow of a player. The host shows it
/// from its beginning until the interval of the attack is over, before and after the landing with the same times. A
/// cancelled blow is gone at once.
/// </summary>
internal sealed record EquipmentProjectionWindUp
{
    /// <summary>Gets the run time in milliseconds at which the blow began.</summary>
    internal required double At { get; init; }

    /// <summary>
    /// Gets the run time at which the blow lands. Before it the blow is in the air, and from it on the blow landed, on
    /// somebody or as a miss.
    /// </summary>
    internal required double LandsAt { get; init; }

    /// <summary>
    /// Gets the hand of the heavy blow of a player, "left" or "right"; none for a zombie, which strikes with the whole
    /// body.
    /// </summary>
    internal string? Hand { get; init; }
}

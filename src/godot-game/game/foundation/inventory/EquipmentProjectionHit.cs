namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The last hit that a living character took. The host shows it for 1 s, so a hit is an event and not a state: who
/// draws it or lets it sound keeps the <see cref="Number"/> of the newest one that it showed for this character.
/// </summary>
internal sealed record EquipmentProjectionHit
{
    /// <summary>Gets the run time of the hit in milliseconds.</summary>
    internal required double At { get; init; }

    /// <summary>
    /// Gets how it hit: "punch", "thrust" or "swing" by the weapon that hit, "kick" for a shove, "arrow" or "spit". A
    /// kick never takes health.
    /// </summary>
    internal required string Kind { get; init; }

    /// <summary>Gets whether it was the heavy blow of a player.</summary>
    internal required bool Heavy { get; init; }

    /// <summary>Gets the side from which it came: -1 for the left and 1 for the right.</summary>
    internal required int Side { get; init; }

    /// <summary>
    /// Gets what it did to the stance: "none", "stagger" or "down". Of two hits at the same moment it is the stronger
    /// effect.
    /// </summary>
    internal required string Effect { get; init; }

    /// <summary>Gets how far it moved the body away from <see cref="Side"/>, in tenths of a unit.</summary>
    internal required int Push { get; init; }

    /// <summary>
    /// Gets how many hits the body had taken with this one. It grows by one with each hit, also when two hits come at
    /// the same moment. A loaded run starts again at 1.
    /// </summary>
    internal required int Number { get; init; }

    /// <summary>
    /// Gets how many hits are new to someone who last showed the hit <paramref name="shown"/> of this character: 0 for
    /// the same hit, and more than 1 when hits came between two states of the host. Without a shown one, and after a
    /// loaded run began to count anew, this hit alone is new.
    /// </summary>
    internal int After(int? shown)
    {
        return shown <= Number ? Number - shown.Value : 1;
    }
}

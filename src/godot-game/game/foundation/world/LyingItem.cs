namespace KingdomZombies.Foundation.World;

/// <summary>
/// One item that everybody sees on the ground.
/// </summary>
internal sealed record LyingItem
{
    /// <summary>
    /// Gets the name of this item alone: its pile, its kind and which one of its kind it is there. It decides how the
    /// item falls and where it ends.
    /// </summary>
    internal required string Key { get; init; }

    internal required string Definition { get; init; }

    /// <summary>Gets the place of the pile in the world in subunits.</summary>
    internal required (double x, double y) At { get; init; }

    /// <summary>Gets the run time at which the item was dropped; none when it lay there from the start.</summary>
    internal required long? DroppedAt { get; init; }
}

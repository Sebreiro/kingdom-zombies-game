using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds everything the bench of a standing workshop shows. The building facts decide how many slots, products and
/// cells there are, and the host decides what they hold.
/// </summary>
internal sealed record CampBenchView
{
    /// <summary>Gets what happens at the bench now, or what it waits for.</summary>
    internal required string State { get; init; }

    /// <summary>Gets the length of the queue as the host sends it, against the limit.</summary>
    internal required string Queue { get; init; }
    internal required string Wood { get; init; }

    /// <summary>Gets the wood in the stash, or null when the host does not tell it.</summary>
    internal required string? StashWood { get; init; }

    /// <summary>Gets one slot for each place of the queue; the product in work stands first.</summary>
    internal required ImmutableArray<CampBenchButton> Slots { get; init; }

    /// <summary>Gets one tile for each recipe.</summary>
    internal required ImmutableArray<CampBenchButton> Products { get; init; }

    /// <summary>Gets the detail line while no tile has the mouse or the focus.</summary>
    internal required string Detail { get; init; }
    internal required string ReadyLabel { get; init; }

    /// <summary>Gets one cell for each recipe with its finished products.</summary>
    internal required ImmutableArray<CampBenchButton> Shelf { get; init; }

    /// <summary>Gets the answer to the last press at the bench, or null when there is none to show.</summary>
    internal required string? Feedback { get; init; }
    internal required string? FeedbackId { get; init; }
}

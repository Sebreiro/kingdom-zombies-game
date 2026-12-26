namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds one tile of the workshop bench: a slot of the queue, a product to make, or a cell of the shelf.
/// </summary>
internal sealed record CampBenchButton
{
    internal required string Name { get; init; }

    /// <summary>Gets the item id of the picture, or null for an empty slot or cell.</summary>
    internal string? Product { get; init; }

    /// <summary>Gets the product name, which only a product tile shows.</summary>
    internal string? Title { get; init; }

    /// <summary>Gets the first letters of the product name, shown when there is no picture.</summary>
    internal string Short { get; init; } = "";

    /// <summary>Gets the small text on the tile: the percent, the wood or the count.</summary>
    internal string Caption { get; init; } = "";

    /// <summary>Gets the sentence for the detail line while the tile has the mouse or the focus.</summary>
    internal required string Detail { get; init; }

    /// <summary>
    /// Gets the sentence for the tooltip. A product tile that is off still says what it makes, and then the reason.
    /// </summary>
    internal required string Tooltip { get; init; }
    internal bool Enabled { get; init; }

    /// <summary>
    /// Gets whether the tile is off for a reason of its own, and not because an answer is pending; it is drawn dim.
    /// </summary>
    internal bool Blocked { get; init; }

    /// <summary>Gets what a press sends, or null while the tile is off.</summary>
    internal CampWindowTerms? Terms { get; init; }
}

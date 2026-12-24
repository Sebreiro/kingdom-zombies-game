namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// One finished recipe on the bench of a workshop: the product and how many items of it were made. The number is kept
/// here and not read from the recipe again, because these items exist already: a later change of the recipe changes
/// only what is made after it (specification 11.2).
/// </summary>
internal sealed record FinishedRecipe
{
    internal FinishedRecipe(string productId, int quantity)
    {
        ProductId = productId;
        Quantity = quantity;
    }

    /// <summary>Gets the item id of the product.</summary>
    internal string ProductId { get; }

    /// <summary>Gets the number of items that were made.</summary>
    internal int Quantity { get; }
}

namespace KingdomZombies.Core.Camp.Works;

/// <summary>The saved form of one finished recipe of a workshop.</summary>
internal sealed class FinishedRecipeData
{
    /// <summary>Gets the item id of the product.</summary>
    public required string ProductId { get; init; }

    /// <summary>Gets the number of items that were made.</summary>
    public required int Quantity { get; init; }
}

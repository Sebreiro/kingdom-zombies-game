namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>One workshop recipe: the product, how many it makes, the wood it costs and the work time.</summary>
internal sealed record WorkshopRecipe
{
    internal WorkshopRecipe(string productId, int quantity, int wood, decimal milliseconds)
    {
        ProductId = productId;
        Quantity = quantity;
        Wood = wood;
        Milliseconds = milliseconds;
    }

    internal string ProductId { get; }
    internal int Quantity { get; }
    internal int Wood { get; }
    internal decimal Milliseconds { get; }
}

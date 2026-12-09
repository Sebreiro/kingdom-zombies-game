namespace KingdomZombies.Core.Content;

internal sealed record StartingStack
{
    internal StartingStack(string itemId, int quantity, int count)
    {
        ItemId = itemId;
        Quantity = quantity;
        Count = count;
    }

    internal string ItemId { get; }
    internal int Quantity { get; }
    internal int Count { get; }
}

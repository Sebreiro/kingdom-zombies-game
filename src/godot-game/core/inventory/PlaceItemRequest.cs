namespace KingdomZombies.Core.Inventory;

internal sealed record PlaceItemRequest : ItemTransferRequest
{
    internal PlaceItemRequest(ItemPath expected, InventoryLocation destination, long? token = null,
            ItemPath? container = null, decimal? amount = null)
            : base(expected: expected, token: token)
    {
        Destination = destination;
        Container = container;
        Amount = amount;
    }

    internal InventoryLocation Destination { get; }
    internal ItemPath? Container { get; }
    internal decimal? Amount { get; }
}

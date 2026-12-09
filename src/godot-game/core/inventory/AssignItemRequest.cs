namespace KingdomZombies.Core.Inventory;

internal sealed record AssignItemRequest : ItemTransferRequest
{
    internal AssignItemRequest(ItemPath expected, int slot) : base(expected: expected, token: null)
    {
        Slot = slot;
    }

    internal int Slot { get; }
}

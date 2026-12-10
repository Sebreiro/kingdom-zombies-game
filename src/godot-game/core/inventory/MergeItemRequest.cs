namespace KingdomZombies.Core.Inventory;

internal sealed record MergeItemRequest : ItemTransferRequest
{
    internal MergeItemRequest(ItemPath expected, ItemPath target, long? token = null,
            int? amount = null)
            : base(expected: expected, token: token)
    {
        Target = target;
        Amount = amount;
    }

    internal ItemPath Target { get; }
    internal int? Amount { get; }
}

namespace KingdomZombies.Core.Inventory;

internal sealed record QuickTransferRequest : ItemTransferRequest
{
    internal QuickTransferRequest(ItemPath expected, long token, QuickTransferDirection direction)
            : base(expected: expected, token: token)
    {
        Direction = direction;
    }

    internal QuickTransferDirection Direction { get; }
}

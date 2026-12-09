namespace KingdomZombies.Core.Inventory;

internal sealed record DropItemRequest : ItemTransferRequest
{
    internal DropItemRequest(ItemPath expected, string? pileId = null) : base(expected: expected, token: null)
    {
        PileId = pileId;
    }

    internal string? PileId { get; }
}

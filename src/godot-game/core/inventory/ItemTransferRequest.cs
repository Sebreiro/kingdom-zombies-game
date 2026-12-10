namespace KingdomZombies.Core.Inventory;

internal abstract record ItemTransferRequest : ItemActionRequest
{
    internal ItemPath Expected { get; }
    internal long? Token { get; }

    protected ItemTransferRequest(ItemPath expected, long? token)
    {
        Expected = expected;
        Token = token;
    }

}

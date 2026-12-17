namespace KingdomZombies.Core.Inventory;

internal sealed record BrowsePageRequest : ItemActionRequest
{
    internal BrowsePageRequest(long token, decimal pageNumber)
    {
        Token = token;
        PageNumber = pageNumber;
    }

    internal long Token { get; }
    internal decimal PageNumber { get; }
}

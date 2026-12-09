namespace KingdomZombies.Core.Inventory;

internal sealed record CloseTargetRequest : ItemActionRequest
{
    internal CloseTargetRequest(long token)
    {
        Token = token;
    }

    internal long Token { get; }
}

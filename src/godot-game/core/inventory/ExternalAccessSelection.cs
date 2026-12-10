namespace KingdomZombies.Core.Inventory;

internal sealed record ExternalAccessSelection
{
    internal ExternalAccessSelection(ExternalAccessTarget target, long token, int pageIndex = 0)
    {
        Target = target;
        Token = token;
        PageIndex = pageIndex;
    }

    internal ExternalAccessTarget Target { get; }
    internal long Token { get; }
    internal int PageIndex { get; }
}

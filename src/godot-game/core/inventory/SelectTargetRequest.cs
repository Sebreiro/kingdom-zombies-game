namespace KingdomZombies.Core.Inventory;

internal sealed record SelectTargetRequest : ItemActionRequest
{
    internal SelectTargetRequest(ExternalAccessTarget target)
    {
        Target = target;
    }

    internal ExternalAccessTarget Target { get; }
}

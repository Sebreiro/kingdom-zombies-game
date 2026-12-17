namespace KingdomZombies.Core.Inventory;

internal sealed record ItemActionController
{
    internal ItemActionController(string sessionId, string bindingId, long generation)
    {
        SessionId = sessionId;
        BindingId = bindingId;
        Generation = generation;
    }

    internal string SessionId { get; }
    internal string BindingId { get; }
    internal long Generation { get; }
}

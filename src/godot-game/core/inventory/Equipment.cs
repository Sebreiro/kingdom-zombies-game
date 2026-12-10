namespace KingdomZombies.Core.Inventory;

internal sealed record Equipment : InventoryLocation
{
    internal Equipment(string survivorId, string slot)
    {
        SurvivorId = survivorId;
        Slot = slot;
    }

    internal string SurvivorId { get; }
    internal string Slot { get; }
}

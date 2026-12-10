namespace KingdomZombies.Core.Inventory;

internal sealed record CorpseEquipment : InventoryLocation
{
    internal CorpseEquipment(string corpseId, string slot)
    {
        CorpseId = corpseId;
        Slot = slot;
    }

    internal string CorpseId { get; }
    internal string Slot { get; }
}

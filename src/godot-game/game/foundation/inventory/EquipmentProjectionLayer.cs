namespace KingdomZombies.Foundation.Inventory;

internal sealed record EquipmentProjectionLayer
{
    internal EquipmentProjectionLayer(string slot, string item, bool broken)
    {
        Slot = slot;
        Item = item;
        Broken = broken;
    }

    internal string Slot { get; }
    internal string Item { get; }
    internal bool Broken { get; }
}

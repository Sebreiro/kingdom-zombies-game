namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryModelWindow
{
    internal InventoryModelWindow(InventoryModelItem item, long? parent, bool external, InventoryModelRect frame)
    {
        Item = item;
        Parent = parent;
        External = external;
        Frame = frame;
    }

    internal InventoryModelItem Item { get; init; }
    internal long? Parent { get; init; }
    internal bool External { get; init; }
    internal InventoryModelRect Frame { get; init; }
}

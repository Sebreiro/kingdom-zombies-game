namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryModelItem
{
    internal InventoryModelItem(long id, string stamp, string definition, string name, string icon, int quantity,
            int maxStack, decimal weight, decimal? condition, decimal? maximumCondition, int width, int height,
            int? storageWidth, int? storageHeight, string equipmentSlot, bool food, bool rotatable,
            InventoryModelLocation location)
    {
        Id = id;
        Stamp = stamp;
        Definition = definition;
        Name = name;
        Icon = icon;
        Quantity = quantity;
        MaxStack = maxStack;
        Weight = weight;
        Condition = condition;
        MaximumCondition = maximumCondition;
        Width = width;
        Height = height;
        StorageWidth = storageWidth;
        StorageHeight = storageHeight;
        EquipmentSlot = equipmentSlot;
        Food = food;
        Rotatable = rotatable;
        Location = location;
    }

    internal long Id { get; init; }
    internal string Stamp { get; init; }
    internal string Definition { get; init; }
    internal string Name { get; init; }
    internal string Icon { get; init; }
    internal int Quantity { get; init; }
    internal int MaxStack { get; init; }
    internal decimal Weight { get; init; }
    internal decimal? Condition { get; init; }
    internal decimal? MaximumCondition { get; init; }
    internal int Width { get; init; }
    internal int Height { get; init; }
    internal int? StorageWidth { get; init; }
    internal int? StorageHeight { get; init; }
    internal string EquipmentSlot { get; init; }
    internal bool Food { get; init; }
    internal bool Rotatable { get; init; }
    internal InventoryModelLocation Location { get; init; }

    /// <summary>
    /// Gets how many items lie directly inside the item: 0 for an empty container, and null for an item without
    /// storage or when the count is not known.
    /// </summary>
    internal int? Contents { get; init; }
}

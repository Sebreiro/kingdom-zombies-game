namespace KingdomZombies.Foundation.Inventory;

/// <summary>How worn an item is: above 60% good, above 30% worn, below that bad, and broken at zero.</summary>
internal enum InventoryItemBand
{
    Good,
    Worn,
    Bad,
    Broken,
}

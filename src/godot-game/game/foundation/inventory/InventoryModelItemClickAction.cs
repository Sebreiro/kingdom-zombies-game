namespace KingdomZombies.Foundation.Inventory;

/// <summary>What a left click on an item does once the button is released without a drag.</summary>
internal enum InventoryModelItemClickAction
{
    None,
    Open,
    Consume,
    NoMove,
}

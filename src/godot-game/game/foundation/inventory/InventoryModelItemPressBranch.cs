namespace KingdomZombies.Foundation.Inventory;

/// <summary>The branch a left or right item press takes; item input dispatches on every member.</summary>
internal enum InventoryModelItemPressBranch
{
    Pending,
    Token,
    Menu,
    Quick,
    Pile,
    Equip,
    NoMove,
    Split,
    Drag,
}

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// One completed left click on an item: the sequence of the press it completes, the item and the action it chose. A
/// first click of a double click, and a click that a pending request or a stale item held back, have the action None.
/// The last click is exposed for read-only observation.
/// </summary>
internal sealed record InventoryModelItemClick
{
    internal InventoryModelItemClick(long sequence, long item, InventoryModelItemClickAction action)
    {
        Sequence = sequence;
        Item = item;
        Action = action;
    }

    internal long Sequence { get; init; }
    internal long Item { get; init; }
    internal InventoryModelItemClickAction Action { get; init; }
}

namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryModelPreview
{
    internal InventoryModelPreview(InventoryModelItem item, bool external, long token, bool rotated, int? amount,
            bool choosingAmount)
    {
        Item = item;
        External = external;
        Token = token;
        Rotated = rotated;
        Amount = amount;
        ChoosingAmount = choosingAmount;
    }

    internal InventoryModelItem Item { get; init; }
    internal bool External { get; init; }
    internal long Token { get; init; }
    internal bool Rotated { get; init; }
    internal int? Amount { get; init; }
    internal bool ChoosingAmount { get; init; }

    internal int Width => Rotated ? Item.Height : Item.Width;
    internal int Height => Rotated ? Item.Width : Item.Height;
}

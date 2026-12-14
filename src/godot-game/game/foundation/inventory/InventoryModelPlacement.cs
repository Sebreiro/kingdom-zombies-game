namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryModelPlacement
{
    internal InventoryModelPlacement(string reason, InventoryModelRect? area = null,
            InventoryModelCommand? action = null)
    {
        Reason = reason;
        Area = area;
        Action = action;
    }

    internal string Reason { get; init; }
    internal InventoryModelRect? Area { get; init; }
    internal InventoryModelCommand? Action { get; init; }
}

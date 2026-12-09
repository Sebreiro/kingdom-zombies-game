namespace KingdomZombies.Core.Inventory;

internal sealed record FoodRequest
{
    internal FoodRequest(ItemPath expected, int? quickSlot = null)
    {
        Expected = expected;
        QuickSlot = quickSlot;
    }

    internal ItemPath Expected { get; }
    internal int? QuickSlot { get; }
}

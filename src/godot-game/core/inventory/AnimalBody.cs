namespace KingdomZombies.Core.Inventory;

/// <summary>
/// Real items owned by a living animal. They are not carried, not loot and not accessible; they move only when
/// the animal dies.
/// </summary>
internal sealed record AnimalBody : InventoryLocation
{
    internal AnimalBody(string animalId)
    {
        AnimalId = animalId;
    }

    internal string AnimalId { get; }
}

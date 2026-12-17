using KingdomZombies.Core.Content;

namespace KingdomZombies.Core.Inventory;

internal sealed record InventoryItem
{
    internal InventoryItem(long id, string definitionId, int quantity, decimal? condition, InventoryLocation location,
            GridSize? storageGrid)
    {
        Id = id;
        DefinitionId = definitionId;
        Quantity = quantity;
        Condition = condition;
        Location = location;
        StorageGrid = storageGrid;
    }

    internal long Id { get; }
    internal string DefinitionId { get; }
    internal int Quantity { get; init; }
    internal decimal? Condition { get; init; }
    internal InventoryLocation Location { get; init; }
    internal GridSize? StorageGrid { get; }
}

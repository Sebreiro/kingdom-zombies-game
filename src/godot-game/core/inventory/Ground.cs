namespace KingdomZombies.Core.Inventory;

internal sealed record Ground : InventoryLocation
{
    internal Ground(string pileId)
    {
        PileId = pileId;
    }

    internal string PileId { get; }
}

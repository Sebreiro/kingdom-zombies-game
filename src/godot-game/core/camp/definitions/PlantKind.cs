namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>A plant kind, the food it yields and its stock after each dawn refill.</summary>
internal sealed record PlantKind
{
    internal PlantKind(string id, string itemId, int dawnStock)
    {
        Id = id;
        ItemId = itemId;
        DawnStock = dawnStock;
    }

    internal string Id { get; }
    internal string ItemId { get; }
    internal int DawnStock { get; }
}

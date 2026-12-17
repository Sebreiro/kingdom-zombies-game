namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryModelLocation
{
    internal InventoryModelLocation(string kind, string? targetId = null, string? slot = null, long? gridId = null,
            int? x = null, int? y = null, bool rotated = false, int? width = null, int? height = null)
    {
        Kind = kind;
        TargetId = targetId;
        Slot = slot;
        GridId = gridId;
        X = x;
        Y = y;
        Rotated = rotated;
        Width = width;
        Height = height;
    }

    internal string Kind { get; init; }
    internal string? TargetId { get; init; }
    internal string? Slot { get; init; }
    internal long? GridId { get; init; }
    internal int? X { get; init; }
    internal int? Y { get; init; }
    internal bool Rotated { get; init; }
    internal int? Width { get; init; }
    internal int? Height { get; init; }

    internal InventoryModelRect Area => new(x: X ?? 0, y: Y ?? 0, width: Width ?? 1, height: Height ?? 1);
}

using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryModelGrid
{
    internal InventoryModelGrid(string kind, long id, int width, int height, InventoryModelItem? container, long token,
            ImmutableArray<InventoryModelItem> items, ImmutableArray<long> ancestors)
    {
        Kind = kind;
        Id = id;
        Width = width;
        Height = height;
        Container = container;
        Token = token;
        Items = items;
        Ancestors = ancestors;
    }

    internal string Kind { get; init; }
    internal long Id { get; init; }
    internal int Width { get; init; }
    internal int Height { get; init; }
    internal InventoryModelItem? Container { get; init; }
    internal long Token { get; init; }
    internal ImmutableArray<InventoryModelItem> Items { get; init; }
    internal ImmutableArray<long> Ancestors { get; init; }
}

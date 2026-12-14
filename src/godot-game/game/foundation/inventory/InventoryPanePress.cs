using Godot;

namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryPanePress
{
    internal InventoryPanePress(Button opener, InventoryModelItem item, bool external, long token, Vector2 at,
            bool split)
    {
        Opener = opener;
        Item = item;
        External = external;
        Token = token;
        At = at;
        Split = split;
    }

    internal Button Opener { get; init; }
    internal InventoryModelItem Item { get; init; }
    internal bool External { get; init; }
    internal long Token { get; init; }
    internal Vector2 At { get; init; }
    internal bool Split { get; init; }
}

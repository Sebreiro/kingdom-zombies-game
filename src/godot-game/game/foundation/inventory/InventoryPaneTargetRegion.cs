using Godot;

namespace KingdomZombies.Foundation.Inventory;

internal sealed record InventoryPaneTargetRegion
{
    internal InventoryPaneTargetRegion(Control control, ScrollContainer? clip, InventoryModelGrid? grid, string? slot,
            string owner, string kind, InventoryModelItem? occupied, long token, int? quick)
    {
        Control = control;
        Clip = clip;
        Grid = grid;
        Slot = slot;
        Owner = owner;
        Kind = kind;
        Occupied = occupied;
        Token = token;
        Quick = quick;
    }

    internal Control Control { get; init; }
    internal ScrollContainer? Clip { get; init; }
    internal InventoryModelGrid? Grid { get; init; }
    internal string? Slot { get; init; }
    internal string Owner { get; init; }
    internal string Kind { get; init; }
    internal InventoryModelItem? Occupied { get; init; }
    internal long Token { get; init; }
    internal int? Quick { get; init; }
}

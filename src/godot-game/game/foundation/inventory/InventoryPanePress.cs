using Godot;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// A left item press that is held: it starts a drag when the pointer moves far enough, or completes a click when it is
/// released before. The area is the place of the opener at the press, for a redraw that replaces the opener.
/// </summary>
internal sealed record InventoryPanePress
{
    internal InventoryPanePress(Button opener, InventoryModelItem item, InventoryModelItemPress source, Vector2 at)
    {
        Opener = opener;
        Item = item;
        Source = source;
        At = at;
        Area = opener.GetGlobalRect();
    }

    internal Button Opener { get; init; }
    internal InventoryModelItem Item { get; init; }
    internal InventoryModelItemPress Source { get; init; }
    internal Vector2 At { get; init; }
    internal Rect2 Area { get; init; }

    /// <summary>Gets whether the press has started a drag. It never completes a click after that.</summary>
    internal bool Dragged { get; init; }

    internal bool External => Source.External;
    internal long Token => Source.DrawnToken;
    internal bool Split => Source.Split;
}

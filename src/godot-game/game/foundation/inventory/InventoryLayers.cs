namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The draw layers of the inventory. The layers of the windows and the menu count from the layer of the workspace.
/// </summary>
internal static class InventoryLayers
{
    internal const int Workspace = 50;

    internal const int BagWindow = 2;

    /// <summary>
    /// The item menu lies over the bag windows, but under the victory card. The card takes every click on it, so a menu
    /// that is drawn over it would show options that no click can reach.
    /// </summary>
    internal const int ItemMenu = 4;

    /// <summary>
    /// The details of the item that has the focus lie over the menu, but under the victory card.
    /// </summary>
    internal const int FocusDetails = 5;

    /// <summary>
    /// The outline of a dragged item lies over the bag windows. Inside a bag window it counts from the layer of that
    /// window, and there too it stays under the victory card.
    /// </summary>
    internal const int PlacementPreview = 3;
}

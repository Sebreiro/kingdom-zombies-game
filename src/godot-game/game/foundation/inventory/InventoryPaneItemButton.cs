using Godot;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The button of an item tile, a filled equipment slot or an item row. Its tooltip shows the lines of
/// <see cref="Control.TooltipText"/> as the same rows as the details of a focused item.
/// </summary>
internal sealed partial class InventoryPaneItemButton : Button
{
    public override GodotObject _MakeCustomTooltip(string forText)
    {
        return Details is { } details ? details.Build(text: forText, slot: Slot)
                : base._MakeCustomTooltip(forText: forText);
    }

    /// <summary>Gets or sets the builder of the tooltip, or null for the plain tooltip of the engine.</summary>
    internal InventoryPaneDetails? Details { get; set; }

    /// <summary>Gets or sets the slot name in the first line of the tooltip text, or nothing outside a slot.</summary>
    internal string Slot { get; set; } = "";
}

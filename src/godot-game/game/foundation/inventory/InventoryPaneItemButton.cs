using System.Collections.Immutable;
using Godot;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The button of an item tile, a filled equipment slot or an item row. Its tooltip shows the same rows as the details
/// of a focused item. <see cref="Control.TooltipText"/> says the same in lines, because the engine opens no tooltip
/// without it and screen readers read it.
/// </summary>
internal sealed partial class InventoryPaneItemButton : Button
{
    public override GodotObject _MakeCustomTooltip(string forText)
    {
        return Details is { } details ? details.Build(button: this)
                : base._MakeCustomTooltip(forText: forText);
    }

    /// <summary>Gets or sets the builder of the tooltip, or null for the plain tooltip of the engine.</summary>
    internal InventoryPaneDetails? Details { get; set; }

    /// <summary>Gets or sets the slot name above the name of the item, or nothing outside a slot.</summary>
    internal string Slot { get; set; } = "";

    /// <summary>Gets or sets the full name of the item.</summary>
    internal string Item { get; set; } = "";

    /// <summary>Gets or sets what the details tell about the item.</summary>
    internal ImmutableArray<InventoryFact> Facts { get; set; } = [];
}

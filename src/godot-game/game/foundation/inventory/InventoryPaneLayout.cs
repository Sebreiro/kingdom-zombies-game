using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The widget helpers of the inventory workspace: its slot frames, and the surfaces, labels, headings, buttons and
/// scroll flows it places through the camp layout this class owns, with the row flow and the removal of a node.
/// </summary>
internal sealed class InventoryPaneLayout
{
    internal const int EquipmentTop = 44;
    internal const int EquipmentWidth = 96;
    internal const int SlotFontSize = 16;
    internal const int SlotIconRegion = 34;
    internal const int RowGap = FoundationCampLayout.RowGap;

    internal InventoryPaneLayout(FoundationInventoryWorkspace owner, MainThreadGateway gateway, Control root)
    {
        _owner = owner;
        _gateway = gateway;
        _layout = new FoundationCampLayout(gateway: gateway);
        _root = root;
    }

    /// <summary>
    /// Places an own equipment slot in its column of the 320 px equipment column: 96 px slot columns at x 16 and 208
    /// around the 80 px silhouette, with 8 px gaps. A slot is a label region over an icon region of
    /// <see cref="SlotIconRegion"/> px (24 px icon, 4 px condition bar). A label that wraps gets one more 24 px body
    /// line, so the wrapped label never reaches the icon region.
    /// </summary>
    internal static InventoryModelRect EquipmentFrame(int column, int top, bool wrapped)
    {
        return new InventoryModelRect(x: column == 0 ? 16 : 208, y: top, width: EquipmentWidth,
                height: wrapped ? 84 : 60);
    }

    internal InventoryModelRect Bounds()
    {
        _gateway.RequireThread();
        return _layout.Bounds(root: _root);
    }

    internal Panel Surface(Control parent, string name, InventoryModelRect frame, float opacity)
    {
        _gateway.RequireThread();
        return _layout.Surface(parent: parent, name: name, frame: frame, opacity: opacity, theme: _owner.Art?.Theme);
    }

    internal void Put(Control control, InventoryModelRect frame)
    {
        _gateway.RequireThread();
        _layout.Put(control: control, frame: frame);
    }

    /// <summary>
    /// Places controls left to right from <paramref name="left"/> with an 8 px gap through the shared layout: each
    /// takes the larger of its current and minimum size. A right-aligned control is placed from that same width, the
    /// larger of its current and minimum widths, so its right edge keeps the margin whatever width it was created with.
    /// </summary>
    internal void Flow(float left, float top, float height, Control[] controls)
    {
        _gateway.RequireThread();
        _layout.Flow(left: left, top: top, height: height, controls: controls);
    }

    /// <summary>Gives a button of a compact row 8 px side padding instead of the theme's 16 px.</summary>
    internal void Compact(Button button)
    {
        _gateway.RequireThread();
        _layout.Compact(button: button);
    }

    /// <summary>A single-line label sized to its text, so a row can place it by its real width.</summary>
    internal Label Caption(Control parent, string text, int height)
    {
        _gateway.RequireThread();
        return _layout.Caption(parent: parent, text: text, height: height);
    }

    internal VBoxContainer ScrollFlow(Control parent, string name, InventoryModelRect at)
    {
        _gateway.RequireThread();
        return _layout.ScrollFlow(parent: parent, name: name, at: at);
    }

    internal Button ButtonAt(Control parent, string name, string text, InventoryModelRect at, Action action)
    {
        _gateway.RequireThread();
        return _layout.ButtonAt(parent: parent, name: name, text: text, at: at, action: action);
    }

    internal Label LabelAt(Control parent, string text, InventoryModelRect at, bool heading = false)
    {
        _gateway.RequireThread();
        return _layout.LabelAt(parent: parent, text: text, at: at, heading: heading);
    }

    internal Label TextLine(Control parent, string text)
    {
        _gateway.RequireThread();
        return _layout.TextLine(parent: parent, text: text);
    }

    internal Label BoundedHeading(Control parent, string text, float left, float top, float limit)
    {
        _gateway.RequireThread();
        return _layout.BoundedHeading(parent: parent, text: text, left: left, top: top, limit: limit);
    }

    internal void Retire(Control? node)
    {
        _gateway.RequireThread();
        _layout.Retire(node: node);
    }

    internal InventoryModelRect From(Rect2 rect)
    {
        _gateway.RequireThread();
        return new InventoryModelRect(x: (int)rect.Position.X, y: (int)rect.Position.Y,
                width: (int)rect.Size.X, height: (int)rect.Size.Y);
    }

    internal static InventoryModelRect Local(InventoryModelRect frame, InventoryModelRect origin)
    {
        return frame with { X = frame.X - origin.X, Y = frame.Y - origin.Y };
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly Control _root;
}

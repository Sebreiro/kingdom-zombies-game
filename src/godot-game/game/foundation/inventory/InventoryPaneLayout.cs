using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The widget helpers of the inventory workspace: the surfaces, labels, buttons and scroll flows it places through the
/// camp layout this class owns, with the row flow and the removal of a node. Where they go is decided by
/// <see cref="InventoryScreenFrames"/>.
/// </summary>
internal sealed class InventoryPaneLayout
{
    internal const int RowGap = FoundationCampLayout.RowGap;

    internal InventoryPaneLayout(FoundationInventoryWorkspace owner, MainThreadGateway gateway, InventoryTexts texts)
    {
        _owner = owner;
        _gateway = gateway;
        Texts = texts;
        _layout = new FoundationCampLayout(gateway: gateway);
    }

    /// <summary>Gets the texts of the inventory. Every pane takes its texts from here.</summary>
    internal InventoryTexts Texts { get; }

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

    /// <summary>Gives a button of a compact row 8 px side padding instead of the wider one of the theme.</summary>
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

    internal Label LabelAt(Control parent, string text, InventoryModelRect at)
    {
        _gateway.RequireThread();
        return _layout.LabelAt(parent: parent, text: text, at: at);
    }

    internal Label TextLine(Control parent, string text)
    {
        _gateway.RequireThread();
        return _layout.TextLine(parent: parent, text: text);
    }

    /// <summary>
    /// A wrapped text at a frame. The text is set after the label has its width: a label that enters the tree with its
    /// text and no width keeps the height of one word per line.
    /// </summary>
    internal Label Message(Control parent, string text, InventoryModelRect at)
    {
        _gateway.RequireThread();
        Label label = _layout.LabelAt(parent: parent, text: "", at: at);
        label.Text = text;
        return label;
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

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
}

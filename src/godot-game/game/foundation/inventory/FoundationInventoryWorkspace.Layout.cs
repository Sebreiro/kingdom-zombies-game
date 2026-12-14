using System;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Inventory;

internal sealed partial class FoundationInventoryWorkspace
{
    private const int EquipmentTop = 44;
    private const int EquipmentWidth = 96;
    private const int SlotFontSize = 16;
    private const int SlotIconRegion = 34;
    private const int RowGap = FoundationCampLayout.RowGap;

    /// <summary>
    /// Places an own equipment slot in its column of the 320 px equipment column: 96 px slot columns at x 16 and 208
    /// around the 80 px silhouette, with 8 px gaps. A slot is a label region over an icon region of
    /// <see cref="SlotIconRegion"/> px (24 px icon, 4 px condition bar). A label that wraps gets one more 24 px body
    /// line, so the wrapped label never reaches the icon region.
    /// </summary>
    private static InventoryModelRect EquipmentFrame(int column, int top, bool wrapped)
    {
        return new InventoryModelRect(x: column == 0 ? 16 : 208, y: top, width: EquipmentWidth,
                height: wrapped ? 84 : 60);
    }

    private InventoryModelRect Bounds()
    {
        _gateway.RequireThread();
        return _layout.Bounds(root: _root);
    }

    private Panel Surface(Control parent, string name, InventoryModelRect frame, float opacity)
    {
        _gateway.RequireThread();
        return _layout.Surface(parent: parent, name: name, frame: frame, opacity: opacity, theme: _art?.Theme);
    }

    private void Put(Control control, InventoryModelRect frame)
    {
        _gateway.RequireThread();
        _layout.Put(control: control, frame: frame);
    }

    /// <summary>
    /// Places controls left to right from <paramref name="left"/> with an 8 px gap through the shared layout: each
    /// takes the larger of its current and minimum size. A right-aligned control is placed from that same width, the
    /// larger of its current and minimum widths, so its right edge keeps the margin whatever width it was created with.
    /// </summary>
    private void Flow(float left, float top, float height, Control[] controls)
    {
        _gateway.RequireThread();
        _layout.Flow(left: left, top: top, height: height, controls: controls);
    }

    /// <summary>Gives a button of a compact row 8 px side padding instead of the theme's 16 px.</summary>
    private void Compact(Button button)
    {
        _gateway.RequireThread();
        _layout.Compact(button: button);
    }

    /// <summary>A single-line label sized to its text, so a row can place it by its real width.</summary>
    private Label Caption(Control parent, string text, int height)
    {
        _gateway.RequireThread();
        return _layout.Caption(parent: parent, text: text, height: height);
    }

    private VBoxContainer ScrollFlow(Control parent, string name, InventoryModelRect at)
    {
        _gateway.RequireThread();
        return _layout.ScrollFlow(parent: parent, name: name, at: at);
    }

    private Button ButtonAt(Control parent, string name, string text, InventoryModelRect at, Action action)
    {
        _gateway.RequireThread();
        return _layout.ButtonAt(parent: parent, name: name, text: text, at: at, action: action);
    }

    private Label LabelAt(Control parent, string text, InventoryModelRect at, bool heading = false)
    {
        _gateway.RequireThread();
        return _layout.LabelAt(parent: parent, text: text, at: at, heading: heading);
    }

    private Label TextLine(Control parent, string text)
    {
        _gateway.RequireThread();
        return _layout.TextLine(parent: parent, text: text);
    }

    private Button Option(VBoxContainer parent, string text, Action action)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Text = text,
            TooltipText = text,
            CustomMinimumSize = new Vector2(x: 0, y: 36)
        };
        parent.AddChild(node: button);
        button.Pressed += action;
        return button;
    }

    private VBoxContainer Popup(string title, Rect2 source)
    {
        _gateway.RequireThread();
        Control parent = _layer ?? throw new InvalidOperationException(message: "INVENTORY_LAYER");
        InventoryModelRect bounds = _model.Limit ?? Bounds();
        int left = Math.Clamp(value: (int)source.End.X + 6, min: bounds.X,
                max: Math.Max(val1: bounds.X, val2: bounds.X + bounds.Width - 278));
        int top = Math.Clamp(value: (int)source.Position.Y, min: bounds.Y,
                max: Math.Max(val1: bounds.Y, val2: bounds.Y + bounds.Height - 290));
        _popup = Surface(parent: parent, name: "ItemMenu", frame: new InventoryModelRect(x: left, y: top,
                width: 272, height: 280), opacity: 1);
        _popup.ZIndex = 20;
        var rows = new VBoxContainer
        {
            Name = "Options",
            Position = new Vector2(x: 12, y: 10),
            Size = new Vector2(x: 248, y: 260)
        };
        _popup.AddChild(node: rows);
        TextLine(parent: rows, text: title);
        return rows;
    }

    private void FocusFirst(VBoxContainer options)
    {
        _gateway.RequireThread();
        options.GetChildren().OfType<Button>().FirstOrDefault()?.GrabFocus();
    }

    private void Retire(Control? node)
    {
        _gateway.RequireThread();
        _layout.Retire(node: node);
    }

    private InventoryModelRect From(Rect2 rect)
    {
        _gateway.RequireThread();
        return new InventoryModelRect(x: (int)rect.Position.X, y: (int)rect.Position.Y,
                width: (int)rect.Size.X, height: (int)rect.Size.Y);
    }

    private static InventoryModelRect Local(InventoryModelRect frame, InventoryModelRect origin)
    {
        return frame with { X = frame.X - origin.X, Y = frame.Y - origin.Y };
    }

    private void ShowNotice(string text)
    {
        _gateway.RequireThread();
        RemoveNotice();
        _notice = LabelAt(parent: _root, text: text, at: new InventoryModelRect(x: 24, y: 76, width: 580, height: 36));
        _notice.ZIndex = 52;
        _noticeUntil = Time.GetTicksMsec() + 2000;
    }

    private void UpdateNotice()
    {
        _gateway.RequireThread();
        if (_notice is not null && Time.GetTicksMsec() >= _noticeUntil)
        {
            RemoveNotice();
        }
    }

    private void RemoveNotice()
    {
        Retire(node: _notice);
        _notice = null;
    }
}

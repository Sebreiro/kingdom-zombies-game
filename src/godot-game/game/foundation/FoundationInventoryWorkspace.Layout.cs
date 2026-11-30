using System;
using System.Linq;
using Godot;
using Model = KingdomZombies.Foundation.FoundationInventoryInteraction;

namespace KingdomZombies.Foundation;

internal sealed partial class FoundationInventoryWorkspace
{
    private const int EquipmentTop = 44;
    private const int EquipmentWidth = 96;
    private const int SlotFontSize = 16;
    private const int SlotIconRegion = 34;
    private const int RowGap = 8;
    private const int CompactPadding = 8;
    /// <summary>Every button state box Godot measures for a button's minimum size, mirrored forms included.</summary>
    private static readonly string[] _buttonBoxes = ["normal", "hover", "pressed", "disabled", "hover_pressed",
        "focus", "normal_mirrored", "hover_mirrored", "pressed_mirrored", "disabled_mirrored",
        "hover_pressed_mirrored"];

    /// <summary>
    /// Places an own equipment slot in its column of the 320 px equipment column: 96 px slot columns at x 16 and 208
    /// around the 80 px silhouette, with 8 px gaps. A slot is a label region over an icon region of
    /// <see cref="SlotIconRegion"/> px (24 px icon, 4 px condition bar). A label that wraps gets one more 24 px body
    /// line, so the wrapped label never reaches the icon region.
    /// </summary>
    private static Model.Rect EquipmentFrame(int column, int top, bool wrapped)
    {
        return new Model.Rect(x: column == 0 ? 16 : 208, y: top, width: EquipmentWidth, height: wrapped ? 84 : 60);
    }

    private Model.Rect Bounds()
    {
        _gateway.RequireThread();
        Vector2 size = _root.GetViewportRect().Size;
        return new Model.Rect(x: 24, y: 112, width: Math.Max(val1: 320, val2: (int)size.X - 48),
                height: Math.Max(val1: 240, val2: (int)size.Y - 192));
    }

    private Panel Surface(Control parent, string name, Model.Rect frame, float opacity)
    {
        _gateway.RequireThread();
        var panel = new Panel { Name = name, MouseFilter = Control.MouseFilterEnum.Stop };
        Put(control: panel, frame: frame);
        if (_art is { } art)
        {
            panel.AddThemeStyleboxOverride(name: "panel", stylebox: art.Theme.GetStylebox(name: "panel",
                    themeType: "PanelContainer"));
        }
        parent.AddChild(node: panel);
        var backing = new ColorRect
        {
            Name = "PanelBacking",
            Color = new Color(r: 0.094f, g: 0.145f, b: 0.169f, a: opacity),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(x: 8, y: 8),
            Size = new Vector2(x: frame.Width - 16, y: frame.Height - 16),
        };
        panel.AddChild(node: backing);
        return panel;
    }

    private void Put(Control control, Model.Rect frame)
    {
        _gateway.RequireThread();
        control.Position = new Vector2(x: frame.X, y: frame.Y);
        control.Size = new Vector2(x: frame.Width, y: frame.Height);
    }

    /// <summary>
    /// Places controls left to right from <paramref name="left"/> with an 8 px gap. Godot never draws a control below
    /// its themed minimum size (20 px text, 16 px button padding), so each takes the larger of its current and its
    /// minimum size and the next one starts after it. A right-aligned control is placed from that same width, the
    /// larger of its current and minimum widths, so its right edge keeps the margin whatever width it was created with.
    /// </summary>
    private void Flow(float left, float top, float height, Control[] controls)
    {
        _gateway.RequireThread();
        float x = left;
        foreach (Control control in controls)
        {
            Vector2 minimum = control.GetCombinedMinimumSize();
            control.Position = new Vector2(x: x, y: top);
            control.Size = new Vector2(x: Math.Max(val1: control.Size.X, val2: minimum.X),
                    y: Math.Max(val1: height, val2: minimum.Y));
            x += control.Size.X + RowGap;
        }
    }

    /// <summary>Gives a button of a compact row 8 px side padding instead of the theme's 16 px.</summary>
    private void Compact(Button button)
    {
        _gateway.RequireThread();
        foreach (string name in _buttonBoxes)
        {
            if (button.GetThemeStylebox(name: name).Duplicate() is StyleBox box)
            {
                box.ContentMarginLeft = CompactPadding;
                box.ContentMarginRight = CompactPadding;
                button.AddThemeStyleboxOverride(name: name, stylebox: box);
            }
        }
    }

    /// <summary>
    /// A single-line label sized to its text, so a row can place it by its real width. It is created unwrapped: a
    /// label that enters the tree wrapped keeps its wrapped minimum size (one word per line) for the frame, which
    /// drew the 06-26 diagnostic pager total 27×91 px under the row.
    /// </summary>
    private Label Caption(Control parent, string text, int height)
    {
        _gateway.RequireThread();
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.Off,
            VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(node: label);
        label.Size = new Vector2(x: 0, y: height);
        return label;
    }

    private VBoxContainer ScrollFlow(Control parent, string name, Model.Rect at)
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer { Name = name };
        Put(control: scroll, frame: at);
        parent.AddChild(node: scroll);
        var flow = new VBoxContainer { Name = "Rows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(node: flow);
        return flow;
    }

    private Button ButtonAt(Control parent, string name, string text, Model.Rect at, Action action)
    {
        _gateway.RequireThread();
        var button = new Button { Name = name, Text = text, TooltipText = text };
        Put(control: button, frame: at);
        parent.AddChild(node: button);
        button.Pressed += action;
        return button;
    }

    private Label LabelAt(Control parent, string text, Model.Rect at, bool heading = false)
    {
        _gateway.RequireThread();
        Label label = TextLine(parent: parent, text: text);
        Put(control: label, frame: at);
        if (heading)
        {
            label.AddThemeFontSizeOverride(name: "font_size", fontSize: 24);
            label.AddThemeFontOverride(name: "font", font: new FontVariation
            {
                BaseFont = label.GetThemeFont(name: "font"),
                VariationEmbolden = 0.5f,
            });
        }

        return label;
    }

    private Label TextLine(Control parent, string text)
    {
        _gateway.RequireThread();
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(node: label);
        return label;
    }

    private Button Option(VBoxContainer parent, string text, Action action)
    {
        _gateway.RequireThread();
        var button = new Button { Text = text, TooltipText = text,
            CustomMinimumSize = new Vector2(x: 0, y: 36) };
        parent.AddChild(node: button);
        button.Pressed += action;
        return button;
    }

    private VBoxContainer Popup(string title, Rect2 source)
    {
        _gateway.RequireThread();
        Control parent = _layer ?? throw new InvalidOperationException(message: "INVENTORY_LAYER");
        Model.Rect bounds = Bounds();
        int left = Math.Clamp(value: (int)source.End.X + 6, min: bounds.X,
                max: Math.Max(val1: bounds.X, val2: bounds.X + bounds.Width - 278));
        int top = Math.Clamp(value: (int)source.Position.Y, min: bounds.Y,
                max: Math.Max(val1: bounds.Y, val2: bounds.Y + bounds.Height - 290));
        _popup = Surface(parent: parent, name: "ItemMenu", frame: new Model.Rect(x: left, y: top,
                width: 272, height: 280), opacity: 1);
        _popup.ZIndex = 20;
        var rows = new VBoxContainer { Name = "Options", Position = new Vector2(x: 12, y: 10),
            Size = new Vector2(x: 248, y: 260) };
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
        if (node is not null && GodotObject.IsInstanceValid(instance: node))
        {
            node.GetParent()?.RemoveChild(node: node);
            node.QueueFree();
        }
    }

    private Model.Rect From(Rect2 rect)
    {
        _gateway.RequireThread();
        return new Model.Rect(x: (int)rect.Position.X, y: (int)rect.Position.Y,
                width: (int)rect.Size.X, height: (int)rect.Size.Y);
    }

    private static Model.Rect Local(Model.Rect frame, Model.Rect origin)
    {
        return frame with { X = frame.X - origin.X, Y = frame.Y - origin.Y };
    }

    private void ShowNotice(string text)
    {
        _gateway.RequireThread();
        RemoveNotice();
        _notice = LabelAt(parent: _root, text: text, at: new Model.Rect(x: 24, y: 76, width: 580, height: 36));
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

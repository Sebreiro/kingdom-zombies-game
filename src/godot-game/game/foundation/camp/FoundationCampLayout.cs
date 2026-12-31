using System;
using Godot;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Holds the one shared implementation of the workspace layout helpers: the delivered frame, steel surface, real-size
/// row flow, unwrapped captions, headings, scrolling lists and buttons. The inventory workspace and the camp window
/// (and the later camp tabs and site panel) place every control through it, so both surfaces measure alike.
/// </summary>
internal sealed class FoundationCampLayout
{
    internal const int RowGap = 8;

    internal FoundationCampLayout(MainThreadGateway gateway, CampAudioRequests? sounds = null)
    {
        _gateway = gateway;
        _sounds = sounds;
    }

    /// <summary>Gets the delivered Phase 6 workspace frame: (24, 112, 1232, 528) at 1280x720.</summary>
    internal InventoryModelRect Bounds(Control root)
    {
        _gateway.RequireThread();
        Vector2 size = root.GetViewportRect().Size;
        return new InventoryModelRect(x: 24, y: 112, width: Math.Max(val1: 320, val2: (int)size.X - 48),
                height: Math.Max(val1: 240, val2: (int)size.Y - 192));
    }

    /// <summary>
    /// Builds a rusted steel panel: a panel without a drawing of its own, which holds the controls and stops the mouse,
    /// over its steel at the given opacity.
    /// </summary>
    internal Panel Surface(Control parent, string name, InventoryModelRect frame, float opacity, Theme? theme)
    {
        _gateway.RequireThread();
        var panel = new Panel { Name = name, MouseFilter = Control.MouseFilterEnum.Stop };
        Put(control: panel, frame: frame);
        panel.AddThemeStyleboxOverride(name: "panel", stylebox: new StyleBoxEmpty());
        parent.AddChild(node: panel);
        var decor = new StyleDecor(painter: new StylePainter(gateway: _gateway, theme: theme), gateway: _gateway);
        Control backing = decor.AddSteel(parent: panel, name: "PanelBacking",
                rect: new Rect2(x: 0, y: 0, width: frame.Width, height: frame.Height),
                blood: frame.Width >= BloodWidth);
        backing.SelfModulate = new Color(r: 1, g: 1, b: 1, a: opacity);
        return panel;
    }

    internal void Put(Control control, InventoryModelRect frame)
    {
        _gateway.RequireThread();
        control.Position = new Vector2(x: frame.X, y: frame.Y);
        control.Size = new Vector2(x: frame.Width, y: frame.Height);
    }

    /// <summary>
    /// Places controls left to right from <paramref name="left"/> with one gap, 8 px if not given. Godot never
    /// draws a control below its themed minimum size, so each takes the larger of its current and its minimum size and
    /// the next one starts after it.
    /// </summary>
    internal void Flow(float left, float top, float height, Control[] controls, float gap = RowGap)
    {
        _gateway.RequireThread();
        float x = left;
        foreach (Control control in controls)
        {
            Vector2 minimum = control.GetCombinedMinimumSize();
            control.Position = new Vector2(x: x, y: top);
            control.Size = new Vector2(x: Math.Max(val1: control.Size.X, val2: minimum.X),
                    y: Math.Max(val1: height, val2: minimum.Y));
            x += control.Size.X + gap;
        }
    }

    /// <summary>Gets the width <see cref="Flow"/> gives a control: its current or minimum width, if larger.</summary>
    internal float Width(Control control)
    {
        _gateway.RequireThread();
        return Math.Max(val1: control.Size.X, val2: control.GetCombinedMinimumSize().X);
    }

    /// <summary>
    /// Gives a button of a compact row the side padding <see cref="CompactPadding"/> instead of the wider one of the
    /// theme.
    /// </summary>
    internal void Compact(Button button)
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
    /// label that enters the tree wrapped keeps its wrapped minimum size (one word per line) for the frame.
    /// </summary>
    internal Label Caption(Control parent, string text, int height)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.Off,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(node: label);
        label.Size = new Vector2(x: 0, y: height);
        return label;
    }

    /// <summary>Applies the delivered heading style: 24 px with an embolden variation of 0.5.</summary>
    internal void Heading(Label label)
    {
        _gateway.RequireThread();
        label.AddThemeFontSizeOverride(name: "font_size", fontSize: 24);
        label.AddThemeFontOverride(name: "font", font: new FontVariation
        {
            BaseFont = label.GetThemeFont(name: "font"),
            VariationEmbolden = 0.5f,
        });
    }

    /// <summary>
    /// Builds an unwrapped 36 px heading at its measured width that ends by <paramref name="limit"/>. A heading that
    /// would cross it is ellipsized and carries its full text as a tooltip (UIC-22).
    /// </summary>
    internal Label BoundedHeading(Control parent, string text, float left, float top, float limit)
    {
        _gateway.RequireThread();
        Label label = Caption(parent: parent, text: text, height: 36);
        Heading(label: label);
        (float width, bool cut) = FoundationCampInteraction.Fit(measured: label.GetCombinedMinimumSize().X,
                available: limit - left);
        if (cut)
        {
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.TooltipText = text;
            label.MouseFilter = Control.MouseFilterEnum.Pass;
        }

        label.Position = new Vector2(x: left, y: top);
        label.Size = new Vector2(x: width, y: 36);
        return label;
    }

    internal VBoxContainer ScrollFlow(Control parent, string name, InventoryModelRect at)
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer { Name = name };
        Put(control: scroll, frame: at);
        parent.AddChild(node: scroll);
        var flow = new VBoxContainer { Name = "Rows", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(node: flow);
        return flow;
    }

    /// <summary>
    /// Adds a button. It has no tooltip: a caller sets one when it says more than the text or when the text can be cut.
    /// </summary>
    internal Button ButtonAt(Control parent, string name, string text, InventoryModelRect at, Action action)
    {
        _gateway.RequireThread();
        var button = new Button { Name = name, Text = text };
        Put(control: button, frame: at);
        parent.AddChild(node: button);
        button.Pressed += action;
        if (_sounds is not null)
        {
            button.Pressed += Confirm;
            button.MouseEntered += Hover;
        }

        return button;
    }

    /// <summary>
    /// Wires the AU-26 hover sound to a hand-built camp button (Food and People rows, tabs, site order buttons) whose
    /// press handler queues its own confirm, so every camp control hovers like a ButtonAt button (07-29 1C1-IN-01).
    /// </summary>
    internal void Hovered(Button button)
    {
        _gateway.RequireThread();
        if (_sounds is not null)
        {
            button.MouseEntered += Hover;
        }
    }

    internal Label LabelAt(Control parent, string text, InventoryModelRect at, bool heading = false)
    {
        _gateway.RequireThread();
        Label label = TextLine(parent: parent, text: text);
        Put(control: label, frame: at);
        if (heading)
        {
            Heading(label: label);
        }

        return label;
    }

    /// <summary>
    /// Places an empty label named for the caller at a frame; the camp tabs set its text later. The frames of a tab
    /// stand close together, so a text with more lines than its frame has room for ends with an ellipsis.
    /// </summary>
    internal Label TextAt(Control content, string name, InventoryModelRect at, bool heading)
    {
        _gateway.RequireThread();
        Label label = LabelAt(parent: content, text: "", at: at, heading: heading);
        label.Name = name;
        label.MaxLinesVisible = Math.Max(val1: 1, val2: at.Height / LeastLine);
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return label;
    }

    internal Label TextLine(Control parent, string text)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(node: label);
        return label;
    }

    internal void Retire(Control? node)
    {
        _gateway.RequireThread();
        if (node is not null && GodotObject.IsInstanceValid(instance: node))
        {
            node.GetParent()?.RemoveChild(node: node);
            node.QueueFree();
        }
    }

    /// <summary>The least height that a frame gives to a line of text.</summary>
    private const int LeastLine = 22;
    private const int CompactPadding = 8;

    /// <summary>The narrowest panel with a blood splash. Bag windows and the item menu are narrower.</summary>
    private const int BloodWidth = 400;

    /// <summary>Every button state box Godot measures for a button's minimum size, mirrored forms included.</summary>
    private static readonly string[] _buttonBoxes = ["normal", "hover", "pressed", "disabled", "hover_pressed",
        "focus", "normal_mirrored", "hover_mirrored", "pressed_mirrored", "disabled_mirrored",
        "hover_pressed_mirrored"];

    private readonly MainThreadGateway _gateway;
    private readonly CampAudioRequests? _sounds;

    /// <summary>Queues the AU-26 confirm sound of a pressed ButtonAt button (engine-free).</summary>
    private void Confirm()
    {
        _sounds?.Add(key: "ui-confirm");
    }

    /// <summary>Queues the AU-26 hover sound when the pointer enters a ButtonAt button (engine-free).</summary>
    private void Hover()
    {
        _sounds?.Add(key: "ui-hover");
    }
}

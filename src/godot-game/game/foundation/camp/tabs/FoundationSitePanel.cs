using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the right-docked site panel (UA-4): one steel Surface at (808, 112, 448, 528) at 0.88 over a transparent
/// full-viewport capture layer, so the HUD action row stays visible and uncovered (D-21). It holds the bounded site
/// title, Close site, the current-site selector and its list, the scrolling body (status lines, the paid-work block
/// and the priced order blocks) and the feedback line. The engine-free <see cref="FoundationCampSites"/> decides every
/// text and enabled flag; controls are persistent and updated in place, so focus and the body scroll survive live
/// updates (UIC-18).
/// </summary>
internal sealed class FoundationSitePanel : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Close();
    }

    internal FoundationSitePanel(Control root, MainThreadGateway gateway, FoundationCampLayout layout,
            FoundationCampCopy copy, Action<string> order, Action<string> choose, Action toggle, Action close)
    {
        _root = root;
        _gateway = gateway;
        _layout = layout;
        _copy = copy;
        _order = order;
        _choose = choose;
        _toggle = toggle;
        _close = close;
    }

    /// <summary>
    /// Builds the capture layer, the Surface, Close site (measured from its real minimum width), the empty scrolling
    /// body and the feedback line. Any earlier panel is closed first.
    /// </summary>
    internal void Open(Theme? theme)
    {
        _gateway.RequireThread();
        Close();
        _layer = new Control
        {
            Name = "SitePanel",
            ZIndex = 50,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Theme = theme,
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
        _root.AddChild(node: _layer);
        _layer.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _layer.SetMeta(name: "capturing", value: true);
        Rect frame = FoundationCampSites.SiteFrame(bounds: _layout.Bounds(root: _root));
        Panel panel = _layout.Surface(parent: _layer, name: "SitePanels", frame: frame, opacity: 0.88f,
                theme: theme);
        string close = _copy.Text(id: FoundationCampInteraction.SiteCloseCopy);
        Button closeSite = _layout.ButtonAt(parent: panel, name: "CloseSite", text: close,
                at: new Rect(x: 0, y: 4, width: 0, height: 40), action: _close);
        closeSite.AccessibilityName = close;
        (float closeLeft, float titleLimit) = Sites.SiteHeader(frameWidth: frame.Width,
                closeWidth: _layout.Width(control: closeSite));
        _layout.Flow(left: closeLeft, top: 4, height: 40, controls: [closeSite]);
        var body = new ScrollContainer
        {
            Name = "SiteBody",
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel.AddChild(node: body);
        var column = new VBoxContainer { Name = "SiteColumn", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        column.AddThemeConstantOverride(name: "separation", constant: 4);
        body.AddChild(node: column);
        Label feedback = _layout.LabelAt(parent: panel, text: "", at: Sites.SiteFeedback);
        feedback.Name = "SiteFeedback";
        feedback.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
        _controls = new Controls(panel: panel, close: closeSite, body: body, column: column, feedback: feedback,
                titleLimit: titleLimit);
    }

    /// <summary>
    /// Writes one view into the persistent controls: the title (rebuilt only when its text changes), the selector and
    /// its list when several sites are in reach (UIC-19), the body, and the feedback line. While pending, or without
    /// a view, the body shows only the opening line and reuses no earlier content (UIC-04).
    /// </summary>
    internal void Apply(CampOrderView? view, ImmutableArray<(string Id, string Label)> choices, bool list,
            bool pending)
    {
        _gateway.RequireThread();
        if (_controls is not { } controls)
        {
            return;
        }

        if (view is not null && !StringComparer.Ordinal.Equals(x: view.Title, y: controls.TitleText))
        {
            _layout.Retire(node: controls.Title);
            controls.Title = _layout.BoundedHeading(parent: controls.Panel, text: view.Title, left: 16, top: 4,
                    limit: controls.TitleLimit);
            controls.Title.Name = "SiteTitle";
            controls.TitleText = view.Title;
        }

        bool selector = choices.Length > 1;
        Selector(controls: controls, choices: choices, list: list && selector, site: view?.Site);
        _layout.Put(control: controls.Body, frame: Sites.SiteBody(selector: selector));
        controls.Body.Visible = !(list && selector);
        if (pending || view is null)
        {
            Arrange(controls: controls, order: [Line(controls: controls, name: "SitePending",
                    text: _copy.Text(id: FoundationCampInteraction.PendingCopy), size: 16)]);
            controls.Feedback.Text = "";
            return;
        }

        Arrange(controls: controls, order: Body(controls: controls, view: view));
        controls.Feedback.Text = view.Feedback ?? "";
        if (!controls.Focused)
        {
            controls.Focused = true;
            Control first = view.Orders.Where(predicate: block => block.Enabled)
                    .Select(selector: block => controls.Rows.GetValueOrDefault(key: "Order_" + block.Kind))
                    .FirstOrDefault(predicate: control => control is not null) ?? controls.Close;
            first.GrabFocus();
        }
    }

    internal void Close()
    {
        _gateway.RequireThread();
        if (_layer is not null)
        {
            _layout.Retire(node: _layer);
        }

        _layer = null;
        _controls = null;
    }

    private const int BarHeight = 16;
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly FoundationCampCopy _copy;
    private readonly Action<string> _order;
    private readonly Action<string> _choose;
    private readonly Action _toggle;
    private readonly Action _close;
    private Control? _layer;
    private Controls? _controls;

    /// <summary>
    /// Shows the current-site button with the look of a chosen row when several sites are in reach, and the list of
    /// their labels while it is toggled open; otherwise both are retired.
    /// </summary>
    private void Selector(Controls controls, ImmutableArray<(string Id, string Label)> choices, bool list,
            string? site)
    {
        _gateway.RequireThread();
        if (choices.Length <= 1)
        {
            _layout.Retire(node: controls.Selector);
            controls.Selector = null;
        }
        else
        {
            string label = choices.FirstOrDefault(predicate: choice => StringComparer.Ordinal.Equals(x: choice.Id,
                    y: site)).Label ?? choices[0].Label;
            controls.Selector ??= _layout.ButtonAt(parent: controls.Panel, name: "SiteSelector", text: label,
                    at: Sites.SiteSelector, action: _toggle);
            controls.Selector.Text = label;
            controls.Selector.TooltipText = label;
            controls.Selector.ThemeTypeVariation = "CurrentButton";
            controls.Selector.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }

        string key = string.Join(separator: "\n", values: choices.Select(selector: choice => choice.Id + "\t"
                + choice.Label));
        if (!list || !StringComparer.Ordinal.Equals(x: key, y: controls.ChoiceKey))
        {
            _layout.Retire(node: controls.Choices);
            controls.Choices = null;
            controls.ChoiceKey = null;
        }

        if (list && controls.Choices is null)
        {
            VBoxContainer rows = _layout.ScrollFlow(parent: controls.Panel, name: "SiteChoices",
                    at: Sites.SiteBody(selector: true));
            foreach ((string id, string text) in choices)
            {
                Button choice = _layout.ButtonAt(parent: rows, name: "SiteChoice_" + id, text: text,
                        at: new Rect(x: 0, y: 0, width: 0, height: 48), action: () => _choose(obj: id));
                choice.CustomMinimumSize = new Vector2(x: 0, y: 48);
                choice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                choice.ThemeTypeVariation = StringComparer.Ordinal.Equals(x: id, y: site) ? "CurrentButton" : "";
            }

            controls.Choices = rows.GetParent<Control>();
            controls.ChoiceKey = key;
        }
    }

    /// <summary>
    /// Lists the body controls in order: status lines and the health bar, benefits, the paid-work block (with no
    /// order only the no-order line follows its title, UIC-03; a camp building without an order has no such block),
    /// then the Orders heading with one priced button and its note per block, or the empty-state body at the first
    /// block's position.
    /// </summary>
    private List<Control> Body(Controls controls, CampOrderView view)
    {
        _gateway.RequireThread();
        var order = new List<Control>();
        foreach ((string name, string? text) in new[] { ("SiteTier", view.TierLine), ("SiteState", view.StateLine),
            ("SiteHealth", view.HealthLine) })
        {
            if (text is not null)
            {
                order.Add(item: Line(controls: controls, name: name, text: text, size: 16));
            }
        }

        if (view.HealthFraction is { } health)
        {
            order.Add(item: Bar(controls: controls, name: "SiteHealthBar", fraction: health, repair: true));
        }

        for (int index = 0; index < view.Benefits.Length; index++)
        {
            order.Add(item: Line(controls: controls, name: "SiteBenefit_" + index, text: view.Benefits[index],
                    size: 16, quiet: true));
        }

        if (!view.HideWork)
        {
            Work(controls: controls, view: view, order: order);
        }

        order.Add(item: Line(controls: controls, name: "OrdersHeading", text: _copy.Text(id: "camp.orders.heading"),
                size: 24));
        foreach (CampOrderBlock block in view.Orders)
        {
            order.Add(item: OrderButton(controls: controls, block: block));
            if (block.Note is { } note)
            {
                order.Add(item: Line(controls: controls, name: "OrderNote_" + block.Kind, text: note, size: 16,
                        quiet: block.Enabled));
            }
        }

        if (view.Empty is { } empty)
        {
            order.Add(item: Line(controls: controls, name: "OrdersEmpty", text: empty, size: 16, quiet: true));
        }

        return order;
    }

    /// <summary>Adds the paid-work block: its heading, the order line, the bar, the workers and the reason.</summary>
    private void Work(Controls controls, CampOrderView view, List<Control> order)
    {
        _gateway.RequireThread();
        order.Add(item: Line(controls: controls, name: "WorkHeading", text: _copy.Text(id: "camp.work.heading"),
                size: 20));
        order.Add(item: Line(controls: controls, name: "WorkLine", text: view.Work.Line, size: 16));
        if (view.Work.Fraction is { } work)
        {
            order.Add(item: Bar(controls: controls, name: "WorkBar", fraction: work,
                    repair: view.Work.Repair));
        }

        foreach ((string name, string? text) in new[] { ("WorkWorkers", view.Work.Workers),
            ("WorkWaiting", view.Work.Waiting) })
        {
            if (text is not null)
            {
                order.Add(item: Line(controls: controls, name: name, text: text, size: 16));
            }
        }
    }

    /// <summary>
    /// Gets or creates a wrapped label of the column (never clipped: it grows on its backplate). A quiet line explains;
    /// a reason why a button is disabled is not quiet. A heading gets its font only inside the column, because it is
    /// made from the font of the theme.
    /// </summary>
    private Label Line(Controls controls, string name, string text, int size, bool quiet = false)
    {
        _gateway.RequireThread();
        if (controls.Rows.GetValueOrDefault(key: name) is not Label label)
        {
            label = new Label
            {
                Name = name,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            label.AddThemeFontSizeOverride(name: "font_size", fontSize: size);
            controls.Column.AddChild(node: label);
            if (size >= 24)
            {
                _layout.Heading(label: label);
            }

            controls.Rows[name] = label;
        }

        label.ThemeTypeVariation = quiet ? "QuietLabel" : "";
        label.Text = text;
        return label;
    }

    /// <summary>
    /// Gets or creates a 16 px bar: a dark track with a fill anchored to the committed fraction, the health colour for
    /// health and a paid repair, otherwise the accent (UA-13).
    /// </summary>
    private ColorRect Bar(Controls controls, string name, double fraction, bool repair)
    {
        _gateway.RequireThread();
        if (controls.Rows.GetValueOrDefault(key: name) is not ColorRect track)
        {
            track = new ColorRect
            {
                Name = name,
                Color = StylePalette.EmptySlot,
                CustomMinimumSize = new Vector2(x: 0, y: BarHeight),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            };
            var bar = new ColorRect { Name = "Fill", MouseFilter = Control.MouseFilterEnum.Ignore };
            track.AddChild(node: bar);
            bar.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
            controls.Column.AddChild(node: track);
            controls.Rows[name] = track;
        }

        ColorRect filled = track.GetNode<ColorRect>(path: "Fill");
        filled.Color = repair ? StylePalette.Health : StylePalette.Accent;
        filled.AnchorRight = (float)Math.Clamp(value: fraction, min: 0, max: 1);
        filled.OffsetRight = 0;
        return track;
    }

    /// <summary>Gets or creates a full-width priced button (48 px at least, growing with wrapped text).</summary>
    private Button OrderButton(Controls controls, CampOrderBlock block)
    {
        _gateway.RequireThread();
        string name = "Order_" + block.Kind;
        if (controls.Rows.GetValueOrDefault(key: name) is not Button button)
        {
            string kind = block.Kind;
            button = new Button
            {
                Name = name,
                CustomMinimumSize = new Vector2(x: 0, y: 48),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            controls.Column.AddChild(node: button);
            button.Pressed += () => _order(obj: kind);
            _layout.Hovered(button: button);
            controls.Rows[name] = button;
        }

        button.Text = block.Text;
        button.TooltipText = block.Note is null ? block.Text : block.Text + "\n" + block.Note;
        button.Disabled = !block.Enabled;
        return button;
    }

    /// <summary>Moves the listed controls into column order and retires every other body control.</summary>
    private void Arrange(Controls controls, List<Control> order)
    {
        _gateway.RequireThread();
        var keep = new HashSet<Control>(collection: order);
        foreach (string name in controls.Rows.Keys.ToList())
        {
            if (!keep.Contains(item: controls.Rows[name]))
            {
                _layout.Retire(node: controls.Rows[name]);
                _ = controls.Rows.Remove(key: name);
            }
        }

        for (int index = 0; index < order.Count; index++)
        {
            controls.Column.MoveChild(childNode: order[index], toIndex: index);
        }
    }

    /// <summary>Holds one open panel's persistent controls.</summary>
    private sealed class Controls
    {
        internal Controls(Panel panel, Button close, ScrollContainer body, VBoxContainer column, Label feedback,
                float titleLimit)
        {
            Panel = panel;
            Close = close;
            Body = body;
            Column = column;
            Feedback = feedback;
            TitleLimit = titleLimit;
        }

        internal Panel Panel { get; }
        internal Button Close { get; }
        internal ScrollContainer Body { get; }
        internal VBoxContainer Column { get; }
        internal Label Feedback { get; }
        internal float TitleLimit { get; }
        internal Dictionary<string, Control> Rows { get; } = new(comparer: StringComparer.Ordinal);
        internal Label? Title { get; set; }
        internal string? TitleText { get; set; }
        internal Button? Selector { get; set; }
        internal Control? Choices { get; set; }
        internal string? ChoiceKey { get; set; }
        internal bool Focused { get; set; }
    }
}

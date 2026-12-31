using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Proofs;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the right-docked site panel (UA-4): one steel Surface at (808, 112, 448, 528) at 0.88 over a transparent
/// full-viewport capture layer, so the HUD action row stays visible and uncovered (D-21). It holds the bounded site
/// title, Close site, the current-site selector and its list, the scrolling body (status lines, the bench of the
/// workshop, the paid-work block and the priced order blocks) and the feedback line. The engine-free
/// <see cref="FoundationCampSites"/> decides every text and enabled flag; <see cref="CampSiteRows"/> keeps the
/// controls and updates them in place, so focus and the body scroll survive live updates (UIC-18).
/// </summary>
internal sealed class FoundationSitePanel : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Close();
    }

    internal FoundationSitePanel(Control root, MainThreadGateway gateway, FoundationCampLayout layout,
            FoundationCampCopy copy, Action<string> order, Action<string> choose, Action toggle, Action close,
            Action<CampWindowTerms> bench, Func<string, Texture2D?> picture, InventoryPaneHold hold)
    {
        _root = root;
        _gateway = gateway;
        _layout = layout;
        _copy = copy;
        _order = order;
        _choose = choose;
        _toggle = toggle;
        _close = close;
        _bench = bench;
        _picture = picture;
        _hold = hold;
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
        float width = Math.Min(val1: _layout.Width(control: closeSite), val2: MostClose);
        closeSite.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        closeSite.Size = new Vector2(x: width, y: 40);
        (float closeLeft, float titleLimit) = Sites.SiteHeader(frameWidth: frame.Width,
                closeWidth: width);
        _layout.Flow(left: closeLeft, top: 4, height: 40, controls: [closeSite]);
        var body = new ScrollContainer
        {
            Name = "SiteBody",
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel.AddChild(node: body);
        var column = new VBoxContainer { Name = "SiteColumn", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        body.AddChild(node: column);
        Label feedback = _layout.LabelAt(parent: panel, text: "", at: Sites.SiteFeedback);
        feedback.Name = "SiteFeedback";
        feedback.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
        var rows = new CampSiteRows(column: column, layout: _layout, gateway: _gateway);
        _controls = new Controls(panel: panel, close: closeSite, body: body, rows: rows, feedback: feedback,
                bench: new CampWorkshopPanel(rows: rows, layout: _layout, gateway: _gateway, press: _bench,
                        picture: _picture), titleLimit: titleLimit);
    }

    /// <summary>
    /// Writes one view into the persistent controls: the title (rebuilt only when its text changes), the selector and
    /// its list when several sites are in reach (UIC-19), the body, and the feedback line. While pending, or without
    /// a view, the body shows only the opening line and reuses no earlier content (UIC-04). The focus is never lost: a
    /// control that leaves or a slot of the bench that empties hands it on.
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
            controls.Rows.Arrange(order: [controls.Rows.Line(name: "SitePending",
                    text: _copy.Text(id: FoundationCampInteraction.PendingCopy), size: 16)]);
            controls.Feedback.Text = "";
            KeepFocus(controls: controls, next: null);
            return;
        }

        List<Control> order = Body(controls: controls, view: view, emptied: out bool emptied);
        controls.Rows.Arrange(order: order);
        controls.Feedback.Text = view.Feedback ?? "";
        KeepFocus(controls: controls, next: Next(controls: controls, view: view, emptied: emptied));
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

    /// <summary>The widest Close site button. A longer text ends with an ellipsis.</summary>
    private const float MostClose = 200;
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly FoundationCampCopy _copy;
    private readonly Action<string> _order;
    private readonly Action<string> _choose;
    private readonly Action _toggle;
    private readonly Action _close;
    private readonly Action<CampWindowTerms> _bench;
    private readonly Func<string, Texture2D?> _picture;
    private readonly InventoryPaneHold _hold;
    private Control? _layer;
    private Controls? _controls;

    /// <summary>
    /// Gets the control that the view gives the focus to, or null when the focus stays. The first view of an open panel
    /// gives it to the first product of the bench, else to the first order that can be pressed, else to Close site. A
    /// slot that emptied hands it to the last filled slot, else to Close site: the next press of the same key must not
    /// queue a product (R18-25).
    /// </summary>
    private static Control? Next(Controls controls, CampOrderView view, bool emptied)
    {
        Control? product = view.Bench is null ? null : controls.Bench.FirstProduct();
        if (controls.Focused)
        {
            return emptied ? controls.Bench.LastQueued() ?? controls.Close : null;
        }

        controls.Focused = true;
        return product ?? view.Orders.Where(predicate: block => block.Enabled)
                .Select(selector: block => controls.Rows.Find(name: "Order_" + block.Kind))
                .FirstOrDefault(predicate: control => control is not null) ?? controls.Close;
    }

    /// <summary>
    /// Gives the focus to the next control. Without one, a panel that had the focus and lost it with a control that
    /// left gives it to Close site: a second press of the same key must not buy or queue anything (R18-25). A panel
    /// that did not have the focus takes nothing from a menu above it.
    /// </summary>
    private void KeepFocus(Controls controls, Control? next)
    {
        _gateway.RequireThread();
        Viewport viewport = controls.Panel.GetViewport();
        if (next is null && controls.Held && viewport.GuiGetFocusOwner() is null)
        {
            next = controls.Close;
        }

        next?.GrabFocus();
        controls.Held = viewport.GuiGetFocusOwner() is { } owner && controls.Panel.IsAncestorOf(node: owner);
    }

    /// <summary>
    /// Shows the current-site button with the look of a chosen row when several sites are in reach, and the list of
    /// their labels while it is toggled open; otherwise both are retired. The list shows other sites or labels only
    /// when the player holds no button, or the press on a row would be lost (U-63).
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
        if (!list || !Sites.KeepsChoices(drawn: controls.ChoiceKey, shown: key, held: _hold.Waits(dragging: false)))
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
                choice.TooltipText = text;
                choice.CustomMinimumSize = new Vector2(x: 0, y: 48);
                choice.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                choice.ThemeTypeVariation = StringComparer.Ordinal.Equals(x: id, y: site) ? "CurrentButton" : "";
            }

            controls.Choices = rows.GetParent<Control>();
            controls.ChoiceKey = key;
        }
    }

    /// <summary>
    /// Lists the body controls in order: status lines and the health bar, benefits, the bench of a standing workshop
    /// (<paramref name="emptied"/> says that its focused slot is empty now), the paid-work block (with no order only
    /// the no-order line follows its title, UIC-03; a camp building without an order has no such block), then the
    /// Orders heading with one priced button and its note per block, or the empty-state body at the first block's
    /// position.
    /// </summary>
    private List<Control> Body(Controls controls, CampOrderView view, out bool emptied)
    {
        _gateway.RequireThread();
        var order = new List<Control>();
        foreach ((string name, string? text) in new[] { ("SiteTier", view.TierLine), ("SiteState", view.StateLine),
            ("SiteHealth", view.HealthLine) })
        {
            if (text is not null)
            {
                order.Add(item: controls.Rows.Line(name: name, text: text, size: 16));
            }
        }

        if (view.HealthFraction is { } health)
        {
            order.Add(item: controls.Rows.Bar(name: "SiteHealthBar", fraction: health, repair: true));
        }

        for (int index = 0; index < view.Benefits.Length; index++)
        {
            order.Add(item: controls.Rows.Line(name: "SiteBenefit_" + index, text: view.Benefits[index],
                    size: 16, quiet: true));
        }

        emptied = view.Bench is { } bench && controls.Bench.Write(view: bench, order: order);
        if (!view.HideWork)
        {
            Work(controls: controls, view: view, order: order);
        }

        order.Add(item: controls.Rows.Line(name: "OrdersHeading", text: _copy.Text(id: "camp.orders.heading"),
                size: 24));
        foreach (CampOrderBlock block in view.Orders)
        {
            string kind = block.Kind;
            order.Add(item: controls.Rows.Button(name: "Order_" + kind, text: block.Text,
                    description: block.Note ?? "", enabled: block.Enabled, press: () => _order(obj: kind)));
            if (block.Note is { } note)
            {
                order.Add(item: controls.Rows.Line(name: "OrderNote_" + block.Kind, text: note, size: 16,
                        quiet: block.Enabled));
            }
        }

        if (view.Empty is { } empty)
        {
            order.Add(item: controls.Rows.Line(name: "OrdersEmpty", text: empty, size: 16, quiet: true));
        }

        return order;
    }

    /// <summary>Adds the paid-work block: its heading, the order line, the bar, the workers and the reason.</summary>
    private void Work(Controls controls, CampOrderView view, List<Control> order)
    {
        _gateway.RequireThread();
        order.Add(item: controls.Rows.Line(name: "WorkHeading", text: _copy.Text(id: "camp.work.heading"),
                size: 20));
        order.Add(item: controls.Rows.Line(name: "WorkLine", text: view.Work.Line, size: 16));
        if (view.Work.Fraction is { } work)
        {
            order.Add(item: controls.Rows.Bar(name: "WorkBar", fraction: work,
                    repair: view.Work.Repair));
        }

        foreach ((string name, string? text) in new[] { ("WorkWorkers", view.Work.Workers),
            ("WorkWaiting", view.Work.Waiting) })
        {
            if (text is not null)
            {
                order.Add(item: controls.Rows.Line(name: name, text: text, size: 16));
            }
        }
    }

    /// <summary>Holds one open panel's persistent controls.</summary>
    private sealed class Controls
    {
        internal Controls(Panel panel, Button close, ScrollContainer body, CampSiteRows rows, Label feedback,
                CampWorkshopPanel bench, float titleLimit)
        {
            Panel = panel;
            Close = close;
            Body = body;
            Rows = rows;
            Feedback = feedback;
            Bench = bench;
            TitleLimit = titleLimit;
        }

        internal Panel Panel { get; }
        internal Button Close { get; }
        internal ScrollContainer Body { get; }
        internal CampSiteRows Rows { get; }
        internal Label Feedback { get; }
        internal CampWorkshopPanel Bench { get; }
        internal float TitleLimit { get; }
        internal Label? Title { get; set; }
        internal string? TitleText { get; set; }
        internal Button? Selector { get; set; }
        internal Control? Choices { get; set; }
        internal string? ChoiceKey { get; set; }

        /// <summary>Gets or sets whether the first view of the open panel gave the focus.</summary>
        internal bool Focused { get; set; }

        /// <summary>Gets or sets whether a control of the panel had the focus after the last update.</summary>
        internal bool Held { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the Main building tab (D-12, D-15, D-16) in the content frame: the Status column (tier, health bar,
/// benefits, the bell and the paid-work block, the focal point) and the Orders column (at most three priced blocks
/// with their explanation or reason, the truthful empty state and the feedback line). The engine-free
/// <see cref="FoundationCampSites"/> decides every text and enabled flag; controls are built once per content build and
/// updated in place, and optional ones are created or retired as the view changes.
/// </summary>
internal sealed class CampMainTab
{
    internal CampMainTab(FoundationCampWindow owner, MainThreadGateway gateway,
            Func<FoundationCoordinator?> coordinator, FoundationCampLayout layout, FoundationCampCopy copy,
            Model model, ControlNames names)
            : this(gateway: gateway, layout: layout, copy: copy, model: model, feed: new CampPeopleFeed(
                    readback: () => owner.Readback, epoch: () => owner.Epoch, now: () => owner.Now,
                    survivor: () => coordinator()?.LocalRunControl?.survivorId,
                    confirm: () => owner.Sounds.Add(key: "ui-confirm"),
                    submit: terms => owner.Submit(tab: CampWindowTab.Main, terms: terms),
                    inText: text => names.InText(text: text)))
    {
    }

    /// <summary>Makes the tab without a window. The tab confirms no choice, so it leaves that sound of the feed.
    /// </summary>
    /// <param name="gateway">The guard of the main thread.</param>
    /// <param name="layout">The shared layout helper.</param>
    /// <param name="copy">The game texts.</param>
    /// <param name="model">Holds the request in flight and the answers of the host.</param>
    /// <param name="feed">Everything else the tab reads and sends.</param>
    internal CampMainTab(MainThreadGateway gateway, FoundationCampLayout layout, FoundationCampCopy copy, Model model,
            CampPeopleFeed feed)
    {
        _gateway = gateway;
        _layout = layout;
        _copy = copy;
        _model = model;
        _feed = feed;
        _bell = new CampBellBlock(gateway: gateway, layout: layout);
    }

    /// <summary>Gets the Main view of the last update, whose feedback ID the window observation records.</summary>
    internal CampOrderView? MainView => _mainView;

    /// <summary>
    /// Builds the Main building controls at the UI-SPEC content-local frames (content origin at screen (24, 160)):
    /// the Status column's heading, tier, health, bar, benefits and paid-work title and line, then the Orders column's
    /// heading, empty body and feedback line. Every element ends by content-local y 464. The bell is the first button,
    /// so the focus reaches it before the orders. Then it fills them.
    /// </summary>
    internal void DrawMain(Control content)
    {
        _gateway.RequireThread();
        _main.Open(watermark: CampRosterReader.LastEvent(world: Readback?.World));
        Rect status = Sites.MainStatus;
        Rect orders = Sites.MainOrders;
        Label heading = _layout.TextAt(content: content, name: "MainHeading", at: In(column: status, y: 0, height: 36),
                heading: true);
        heading.Text = _copy.Text(id: "camp.structure.main");
        Label workHeading = _layout.TextAt(content: content, name: "MainWorkHeading", at: In(column: status, y: 316,
                height: 28), heading: false);
        workHeading.Text = _copy.Text(id: "camp.work.heading");
        workHeading.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
        Label ordersHeading = _layout.TextAt(content: content, name: "MainOrdersHeading", at: In(column: orders, y: 0,
                height: 36), heading: true);
        ordersHeading.Text = _copy.Text(id: "camp.orders.heading");
        _mainControls = new MainControls(content: content,
                tier: _layout.TextAt(content: content, name: "MainTier", at: In(column: status, y: 40,
                        height: LineHeight), heading: false),
                health: _layout.TextAt(content: content, name: "MainHealth", at: In(column: status, y: 64,
                        height: LineHeight), heading: false),
                healthBar: MainBar(content: content, name: "MainHealthBar", at: In(column: status, y: 92,
                        height: BarHeight)),
                benefits: [.. Enumerable.Range(start: 0, count: 4).Select(selector: index => _layout.TextAt(
                        content: content, name: "MainBenefit_" + index, at: In(column: status,
                                y: 116 + (index * LineHeight), height: LineHeight), heading: false))],
                line: _layout.TextAt(content: content, name: "MainWorkLine", at: In(column: status, y: 344,
                        height: LineHeight), heading: false),
                empty: _layout.TextAt(content: content, name: "MainOrdersEmpty", at: In(column: orders,
                        frame: Sites.MainEmpty), heading: false),
                feedback: _layout.TextAt(content: content, name: "MainFeedback", at: In(column: orders,
                        frame: Sites.MainFeedback), heading: false));
        foreach (Label quiet in _mainControls.Benefits.Append(element: _mainControls.Empty))
        {
            quiet.ThemeTypeVariation = "QuietLabel";
        }

        _bell.Draw(content: content, button: In(column: status, frame: Sites.MainBell),
                state: In(column: status, frame: Sites.MainBellState), press: RingBell);
        UpdateMain();
    }

    /// <summary>
    /// Builds the Main view from the current readback and writes it into the persistent controls. Without a Main
    /// Sites row (Phase 6 fixture worlds), the living control or the world, only the headings, camp.work.none and a
    /// bell that is off show.
    /// </summary>
    internal void UpdateMain()
    {
        if (_mainControls is not { } controls)
        {
            return;
        }

        CampOrderView? view = Readback is { World: { } world } readback && Sites.MainId(world: world) is { } main
                && _feed.Survivor is { } survivor ? _main.Build(copy: _copy,
                        readback: readback, epoch: Epoch, survivor: survivor, generation: Epoch, site: main,
                        result: _model.Requests.Result(tab: CampWindowTab.Main, now: Now), inFlight: _model.InFlight,
                        now: Now) : null;
        _mainView = view;
        _bellView = CampBellLines.Build(copy: _copy, world: Readback?.World,
                rows: CampActionRows.Read(readback: Readback, epoch: Epoch), inFlight: _model.InFlight,
                result: _model.Requests.Result(tab: CampWindowTab.Main, now: Now));
        _bell.Apply(view: _bellView with { State = _feed.InText(text: _bellView.State) });
        ApplyMainStatus(controls: controls, view: view);
        ApplyMainOrders(controls: controls, view: view);
    }

    /// <summary>Clears the Main view state (watermark, feedback, orders) when the tab is left or closed.</summary>
    internal void Reset()
    {
        _main.Reset();
    }

    /// <summary>Forgets the controls of the last content build when the content is rebuilt or removed.</summary>
    internal void ForgetControls()
    {
        _mainControls = null;
        _bell.Forget();
    }

    private const int LineHeight = 24;
    private const int BarHeight = 16;
    private const int NoteOffset = 52;
    private readonly MainThreadGateway _gateway;
    private readonly CampPeopleFeed _feed;
    private readonly FoundationCampLayout _layout;
    private readonly FoundationCampCopy _copy;
    private readonly Model _model;
    private readonly FoundationCampSites _main = new();
    private readonly CampBellBlock _bell;
    private MainControls? _mainControls;
    private CampOrderView? _mainView;
    private CampBellView? _bellView;

    private FoundationRunReadback? Readback => _feed.Readback;
    private long Epoch => _feed.Epoch;
    private long Now => _feed.Now;

    /// <summary>
    /// Writes the Status column: tier or state line, health with its bar, the benefit lines and the paid-work block.
    /// With no order the no-order line takes the order-line position and the bar, workers and waiting reason are
    /// retired (UIC-03); a paid repair bar takes the health colour (UA-13).
    /// </summary>
    private void ApplyMainStatus(MainControls controls, CampOrderView? view)
    {
        _gateway.RequireThread();
        controls.Tier.Text = view?.TierLine ?? view?.StateLine ?? "";
        controls.Health.Text = view?.HealthLine ?? "";
        controls.HealthBar.Visible = view?.HealthFraction is not null;
        FillBar(bar: controls.HealthBar, fraction: view?.HealthFraction ?? 0, repair: true);
        for (int index = 0; index < controls.Benefits.Length; index++)
        {
            controls.Benefits[index].Text = view is not null && index < view.Benefits.Length
                    ? view.Benefits[index] : "";
        }

        CampOrderWork? work = view?.Work;
        controls.Line.Text = work?.Line ?? _copy.Text(id: "camp.work.none");
        Rect status = Sites.MainStatus;
        if (work?.Fraction is { } fraction)
        {
            controls.WorkBar ??= MainBar(content: controls.Content, name: "MainWorkBar", at: In(column: status,
                    y: 372, height: BarHeight));
            FillBar(bar: controls.WorkBar, fraction: fraction, repair: work.Repair);
        }
        else
        {
            _layout.Retire(node: controls.WorkBar);
            controls.WorkBar = null;
        }

        controls.Workers = Optional(controls: controls, label: controls.Workers, name: "MainWorkers",
                text: work?.Workers, at: In(column: status, y: 392, height: LineHeight));
        controls.Waiting = Optional(controls: controls, label: controls.Waiting, name: "MainWaiting",
                text: work?.Waiting, at: In(column: status, y: 416, height: 48));
    }

    /// <summary>
    /// Writes the Orders column: one priced button per block from y 44 at a 112 px pitch (at most three), each with
    /// its two-line note 4 px below (in the full text colour when it says why the button is off, else quiet), the
    /// empty-state body at the first block's position, and the feedback line. Blocks beyond the view's count are
    /// retired; one that held the focus gives it to the tab button, where a second press buys nothing.
    /// </summary>
    private void ApplyMainOrders(MainControls controls, CampOrderView? view)
    {
        _gateway.RequireThread();
        Rect orders = Sites.MainOrders;
        IEnumerable<CampOrderBlock> blocks = view?.Orders.Take(count: 3) ?? [];
        var shown = new HashSet<string>(comparer: StringComparer.Ordinal);
        int index = 0;
        foreach (CampOrderBlock block in blocks)
        {
            string kind = block.Kind;
            int top = FoundationCampSites.BlockTop(index: index++);
            if (!controls.Orders.TryGetValue(key: kind, value: out (Button Button, Label Note) row))
            {
                Button button = _layout.ButtonAt(parent: controls.Content, name: "MainOrder_" + kind, text: "",
                        at: In(column: orders, y: top, height: 48), action: () => PlaceMainOrder(kind: kind));
                button.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                row = (button, _layout.TextAt(content: controls.Content, name: "MainOrderNote_" + kind,
                        at: In(column: orders, y: top + NoteOffset, height: 48), heading: false));
                controls.Orders[kind] = row;
            }

            _layout.Put(control: row.Button, frame: In(column: orders, y: top, height: 48));
            _layout.Put(control: row.Note, frame: In(column: orders, y: top + NoteOffset, height: 48));
            row.Button.Text = block.Text;
            row.Button.AccessibilityDescription = block.Note ?? "";
            row.Button.Disabled = !block.Enabled;
            row.Note.Text = block.Note ?? "";
            row.Note.ThemeTypeVariation = block.Enabled ? "QuietLabel" : "";
            _ = shown.Add(item: kind);
        }

        foreach (string gone in controls.Orders.Keys.Where(predicate: kind => !shown.Contains(item: kind)).ToList())
        {
            if (controls.Orders[gone].Button.HasFocus())
            {
                controls.Content.GetParent()?.GetNodeOrNull<Button>(path: "CampTab_" + CampWindowTab.Main)?.GrabFocus();
            }

            _layout.Retire(node: controls.Orders[gone].Button);
            _layout.Retire(node: controls.Orders[gone].Note);
            _ = controls.Orders.Remove(key: gone);
        }

        controls.Empty.Text = view?.Empty ?? "";
        controls.Feedback.Text = view?.Feedback ?? "";
    }

    /// <summary>Builds a bar: a dark track and its fill child anchored to a fraction of its width.</summary>
    private ColorRect MainBar(Control content, string name, Rect at)
    {
        _gateway.RequireThread();
        var track = new ColorRect
        {
            Name = name,
            Color = StylePalette.EmptySlot,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        content.AddChild(node: track);
        _layout.Put(control: track, frame: at);
        var fill = new ColorRect { Name = "Fill", MouseFilter = Control.MouseFilterEnum.Ignore };
        track.AddChild(node: fill);
        fill.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        return track;
    }

    /// <summary>Fills a bar from the committed fraction, clamped: the health colour or the accent (UA-13).</summary>
    private void FillBar(ColorRect bar, double fraction, bool repair)
    {
        _gateway.RequireThread();
        ColorRect fill = bar.GetNode<ColorRect>(path: "Fill");
        fill.Color = repair ? StylePalette.Health : StylePalette.Accent;
        fill.AnchorRight = (float)Math.Clamp(value: fraction, min: 0, max: 1);
        fill.OffsetRight = 0;
    }

    /// <summary>Creates a wrapped Body line when it has text, or retires it when it has none.</summary>
    private Label? Optional(MainControls controls, Label? label, string name, string? text, Rect at)
    {
        _gateway.RequireThread();
        if (text is null)
        {
            _layout.Retire(node: label);
            return null;
        }

        Label line = label ?? _layout.TextAt(content: controls.Content, name: name, at: at, heading: false);
        line.Text = text;
        return line;
    }

    /// <summary>Submits exactly the visible priced block of the main building (D-12: no confirmation).</summary>
    private void PlaceMainOrder(string kind)
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Main);
        _main.Dismiss();
        if (_mainView is { } view)
        {
            _feed.Submit(terms: Sites.Order(view: view, kind: kind));
        }
    }

    /// <summary>Sends the ring that the bell button shows; a press on a button that is off sends nothing.</summary>
    private void RingBell()
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Main);
        _main.Dismiss();
        _feed.Submit(terms: _bellView?.Terms);
    }

    /// <summary>Gets a content-local frame from a column-local top and height at the column's full width.</summary>
    private static Rect In(Rect column, int y, int height)
    {
        return new Rect(x: column.X, y: column.Y + y, width: column.Width, height: height);
    }

    /// <summary>Gets a content-local frame from a column-local frame.</summary>
    private static Rect In(Rect column, Rect frame)
    {
        return new Rect(x: column.X + frame.X, y: column.Y + frame.Y, width: frame.Width, height: frame.Height);
    }

    /// <summary>Holds the Main building tab's persistent controls for one content build.</summary>
    private sealed class MainControls
    {
        internal MainControls(Control content, Label tier, Label health, ColorRect healthBar,
                Label[] benefits, Label line, Label empty, Label feedback)
        {
            Content = content;
            Tier = tier;
            Health = health;
            HealthBar = healthBar;
            Benefits = benefits;
            Line = line;
            Empty = empty;
            Feedback = feedback;
        }

        internal Control Content { get; }
        internal Label Tier { get; }
        internal Label Health { get; }
        internal ColorRect HealthBar { get; }
        internal Label[] Benefits { get; }
        internal Label Line { get; }
        internal Label Empty { get; }
        internal Label Feedback { get; }
        internal ColorRect? WorkBar { get; set; }
        internal Label? Workers { get; set; }
        internal Label? Waiting { get; set; }
        internal Dictionary<string, (Button Button, Label Note)> Orders { get; } = new(
                comparer: StringComparer.Ordinal);
    }
}

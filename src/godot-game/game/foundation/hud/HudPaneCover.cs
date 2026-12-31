using System;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using HudState = KingdomZombies.Foundation.Hud.FoundationHudState;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The layout of the run HUD while the inventory or the camp window covers the screen: health, stamina, load and the
/// clock lie above the dark backdrop, everything else is hidden. It moves the controls of the other panes and puts them
/// back when the screen closes. The construction site panel does not cover the screen. Over an open run menu it raises
/// the clock, so the coming night stays readable; everything else stays below the menu.
/// </summary>
internal sealed class HudPaneCover
{
    /// <summary>The layer of the ordinary HUD.</summary>
    internal const int HudLayer = HudLayers.Hud;

    /// <summary>The layer above the full-screen layers (50) and below their notices (52).</summary>
    internal const int CoverLayer = HudLayers.Cover;

    internal HudPaneCover(HudRunScene owner, MainThreadGateway gateway, FoundationCampCopy copy, Control root)
    {
        _owner = owner;
        _copy = copy;
        _gateway = gateway;
        _root = root;
    }

    /// <summary>Gets whether a full-screen layer is open. The value of a meter then leaves out its name.</summary>
    internal bool Covered => _frames is not null;

    /// <summary>Gets the place of the alarm sign while a full-screen layer is open, else null.</summary>
    internal InventoryModelRect? AlarmPlace => _frames?.AlarmSign;

    /// <summary>Gets the height at which the clock and the sign of the alarm are drawn now.</summary>
    internal int PlateLayer => HudLayers.Plate(covered: Covered, menu: _menu);

    /// <summary>
    /// Adds the parts that only this layout shows and notes where the shared ones lie. Call it once the other panes are
    /// built.
    /// </summary>
    internal void BuildCover(Control panel, Theme theme)
    {
        _gateway.RequireThread();
        _painter = new StylePainter(gateway: _gateway, theme: theme);
        _health = AddMeter(box: panel.GetNode<Control>(path: "Health"), title: "hud.health", fill: StylePalette.Health);
        _stamina = AddMeter(box: panel.GetNode<Control>(path: "Stamina"), title: "hud.stamina",
                fill: StylePalette.Stamina);
        var load = new Control { Name = "Load", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        panel.AddChild(node: load);
        _ = _owner.Text(parent: load, name: "Value", at: default);
        _load = AddMeter(box: load, title: "hud.load", fill: StylePalette.Load);
        _clock = panel.GetNode<Control>(path: "ClockBackplate");
        _clockHome = Frame(control: _clock);
        if (_owner.RunTint is { } tint)
        {
            _pulse = tint.GetNode<Control>(path: "HealthPulse");
            _pulseHome = Frame(control: _pulse);
        }
    }

    /// <summary>
    /// Looks whether a full-screen layer is open and changes the layout when the answer or the window size changed.
    /// </summary>
    internal void Follow()
    {
        _gateway.RequireThread();
        InventoryScreenFrames? frames = null;
        if (Shows(layer: "InventoryWorkspace") || Shows(layer: "CampWindow"))
        {
            Vector2 size = _root.GetViewportRect().Size;
            frames = new InventoryScreenFrames(width: (int)size.X, height: (int)size.Y, external: false);
        }

        if (frames != _frames)
        {
            _frames = frames;
            Arrange();
        }

        Raise();
    }

    /// <summary>
    /// Puts every control back to its place in the ordinary HUD. The clock of a player without a survivor stays above
    /// the run menu too.
    /// </summary>
    internal void Restore()
    {
        _gateway.RequireThread();
        if (_frames is not null)
        {
            _frames = null;
            Arrange();
        }

        Raise();
    }

    /// <summary>
    /// Fills the bars and the load meter, gives each name and value the width of its text, and lifts a clock plate of
    /// several lines into the window. Call it after the vitals pane wrote the values. It does nothing while the screen
    /// is not covered.
    /// </summary>
    internal void UpdateCover(HudState state)
    {
        _gateway.RequireThread();
        if (_frames is null || _load is null || _clock is null)
        {
            return;
        }

        _clock.Position = new Vector2(x: _clock.Position.X, y: HudState.CoveredClockTop(rowTop: _frames.Clock.Y,
                plateHeight: (int)_clock.Size.Y, screenHeight: _frames.Height));

        _owner.SetText(label: _load.Title, value: _copy.Format(id: "hud.load.short", arguments:
                CampCopyArgument.Label(name: "state", value: HudCopy.Load(code: state.Load, copy: _copy))));
        _owner.SetText(label: _load.Value, value: HudCopy.LoadLimit(state: state, copy: _copy));
        _load.Fill = state.Load is "Overloaded" ? StylePalette.Health : StylePalette.Load;
        Fit(meter: _health, fraction: Share(value: state.Health, maximum: state.MaximumHealth));
        Fit(meter: _stamina, fraction: Share(value: state.Stamina, maximum: state.MaximumStamina));
        Fit(meter: _load, fraction: (float)state.LoadFraction);
    }

    private const float TextHeight = 22;
    private const float TitleGap = 8;
    /// <summary>The top of a bar inside its meter, and its height.</summary>
    private const float BarTop = 26;
    private const float BarHeight = 6;
    /// <summary>How far the damage flash passes the health meter on each side.</summary>
    private const float PulseMargin = 2;

    /// <summary>The parts of the HUD that a full-screen layer replaces or that say nothing while one is open.</summary>
    private static readonly string[] _covered = ["RestState", "CarriedMoney", "CarriedLoad", "LoadModifiers",
        "MovementNotice"];

    private readonly HudRunScene _owner;
    private readonly FoundationCampCopy _copy;
    private readonly MainThreadGateway _gateway;
    private readonly Control _root;
    /// <summary>The places of the current full-screen layer, or null while none is open.</summary>
    private InventoryScreenFrames? _frames;
    private StylePainter? _painter;
    private CoverMeter? _health;
    private CoverMeter? _stamina;
    private CoverMeter? _load;
    private Control? _clock;
    private Rect2 _clockHome;
    private Control? _pulse;
    private Rect2 _pulseHome;
    /// <summary>Whether the run menu was open at the last look.</summary>
    private bool _menu;

    /// <summary>
    /// Looks whether the run menu is open and gives the clock its height. The clock is a child of the HUD, so it gets
    /// the difference to the HUD. It takes no mouse, so the menu below it works as before.
    /// </summary>
    private void Raise()
    {
        _gateway.RequireThread();
        _menu = Shows(layer: "RunMenu");
        int above = PlateLayer - (Covered ? CoverLayer : HudLayer);
        if (_clock is not null && _clock.ZIndex != above)
        {
            _clock.ZIndex = above;
        }
    }

    private bool Shows(string layer)
    {
        _gateway.RequireThread();
        return _root.GetNodeOrNull<Control>(path: layer) is { Visible: true } open && !open.IsQueuedForDeletion();
    }

    /// <summary>
    /// Lays out the HUD for <see cref="_frames"/>. Every property set here has a value for both layouts. Other code
    /// owns the visibility and the text of the root's hint and roster, so those two only become transparent.
    /// </summary>
    private void Arrange()
    {
        _gateway.RequireThread();
        if (_owner.RunPanel is not { } panel || _load is null || _clock is null)
        {
            return;
        }

        panel.ZIndex = Covered ? CoverLayer : HudLayer;
        Arrange(meter: _health, frame: _frames?.Health);
        Arrange(meter: _stamina, frame: _frames?.Stamina);
        Arrange(meter: _load, frame: _frames?.Load);
        _load.Box.Visible = Covered;
        _owner.Place(control: _clock, at: _frames is { } open ? Area(frame: open.Clock) : _clockHome);
        if (_pulse is not null)
        {
            _owner.Place(control: _pulse, at: _frames is { } frames
                    ? Area(frame: frames.Health).Grow(by: PulseMargin) : _pulseHome);
        }

        foreach (string name in _covered)
        {
            panel.GetNode<Control>(path: name).Visible = !Covered;
        }

        _owner.PaneActions.ShowRow(shown: !Covered);
        foreach (string name in (string[])["Hint", "Roster"])
        {
            _root.GetNode<Control>(path: name).Modulate = Covered ? Colors.Transparent : Colors.White;
        }
    }

    /// <summary>
    /// Moves a meter to its place in the top row, or back home without one. In the top row only the old box behind it
    /// becomes transparent, not the texts in it.
    /// </summary>
    private void Arrange(CoverMeter? meter, InventoryModelRect? frame)
    {
        _gateway.RequireThread();
        if (meter is null)
        {
            return;
        }

        bool covered = frame is not null;
        _owner.Place(control: meter.Box, at: frame is { } at ? Area(frame: at) : meter.Home);
        meter.Box.SelfModulate = covered ? Colors.Transparent : Colors.White;
        meter.Title.Visible = covered;
        meter.Bar.Visible = covered;
        meter.Value.TextOverrunBehavior = covered ? TextServer.OverrunBehavior.TrimEllipsis
                : TextServer.OverrunBehavior.NoTrimming;
        _owner.Place(control: meter.Bar, at: new Rect2(x: 0, y: BarTop, width: meter.Box.Size.X, height: BarHeight));
        if (meter.Box.GetNodeOrNull<Control>(path: "Fill") is { } fill)
        {
            fill.Visible = !covered;
        }

        if (!covered)
        {
            _owner.Place(control: meter.Value, at: meter.ValueHome);
        }
    }

    /// <summary>Adds the name and the thin bar to a box that already holds the value.</summary>
    private CoverMeter AddMeter(Control box, string title, Color fill)
    {
        _gateway.RequireThread();
        Label name = _owner.Text(parent: box, name: "Title", at: default);
        name.ThemeTypeVariation = "QuietLabel";
        name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        name.Text = _copy.Text(id: title);
        name.Visible = false;
        var bar = new Control { Name = "Bar", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        box.AddChild(node: bar);
        Label value = box.GetNode<Label>(path: "Value");
        var meter = new CoverMeter
        {
            Box = box,
            Title = name,
            Value = value,
            Bar = bar,
            Home = Frame(control: box),
            ValueHome = Frame(control: value),
            Fill = fill,
        };
        bar.Draw += () => _painter?.Meter(target: bar, rect: new Rect2(position: Vector2.Zero, size: bar.Size),
                fraction: meter.Fraction, fill: meter.Fill);
        return meter;
    }

    /// <summary>
    /// Sets the bar and puts the name at the left and the value at the right end. They share
    /// the room when both do not fit, and what is too long is cut with an ellipsis.
    /// </summary>
    private void Fit(CoverMeter? meter, float fraction)
    {
        _gateway.RequireThread();
        if (meter is null)
        {
            return;
        }

        float room = meter.Box.Size.X - TitleGap;
        ImmutableArray<float> widths = CampWindowChrome.Share(available: room,
                widths: [Need(label: meter.Title), Need(label: meter.Value)]);
        float width = widths[1];
        _owner.Place(control: meter.Title, at: new Rect2(x: 0, y: 0, width: widths[0], height: TextHeight));
        _owner.Place(control: meter.Value, at: new Rect2(x: meter.Box.Size.X - width, y: 0, width: width,
                height: TextHeight));
        meter.Fraction = fraction;
        meter.Bar.QueueRedraw();
    }

    /// <summary>Gets the width of a text on one line, also of one that is cut now.</summary>
    private float Need(Label label)
    {
        _gateway.RequireThread();
        return MathF.Ceiling(x: label.GetThemeFont(name: "font").GetStringSize(text: label.Text,
                fontSize: label.GetThemeFontSize(name: "font_size")).X);
    }

    private Rect2 Frame(Control control)
    {
        _gateway.RequireThread();
        return new Rect2(position: control.Position, size: control.Size);
    }

    private Rect2 Area(InventoryModelRect frame)
    {
        _gateway.RequireThread();
        return new Rect2(x: frame.X, y: frame.Y, width: frame.Width, height: frame.Height);
    }

    private static float Share(decimal value, decimal maximum)
    {
        return maximum > 0 ? (float)Math.Clamp(value: value / maximum, min: 0, max: 1) : 0;
    }

    /// <summary>One meter of the covered HUD and the places its box and its value have in the ordinary HUD.</summary>
    private sealed class CoverMeter
    {
        internal required Control Box { get; init; }
        internal required Label Title { get; init; }
        internal required Label Value { get; init; }
        internal required Control Bar { get; init; }
        internal Rect2 Home { get; init; }
        internal Rect2 ValueHome { get; init; }
        internal Color Fill { get; set; }
        internal float Fraction { get; set; }
    }
}

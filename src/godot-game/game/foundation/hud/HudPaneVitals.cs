using System;
using System.Globalization;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using HudState = KingdomZombies.Foundation.Hud.FoundationHudState;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The vitals group of the run HUD: the health and stamina meters, the rest, money, load and speed lines, the movement
/// notice and the camp clock, built once under the HUD panel and projected from each committed HUD state.
/// </summary>
internal sealed class HudPaneVitals
{
    internal HudPaneVitals(HudRunScene owner, MainThreadGateway gateway)
    {
        _owner = owner;
        _gateway = gateway;
    }

    internal void BuildVitals(Control parent)
    {
        _gateway.RequireThread();
        _health = AddMeter(parent: parent, name: "Health", at: new Rect2(x: 24, y: 24, width: 264, height: 26),
                fill: StylePalette.Health);
        _stamina = AddMeter(parent: parent, name: "Stamina", at: new Rect2(x: 24, y: 56, width: 264, height: 26),
                fill: StylePalette.Stamina);
        _rest = _owner.OpenText(parent: parent, name: "RestState",
                at: new Rect2(x: 304, y: 24, width: 138, height: 26));
        _money = _owner.OpenText(parent: parent, name: "CarriedMoney",
                at: new Rect2(x: 452, y: 24, width: 176, height: 26));
        _load = _owner.OpenText(parent: parent, name: "CarriedLoad",
                at: new Rect2(x: 304, y: 55, width: 324, height: 25));
        _speed = _owner.OpenText(parent: parent, name: "LoadModifiers",
                at: new Rect2(x: 304, y: 81, width: 324, height: 24));
        _movementNotice = _owner.OpenText(parent: parent, name: "MovementNotice",
                at: new Rect2(x: 24, y: 84, width: 274, height: 26));
        _clockBackplate = _owner.Box(parent: parent, name: "ClockBackplate",
                at: new Rect2(x: 636, y: 8, width: 290, height: 24));
        _clockWarning = _owner.Text(parent: _clockBackplate, name: "ClockWarning",
                at: new Rect2(x: 4, y: 0, width: 16, height: 24));
        _clockWarning.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
        _clockWarning.Text = HudState.WarningGlyph;
        _clock = _owner.Text(parent: _clockBackplate, name: "Clock",
                at: new Rect2(x: 24, y: 0, width: 262, height: 24));
        _clock.AddThemeFontSizeOverride(name: "font_size", fontSize: 16);
        _clock.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _clockBackplate.Visible = false;
    }

    internal void UpdateVitals(HudState state, string? note, float pulse)
    {
        _gateway.RequireThread();
        if (_owner.RunPanel is null)
        {
            return;
        }

        _owner.RunPanel.Visible = true;
        UpdateMeter(meter: _health, name: "Health", value: state.Health, maximum: state.MaximumHealth);
        UpdateMeter(meter: _stamina, name: "Stamina", value: state.Stamina, maximum: state.MaximumStamina);
        _owner.SetText(label: _rest, value: state.Rest);
        _owner.SetText(label: _money, value: "Money " + state.Money.ToString(provider: CultureInfo.InvariantCulture));
        _owner.SetText(label: _load, value: "Load " + state.WeightText + " kg · " + state.Load);
        _owner.SetText(label: _speed, value: "Move speed " + HudState.Number(value: state.Speed * 100)
                + "% · Stamina cost " + HudState.Number(value: state.Cost * 100) + "%");
        string movement = note ?? _owner.SprintNotice(state: state);
        _owner.SetText(label: _movementNotice, value: movement);
        _owner.Emphasize(label: _load, active: movement.StartsWith(value: "Too much", comparisonType:
                StringComparison.Ordinal));
        _owner.Emphasize(label: _stamina?.Label, active: movement.StartsWith(value: "Not enough",
                comparisonType: StringComparison.Ordinal));
        if (_owner.RunTint is not null)
        {
            _owner.RunTint.Visible = pulse > 0;
            _owner.RunTint.Modulate = new Color(r: 1, g: 1, b: 1, a: pulse);
        }
    }

    /// <summary>
    /// Shows the clock of the owner, for a spectator too, and gives its plate the height of the wrapped text. Returns
    /// the place of the hint below the plate.
    /// </summary>
    internal Rect2 UpdateClock()
    {
        _gateway.RequireThread();
        if (_clockBackplate is null || _clockWarning is null || _clock is null)
        {
            return HintFrame(top: HudState.ClockPlate(lines: 0).hintTop);
        }

        HudStateClockView? clock = _owner.Clock;
        _clockBackplate.Visible = clock is not null;
        _owner.SetText(label: _clock, value: clock?.Text ?? "");
        _clockWarning.Visible = clock?.Warning == true;
        _owner.Emphasize(label: _clockWarning, active: clock?.Warning == true);
        _owner.Emphasize(label: _clock, active: clock?.Warning == true);
        (int height, int hintTop) = HudState.ClockPlate(lines: _clock.GetLineCount());
        _clockBackplate.Size = new Vector2(x: _clockBackplate.Size.X, y: height);
        _clock.Size = new Vector2(x: _clock.Size.X, y: height);
        return HintFrame(top: hintTop);
    }

    /// <summary>Gets the place of the hint of the scene; the room for its text is always the same.</summary>
    internal static Rect2 HintFrame(int top)
    {
        return new Rect2(x: 636, y: top, width: 290, height: 97);
    }

    /// <summary>
    /// Shows the parts of the HUD that a player with or without a survivor sees. It does so only when the answer
    /// changes, because the cover pane hides some of the same parts while a full screen is open.
    /// </summary>
    internal void ShowParts(bool living)
    {
        _gateway.RequireThread();
        if (_living == living || _owner.RunPanel is not { } panel)
        {
            return;
        }

        _living = living;
        foreach (Control part in panel.GetChildren().OfType<Control>())
        {
            part.Visible = HudState.ShowsPart(living: living, part: part.Name);
        }
    }

    private readonly HudRunScene _owner;
    private readonly MainThreadGateway _gateway;
    /// <summary>The last answer of <see cref="ShowParts"/>. The parts are built as a living player sees them.</summary>
    private bool _living = true;
    private Label? _money;
    private Label? _load;
    private Label? _speed;
    private Label? _rest;
    private Label? _movementNotice;
    private ColorRect? _clockBackplate;
    private Label? _clockWarning;
    private Label? _clock;
    private Meter? _health;
    private Meter? _stamina;

    /// <summary>
    /// Adds a bar with its text on it. The fill has half of the brightness of its colour, because the light text stands
    /// on it.
    /// </summary>
    private Meter AddMeter(Control parent, string name, Rect2 at, Color fill)
    {
        _gateway.RequireThread();
        ColorRect backing = _owner.Box(parent: parent, name: name, at: at);
        var inner = new Rect2(x: 2, y: 2, width: at.Size.X - 4, height: at.Size.Y - 4);
        ColorRect foreground = _owner.Fill(parent: backing, name: "Fill", at: inner,
                color: fill.Darkened(amount: 0.5f));
        Label label = _owner.Text(parent: backing, name: "Value", at: inner);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return new Meter(fill: foreground, label: label, width: inner.Size.X);
    }

    private void UpdateMeter(Meter? meter, string name, decimal value, decimal maximum)
    {
        _gateway.RequireThread();
        if (meter is null || maximum <= 0)
        {
            return;
        }

        meter.Fill.Size = new Vector2(x: meter.Width * (float)(value / maximum), y: meter.Fill.Size.Y);
        string shown = HudState.Number(value: value) + " / " + HudState.Number(value: maximum);
        meter.Label.Text = _owner.PaneCover.Covered ? shown : name + " " + shown;
    }

    private sealed record Meter
    {
        internal Meter(ColorRect fill, Label label, float width)
        {
            Fill = fill;
            Label = label;
            Width = width;
        }

        internal ColorRect Fill { get; }
        internal Label Label { get; }
        internal float Width { get; }
    }
}

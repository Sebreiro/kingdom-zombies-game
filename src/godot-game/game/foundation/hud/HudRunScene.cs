using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using HudState = KingdomZombies.Foundation.Hud.FoundationHudState;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The run HUD scene: builds the HUD panel and the damage tint once under the scene root and projects each
/// committed HUD state through its vitals pane and its action pane. The cover pane changes the layout while a
/// full-screen layer is open.
/// </summary>
internal sealed class HudRunScene : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Hide();
        _panel?.QueueFree();
        _damage?.QueueFree();
        _art?.Dispose();
    }

    internal HudRunScene(Control root, MainThreadGateway gateway, FoundationCampCopy copy, ControlNames names,
            Action open)
    {
        _root = root;
        _gateway = gateway;
        _copy = copy;
        PaneVitals = new HudPaneVitals(owner: this, gateway: gateway, copy: copy);
        PaneActions = new HudPaneActions(owner: this, gateway: gateway, copy: copy, names: names, open: open);
        PaneCover = new HudPaneCover(owner: this, gateway: gateway, copy: copy, root: root);
    }

    internal HudState? Current { get; private set; }

    /// <summary>The camp clock the HUD shows, or null while it is hidden or no phase is scheduled.</summary>
    internal HudStateClockView? Clock { get; private set; }

    internal HudPaneVitals PaneVitals { get; }
    internal HudPaneActions PaneActions { get; }
    internal HudPaneCover PaneCover { get; }
    internal FoundationInventoryArt? RunArt => _art;
    internal Control? RunPanel => _panel;
    internal Control? RunTint => _damage;
    internal string? RunCapture => _capture;

    /// <summary>
    /// Projects the committed HUD state. While a panel captures input, <paramref name="capture"/> names why Open
    /// inventory is disabled (UIC-12); without one the delivered tooltip stays.
    /// </summary>
    internal void Observe(FoundationRunReadback? readback, FoundationCoordinator coordinator, bool browsing,
            long now, bool visible, string? capture = null)
    {
        _gateway.RequireThread();
        _capture = capture;
        HudStateClockView? clock = coordinator.WaitingForHost ? null
                : HudState.ReadClock(world: readback?.World, copy: _copy);
        if (!visible || coordinator.WaitingForHost || coordinator.LocalRunControl is not { generation: > 0 } control)
        {
            Spectate(clock: clock);
            return;
        }

        HudState? next = readback?.Views.TryGetValue(key: "status", value: out FoundationRunView? scope) == true
                ? HudState.Read(view: scope, survivor: control.survivorId, generation: control.generation) : null;
        if (next is null)
        {
            if (Current?.Generation != control.generation)
            {
                Hide();
            }

            return;
        }

        Build();
        _flash.Observe(previous: Current, next: next, now: now);
        Current = next;
        Clock = clock;
        PaneVitals.ShowParts(living: true);
        PaneCover.Follow();
        (string key, HudNoticePart part)? moving = coordinator.VitalsHudFeedback is { } vitals
                && Active(epoch: vitals.epoch, at: vitals.at, state: next, now: now)
                ? HudNotices.For(kind: vitals.kind, status: vitals.status) : null;
        PaneVitals.UpdateVitals(state: next, note: moving, pulse: _flash.Strength(now: now));
        HudPaneHint.Put(hint: _root.GetNode<Label>(path: "Hint"), at: PaneVitals.UpdateClock(), gateway: _gateway);
        PaneCover.UpdateCover(state: next);
        (long epoch, long at, string kind, string status, string? hand)? action = coordinator.ActionHudFeedback
                is { } refused && Active(epoch: refused.epoch, at: refused.at, state: next, now: now) ? refused : null;
        (string key, HudNoticePart part)? told = action is { } blocked
                ? _notice.Read(fight: next.Fight, refused: (blocked.at, blocked.kind, blocked.status,
                        blocked.hand)) : null;
        PaneActions.UpdateActions(state: next, note: told is { } notice ? _copy.Text(id: notice.key) : null,
                refused: next.RefusedTiles(part: told?.part ?? HudNoticePart.None, hand: action?.hand),
                browsing: browsing);
    }

    internal void Hide()
    {
        _gateway.RequireThread();
        Current = null;
        Clock = null;
        _flash.Clear();
        _sprintUntil = 0;
        _previousSprint = "";
        PaneCover.Restore();
        PaneVitals.ShowParts(living: true);
        if (_panel is not null)
        {
            _panel.Visible = false;
        }
        if (_damage is not null)
        {
            _damage.Visible = false;
        }
    }

    /// <summary>
    /// Builds the HUD if it is not there yet. It stays hidden, so a part that also shows without the HUD can call it.
    /// </summary>
    internal void Build()
    {
        _gateway.RequireThread();
        if (_panel is not null)
        {
            return;
        }

        _art = new FoundationInventoryArt(gateway: _gateway);
        _panel = new Control
        {
            Name = "RunHud",
            Theme = _art.Theme,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ZIndex = HudPaneCover.HudLayer,
            Visible = false
        };
        _root.AddChild(node: _panel);
        _panel.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        PaneVitals.BuildVitals(parent: _panel);
        PaneActions.BuildActions(parent: _panel);
        BuildDamage();
        PaneCover.BuildCover(panel: _panel, theme: _art.Theme);
        DressHint(theme: _art.Theme);
        DressRoster(theme: _art.Theme);
    }

    /// <summary>Gets the notice about a sprint that is refused, for two seconds after the refusal begins.</summary>
    internal (string key, HudNoticePart part)? SprintNotice(HudState state)
    {
        if (!StringComparer.Ordinal.Equals(x: _previousSprint, y: state.SprintBlock))
        {
            _previousSprint = state.SprintBlock;
            _sprintUntil = state.RunTime + 2000;
        }

        return state.RunTime < _sprintUntil ? HudNotices.For(kind: "sprint", status: state.SprintBlock) : null;
    }

    /// <summary>Gives a text the warning colour, or takes it away again.</summary>
    internal void Emphasize(Label? label, bool active)
    {
        _gateway.RequireThread();
        const string FontColor = "font_color";
        if (label is null || label.HasThemeColorOverride(name: FontColor) == active)
        {
            return;
        }

        if (active)
        {
            label.AddThemeColorOverride(name: FontColor, color: StylePalette.WarningTint);
        }
        else
        {
            label.RemoveThemeColorOverride(name: FontColor);
        }
    }

    internal Label Text(Control parent, string name, Rect2 at)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center
        };
        parent.AddChild(node: label);
        Place(control: label, at: at);
        return label;
    }

    /// <summary>A text without a box: a dark outline keeps it readable over bright leaves and a bright sky.</summary>
    internal Label OpenText(Control parent, string name, Rect2 at)
    {
        _gateway.RequireThread();
        Label label = Text(parent: parent, name: name, at: at);
        label.AddThemeColorOverride(name: "font_outline_color", color: StylePalette.EmptySlot);
        label.AddThemeConstantOverride(name: "outline_size", constant: 5);
        return label;
    }

    internal void SetText(Label? label, string value)
    {
        _gateway.RequireThread();
        if (label is not null)
        {
            label.Text = value;
        }
    }

    internal ColorRect Fill(Control parent, string name, Rect2 at, Color color)
    {
        _gateway.RequireThread();
        var panel = new ColorRect { Name = name, Color = color, MouseFilter = Control.MouseFilterEnum.Ignore };
        Place(control: panel, at: at);
        parent.AddChild(node: panel);
        return panel;
    }

    /// <summary>A dark box of the HUD. It draws its outline itself, so it needs no other control.</summary>
    internal ColorRect Box(Control parent, string name, Rect2 at)
    {
        _gateway.RequireThread();
        ColorRect box = Fill(parent: parent, name: name, at: at, color: _boxFill);
        box.Draw += () => Outline(target: box, rect: new Rect2(position: Vector2.Zero, size: box.Size));
        return box;
    }

    internal void Place(Control control, Rect2 at)
    {
        _gateway.RequireThread();
        control.Position = at.Position;
        control.Size = at.Size;
    }

    private static readonly Color _boxFill = StylePalette.Panel with { A = 0.92f };

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private readonly HudNotice _notice = new();
    private readonly HudDamageFlash _flash = new();
    private FoundationInventoryArt? _art;
    private Control? _panel;
    private Control? _damage;
    private string? _capture;
    private long _sprintUntil;
    private string _previousSprint = "";

    /// <summary>
    /// Shows a player without a survivor the clock and nothing else, or hides the HUD without one. The player can die
    /// with the inventory open, so the layout under a full screen ends first.
    /// </summary>
    private void Spectate(HudStateClockView? clock)
    {
        _gateway.RequireThread();
        if (clock is null)
        {
            Hide();
            return;
        }

        PaneCover.Restore();
        Build();
        Current = null;
        Clock = clock;
        _flash.Clear();
        _sprintUntil = 0;
        _previousSprint = "";
        PaneVitals.ShowParts(living: false);
        HudPaneHint.Put(hint: _root.GetNode<Label>(path: "Hint"), at: PaneVitals.UpdateClock(), gateway: _gateway);
        if (_panel is not null)
        {
            _panel.Visible = true;
        }

        if (_damage is not null)
        {
            _damage.Visible = false;
        }
    }

    /// <summary>
    /// Gives the hint of the scene the box and the layer of the HUD. The room for its text stays as it was.
    /// </summary>
    private void DressHint(Theme theme)
    {
        _gateway.RequireThread();
        Label hint = _root.GetNode<Label>(path: "Hint");
        hint.Theme = theme;
        hint.ZIndex = HudPaneCover.HudLayer;
        var box = new StyleBoxFlat
        {
            BgColor = _boxFill,
            BorderColor = StylePalette.PanelLine,
            AntiAliasing = false,
            ContentMarginLeft = 8,
            ContentMarginRight = 8,
            ContentMarginTop = 3,
            ContentMarginBottom = 3
        };
        box.SetBorderWidthAll(width: 1);
        hint.AddThemeStyleboxOverride(name: "normal", stylebox: box);
        hint.AddThemeColorOverride(name: "font_color", color: StylePalette.Text);
        Place(control: hint, at: HudPaneVitals.HintFrame(top: HudState.ClockPlate(lines: 1).hintTop));
    }

    /// <summary>
    /// Gives the player list of the scene the layer and the box of the HUD, drawn around the rows that are shown.
    /// </summary>
    private void DressRoster(Theme theme)
    {
        _gateway.RequireThread();
        VBoxContainer roster = _root.GetNode<VBoxContainer>(path: "Roster");
        roster.Theme = theme;
        roster.ZIndex = HudPaneCover.HudLayer;
        roster.Draw += () => BackRoster(roster: roster);
        roster.SortChildren += roster.QueueRedraw;
    }

    private void BackRoster(VBoxContainer roster)
    {
        _gateway.RequireThread();
        Rect2 rows = new Rect2(position: Vector2.Zero, size: roster.GetCombinedMinimumSize())
                .GrowIndividual(left: ViewPlaces.RosterAcross, top: ViewPlaces.RosterDown,
                        right: ViewPlaces.RosterAcross, bottom: ViewPlaces.RosterDown);
        roster.DrawRect(rect: rows, color: _boxFill);
        Outline(target: roster, rect: rows);
    }

    private void Outline(CanvasItem target, Rect2 rect)
    {
        _gateway.RequireThread();
        target.DrawRect(rect: rect.Grow(by: -0.5f), color: StylePalette.PanelLine, filled: false, width: 1);
    }

    private void BuildDamage()
    {
        _gateway.RequireThread();
        _damage = new Control
        {
            Name = "DamageTint",
            ZIndex = 58,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false
        };
        _root.AddChild(node: _damage);
        _damage.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        var tint = new Color(r: 0.76f, g: 0.13f, b: 0.11f, a: 0.31f);
        Vector2 size = _root.GetViewportRect().Size;
        Fill(parent: _damage, name: "Top", at: new Rect2(x: 0, y: 0, width: size.X, height: 14), color: tint);
        Fill(parent: _damage, name: "Bottom",
                at: new Rect2(x: 0, y: size.Y - 14, width: size.X, height: 14), color: tint);
        Fill(parent: _damage, name: "Left", at: new Rect2(x: 0, y: 14, width: 14, height: size.Y - 28), color: tint);
        Fill(parent: _damage, name: "Right",
                at: new Rect2(x: size.X - 14, y: 14, width: 14, height: size.Y - 28), color: tint);
        foreach ((string edge, Control.LayoutPreset side) in new[] { ("Top", Control.LayoutPreset.TopWide),
            ("Bottom", Control.LayoutPreset.BottomWide), ("Left", Control.LayoutPreset.LeftWide),
            ("Right", Control.LayoutPreset.RightWide) })
        {
            _damage.GetNode<Control>(path: edge).SetAnchorsPreset(preset: side);
        }

        Fill(parent: _damage, name: "HealthPulse", at: new Rect2(x: 22, y: 22, width: 268, height: 30),
                color: new Color(r: 1, g: 0.56f, b: 0.51f, a: 0.18f));
    }

    /// <summary>Is true while a notice of this survivor shows: for two seconds after the answer of the host.</summary>
    private static bool Active(long epoch, long at, HudState state, long now)
    {
        return epoch == state.Generation && now - at < 2000;
    }
}

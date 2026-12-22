using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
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

    internal HudRunScene(Control root, MainThreadGateway gateway, FoundationCampCopy copy, Action open)
    {
        _root = root;
        _gateway = gateway;
        _copy = copy;
        PaneVitals = new HudPaneVitals(owner: this, gateway: gateway);
        PaneActions = new HudPaneActions(owner: this, gateway: gateway, open: open);
        PaneCover = new HudPaneCover(owner: this, gateway: gateway, root: root);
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
        if (!visible || coordinator.WaitingForHost || coordinator.LocalRunControl is not { generation: > 0 } control)
        {
            Hide();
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
        if (HudState.ShowsDamage(previous: Current, next: next))
        {
            _pulseUntil = now + 250;
        }

        Current = next;
        Clock = HudState.ReadClock(world: readback?.World, copy: _copy);
        PaneCover.Follow();
        PaneVitals.UpdateVitals(state: next,
                note: ActiveNotice(receipt: coordinator.VitalsHudFeedback, state: next, now: now),
                pulse: Math.Clamp(value: (float)(_pulseUntil - now) / 250, min: 0, max: 1));
        PaneCover.UpdateCover(state: next);
        PaneActions.UpdateActions(state: next,
                note: ActiveNotice(receipt: coordinator.ActionHudFeedback, state: next, now: now),
                browsing: browsing);
    }

    internal void Hide()
    {
        _gateway.RequireThread();
        Current = null;
        Clock = null;
        _pulseUntil = 0;
        _sprintUntil = 0;
        _previousSprint = "";
        PaneCover.Restore();
        if (_panel is not null)
        {
            _panel.Visible = false;
        }
        if (_damage is not null)
        {
            _damage.Visible = false;
        }
    }

    internal string SprintNotice(HudState state)
    {
        if (!StringComparer.Ordinal.Equals(x: _previousSprint, y: state.SprintBlock))
        {
            _previousSprint = state.SprintBlock;
            _sprintUntil = state.RunTime + 2000;
        }

        return state.RunTime < _sprintUntil
                ? HudState.BlockedNotice(kind: "sprint", status: state.SprintBlock) ?? "" : "";
    }

    internal void Emphasize(Label? label, bool active)
    {
        _gateway.RequireThread();
        if (label is not null)
        {
            label.Modulate = active ? new Color(r: 1, g: 0.70f, b: 0.62f) : Colors.White;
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

    internal void Place(Control control, Rect2 at)
    {
        _gateway.RequireThread();
        control.Position = at.Position;
        control.Size = at.Size;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private FoundationInventoryArt? _art;
    private Control? _panel;
    private Control? _damage;
    private string? _capture;
    private long _pulseUntil;
    private long _sprintUntil;
    private string _previousSprint = "";

    private void Build()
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
            ZIndex = HudPaneCover.HudLayer
        };
        _root.AddChild(node: _panel);
        _panel.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        PaneVitals.BuildVitals(parent: _panel);
        PaneActions.BuildActions(parent: _panel);
        BuildDamage();
        PaneCover.BuildCover(panel: _panel, theme: _art.Theme);
        Label hint = _root.GetNode<Label>(path: "Hint");
        hint.Theme = _art.Theme;
        hint.AddThemeStyleboxOverride(name: "normal", stylebox: new StyleBoxFlat
        {
            BgColor = new Color(r: 0.094f, g: 0.145f, b: 0.169f),
            ContentMarginLeft = 4,
            ContentMarginRight = 4,
            ContentMarginTop = 3,
            ContentMarginBottom = 3
        });
        Place(control: hint, at: new Rect2(x: 636, y: 36, width: 290, height: 97));
        Control roster = _root.GetNode<Control>(path: "Roster");
        roster.Position = new Vector2(x: 936, y: 4);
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
        Fill(parent: _damage, name: "HealthPulse", at: new Rect2(x: 22, y: 22, width: 268, height: 30),
                color: new Color(r: 1, g: 0.56f, b: 0.51f, a: 0.18f));
    }

    private static string? ActiveNotice((long epoch, long at, string kind, string text)? receipt, HudState state,
            long now)
    {
        return receipt is { } current && current.epoch == state.Generation && now - current.at < 2000
                ? current.text : null;
    }
}

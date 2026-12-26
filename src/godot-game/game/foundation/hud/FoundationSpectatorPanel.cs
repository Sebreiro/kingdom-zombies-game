using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Hud;

/// <summary>Renders deliberate spectator actions without providing gameplay or free-camera input.</summary>
internal sealed class FoundationSpectatorPanel : IDisposable
{
    public void Dispose()
    {
        _gateway.RequireThread();
        Reset();
        _card?.QueueFree();
        _transfer?.QueueFree();
        _art?.Dispose();
    }

    internal FoundationSpectatorPanel(Control root, MainThreadGateway gateway, Func<FoundationCoordinator?> authority)
    {
        _root = root;
        _gateway = gateway;
        _authority = authority;
        _cover = new SpectatorCardCover(root: root, gateway: gateway);
    }

    internal FoundationSpectator State { get; } = new();

    /// <summary>
    /// Gets or sets whether a screen lies over the card. A covered card hides, keeps its state and comes back with
    /// the same control focused.
    /// </summary>
    internal bool Covered { get; set; }

    /// <summary>
    /// Gets whether the shown card or one of its buttons has the focus. Then the card gets the keys of a menu. The card
    /// itself has the focus after a death without a teammate, so an early Enter or Space starts nothing.
    /// </summary>
    internal bool Focused
    {
        get
        {
            _gateway.RequireThread();
            return _card is { } card && card.IsVisibleInTree() && _root.GetViewport().GuiGetFocusOwner() is { } focus
                    && SpectatorCardCover.Holds(card: card, focus: focus);
        }
    }

    internal void Observe(Node2D world, FoundationRunReadback? readback, FoundationCoordinator coordinator, long now)
    {
        _gateway.RequireThread();
        double span = _root.GetViewportRect().Size.X;
        State.Observe(readback: coordinator.WaitingForHost ? null : readback, binding: coordinator.BindingId,
                now: now, center: WorldCamera.At(worldOffsetX: world.Position.X, viewportWidth: span),
                span: span / WorldCamera.Zoom);
        if (State.Visible || State.TransferNotice.Length > 0)
        {
            Build();
        }

        Draw();
    }

    internal void Remember(Node2D world)
    {
        _gateway.RequireThread();
        double span = _root.GetViewportRect().Size.X;
        State.RememberVisible(center: WorldCamera.At(worldOffsetX: world.Position.X,
                viewportWidth: span), span: span / WorldCamera.Zoom);
    }

    internal void Reset()
    {
        _gateway.RequireThread();
        State.Clear();
        Draw();
    }

    /// <summary>Living teammates a spectator can follow: up to four players, one of them spectating.</summary>
    private const int MaximumTeammates = 3;
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _authority;
    private readonly SpectatorCardCover _cover;
    private FoundationInventoryArt? _art;
    private Panel? _card;
    private Button? _respawn;
    private Button? _previous;
    private Button? _next;
    private Label? _status;
    private Label? _following;
    private VBoxContainer? _choices;
    private Label? _transfer;
    private ImmutableArray<SpectatorTeammate> _displayed = [];
    private float _choiceHeight = 36;

    private void Build()
    {
        _gateway.RequireThread();
        if (_card is not null)
        {
            return;
        }

        _art = new FoundationInventoryArt(gateway: _gateway);
        var decor = new StyleDecor(painter: new StylePainter(gateway: _gateway, theme: _art.Theme), gateway: _gateway);
        _card = new Panel
        {
            Name = "SpectatorCard",
            Theme = _art.Theme,
            ZIndex = 24,
            MouseFilter = Control.MouseFilterEnum.Stop,
            Visible = false
        };
        _card.AddThemeStyleboxOverride(name: "panel", stylebox: new StyleBoxEmpty());
        _card.Size = new Vector2(x: 400, y: 304);
        _root.AddChild(node: _card);
        Back(decor: decor, control: _card);
        Label heading = Text(parent: _card, name: "Heading", at: new Rect2(x: 14, y: 8, width: 370, height: 40));
        heading.Text = "Spectating";
        heading.ThemeTypeVariation = "Heading";
        heading.AddThemeFontSizeOverride(name: "font_size", fontSize: 32);
        _respawn = AddButton(parent: _card, name: "Respawn", text: "Respawn", action: Request,
                at: new Rect2(x: 14, y: 54, width: 176, height: 46));
        _cover.Lead(card: _card, first: _respawn);
        _status = Text(parent: _card, name: "RespawnStatus", at: new Rect2(x: 204, y: 54, width: 180, height: 46));
        _previous = AddButton(parent: _card, name: "PreviousTeammate", text: "Previous teammate",
                action: () => Cycle(previous: true), at: new Rect2(x: 14, y: 108, width: 176, height: 36));
        _next = AddButton(parent: _card, name: "NextTeammate", text: "Next teammate",
                action: () => Cycle(previous: false), at: new Rect2(x: 204, y: 108, width: 180, height: 36));
        _following = Text(parent: _card, name: "FollowStatus",
                at: new Rect2(x: 14, y: 147, width: 370, height: 58));
        _choices = new VBoxContainer
        {
            Name = "Teammates",
            Position = new Vector2(x: 14, y: 205),
            Size = new Vector2(x: 370, y: 92),
            MouseFilter = Control.MouseFilterEnum.Pass
        };
        _card.AddChild(node: _choices);
        _transfer = Text(parent: _root, name: "ControlTransferred",
                at: new Rect2(x: 424, y: 141, width: 432, height: 42));
        _transfer.Theme = _art.Theme;
        _transfer.ZIndex = 53;
        _transfer.HorizontalAlignment = HorizontalAlignment.Center;
        _transfer.AddThemeStyleboxOverride(name: "normal", stylebox: new StyleBoxEmpty());
        Back(decor: decor, control: _transfer);
        Arrange(card: _card, heading: heading, status: _status, previous: _previous, next: _next,
                following: _following, choices: _choices);
    }

    /// <summary>
    /// Godot draws a button at least at its themed minimum size, so the follow row is laid out from the buttons' real
    /// widths and heights (Run 3: a 176 px Previous teammate grew to 235 px under Next teammate). The card widens to
    /// fit both buttons side by side, and the follow text and the teammate list start under the row. The list holds
    /// up to three teammates: each row is as tall as the follow row, so the third row stays inside the card and the
    /// screen (36 px, unless the theme makes a button taller), apart by the list's own separation. The card keeps its
    /// 24 px bottom margin, also when the height of the window changes.
    /// </summary>
    private void Arrange(Panel card, Label heading, Label status, Button previous, Button next, Label following,
            VBoxContainer choices)
    {
        _gateway.RequireThread();
        const float Top = 108;
        const float FollowHeight = 58;
        Vector2 back = previous.GetCombinedMinimumSize();
        Vector2 forward = next.GetCombinedMinimumSize();
        float row = Math.Max(val1: 36, val2: Math.Max(val1: back.Y, val2: forward.Y));
        _choiceHeight = row;
        float choicesHeight = MaximumTeammates * row
                + (MaximumTeammates - 1) * choices.GetThemeConstant(name: "separation");
        Place(control: previous, at: new Rect2(x: 14, y: Top, width: Math.Max(val1: 176, val2: back.X), height: row));
        Place(control: next, at: new Rect2(x: previous.Position.X + previous.Size.X + 8, y: Top,
                width: Math.Max(val1: 180, val2: forward.X), height: row));
        float width = Math.Max(val1: 400, val2: next.Position.X + next.Size.X + 16);
        float followTop = Top + row + 4;
        float height = followTop + FollowHeight + choicesHeight + 8;
        card.Size = new Vector2(x: width, y: height);
        heading.Size = new Vector2(x: width - 30, y: heading.Size.Y);
        status.Size = new Vector2(x: width - 220, y: status.Size.Y);
        Place(control: following, at: new Rect2(x: 14, y: followTop, width: width - 30, height: FollowHeight));
        Place(control: choices, at: new Rect2(x: 14, y: followTop + FollowHeight, width: width - 30,
                height: choicesHeight));
    }

    private void Draw()
    {
        _gateway.RequireThread();
        if (_card is null || _respawn is null || _previous is null || _next is null || _status is null
                || _following is null || _transfer is null)
        {
            return;
        }

        PlaceCard(card: _card);
        (bool entering, bool returned) = _cover.Reveal(card: _card, spectating: State.Visible, covered: Covered);
        _respawn.Disabled = !State.CanRespawn;
        _respawn.ThemeTypeVariation = State.CanRespawn ? "AccentButton" : "";
        _status.Text = State.Status;
        _previous.Disabled = State.Teammates.IsEmpty;
        _next.Disabled = State.Teammates.IsEmpty;
        _following.Text = FollowingText();
        PlaceTransfer(notice: _transfer);
        _transfer.Text = State.TransferNotice;
        _transfer.Visible = State.TransferNotice.Length > 0;
        bool focused = Focused;
        DrawChoices();
        if (SpectatorFocus.Chooses(entering: entering, returned: returned || focused,
                held: _root.GetViewport().GuiGetFocusOwner() is not null))
        {
            Control first = State.CanRespawn ? _respawn : State.Teammates.IsEmpty ? _card : _next;
            first.GrabFocus();
        }
    }

    /// <summary>Puts the card to its place in the present view.</summary>
    private void PlaceCard(Panel card)
    {
        _gateway.RequireThread();
        Vector2 view = _root.GetViewportRect().Size;
        InventoryModelRect at = ViewPlaces.Spectator(card: ((int)card.Size.X, (int)Math.Ceiling(a: card.Size.Y)),
                view: ((int)view.X, (int)view.Y));
        card.Position = new Vector2(x: at.X, y: at.Y);
    }

    /// <summary>Lays the transfer message under the hint, whose box can grow with its text.</summary>
    private void PlaceTransfer(Label notice)
    {
        _gateway.RequireThread();
        const float Gap = 8;
        notice.Position = new Vector2(x: notice.Position.X,
                y: _root.GetNode<Label>(path: "Hint").GetRect().End.Y + Gap);
    }

    private string FollowingText()
    {
        const string Empty = "No living teammates to follow";
        if (State.FollowNotice.Length > 0)
        {
            return State.Teammates.IsEmpty ? State.FollowNotice + "\n" + Empty : State.FollowNotice;
        }

        return State.Teammates.IsEmpty ? Empty : State.Followed is { } followed
                ? "Following " + NameOf(player: followed) : "Choose a living teammate";
    }

    private void DrawChoices()
    {
        _gateway.RequireThread();
        if (_choices is null)
        {
            return;
        }

        if (!_displayed.SequenceEqual(second: State.Teammates))
        {
            foreach (Node obsolete in _choices.GetChildren())
            {
                _choices.RemoveChild(node: obsolete);
                obsolete.QueueFree();
            }

            _displayed = State.Teammates;
            foreach (SpectatorTeammate player in _displayed)
            {
                var row = new Button
                {
                    Name = "Teammate_" + player.Slot.ToString(
                            provider: CultureInfo.InvariantCulture),
                    Text = NameOf(player: player),
                    TooltipText = NameOf(player: player),
                    CustomMinimumSize = new Vector2(x: 0, y: _choiceHeight),
                    TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
                };
                row.Pressed += () => Follow(player: player);
                _choices.AddChild(node: row);
            }
        }

        for (int index = 0; index < _displayed.Length; index++)
        {
            if (_choices.GetChild(idx: index) is Button row)
            {
                row.ThemeTypeVariation = State.Followed?.Same(other: _displayed[index]) == true ? "CurrentButton" : "";
            }
        }
    }

    private void Request()
    {
        _gateway.RequireThread();
        if (State.CanRespawn && _authority()?.SubmitRunAction(kind: "respawn",
                request: JsonSerializer.SerializeToElement(value: new object())) is { } result)
        {
            _ = State.BeginRequest(epoch: State.DeathEpoch, sequence: result.sequence);
            Draw();
        }
    }

    private void Cycle(bool previous)
    {
        _ = State.Cycle(previous: previous);
        Draw();
    }

    private void Follow(SpectatorTeammate player)
    {
        _ = State.Follow(choice: player);
        Draw();
    }

    private Button AddButton(Control parent, string name, string text, Action action, Rect2 at)
    {
        _gateway.RequireThread();
        var button = new Button { Name = name, Text = text, TooltipText = text };
        Place(control: button, at: at);
        parent.AddChild(node: button);
        button.Pressed += action;
        return button;
    }

    private Label Text(Control parent, string name, Rect2 at)
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            VerticalAlignment = VerticalAlignment.Center
        };
        Place(control: label, at: at);
        parent.AddChild(node: label);
        return label;
    }

    /// <summary>Lays steel behind a control and its texts. It follows the size of the control.</summary>
    private void Back(StyleDecor decor, Control control)
    {
        _gateway.RequireThread();
        Control steel = decor.AddSteel(parent: control, name: "Steel", rect: new Rect2(position: Vector2.Zero,
                size: control.Size), blood: false);
        steel.ShowBehindParent = true;
        steel.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
    }

    private void Place(Control control, Rect2 at)
    {
        _gateway.RequireThread();
        control.Position = at.Position;
        control.Size = at.Size;
    }

    private static string NameOf(SpectatorTeammate player)
    {
        return "P" + player.Slot.ToString(provider: CultureInfo.InvariantCulture) + " · " + player.Label;
    }
}

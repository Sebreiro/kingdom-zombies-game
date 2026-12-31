using System;
using System.Globalization;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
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

    internal FoundationSpectatorPanel(Control root, MainThreadGateway gateway, FoundationCampCopy copy,
            Func<FoundationCoordinator?> authority)
    {
        State = new FoundationSpectator(copy: copy);
        _root = root;
        _gateway = gateway;
        _authority = authority;
        _cover = new SpectatorCardCover(root: root, gateway: gateway);
        _waiting = new SpectatorWaitingCard(copy: copy, gateway: gateway);
    }

    internal FoundationSpectator State { get; }

    /// <summary>
    /// Gets or sets whether a screen lies over the card. A covered card hides, keeps its state and comes back with
    /// the same control focused.
    /// </summary>
    internal bool Covered { get; set; }

    /// <summary>Gets or sets whether the hint of the scene gave its place to a surface below it.</summary>
    internal bool HintGone { get; set; }

    /// <summary>
    /// Gets whether the card gets the keys of a menu: it shows, and no control outside it has the focus. When nobody
    /// has the focus, a key can come before the card takes it with the next frame.
    /// </summary>
    internal bool Focused
    {
        get
        {
            _gateway.RequireThread();
            return _card is { } card && card.IsVisibleInTree()
                    && (_root.GetViewport().GuiGetFocusOwner() is not { } focus
                            || SpectatorCardCover.Holds(card: card, focus: focus));
        }
    }

    /// <summary>
    /// Shows the state of this frame. The view keeps its place while the host is silent, so the place is read back as
    /// <see cref="WorldCamera.Offset"/> writes it, which does not know how wide the view is. What the player has seen
    /// lies around the real middle of the screen, see <see cref="Remember"/>.
    /// </summary>
    internal void Observe(Node2D world, FoundationRunReadback? readback, FoundationCoordinator coordinator, long now)
    {
        _gateway.RequireThread();
        double width = _root.GetViewportRect().Size.X;
        double center = WorldCamera.At(worldOffsetX: world.Position.X);
        State.Aside = WorldCamera.At(worldOffsetX: world.Position.X, viewportWidth: width) - center;
        State.Observe(readback: coordinator.WaitingForHost ? null : readback, binding: coordinator.BindingId,
                now: now, center: center, span: width / WorldCamera.Zoom, entry: coordinator.Entry);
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

    /// <summary>The room beside the message about the control.</summary>
    private const int MessageMargin = 12;

    /// <summary>Living teammates a spectator can follow: up to four players, one of them spectating.</summary>
    private const int MaximumTeammates = 3;
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _authority;
    private readonly SpectatorCardCover _cover;
    private readonly SpectatorWaitingCard _waiting;
    private FoundationInventoryArt? _art;
    private Panel? _card;
    private Button? _respawn;
    private Button? _previous;
    private Button? _next;
    private Label? _status;
    private Label? _following;
    private SpectatorRows? _choices;
    private Label? _transfer;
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
        heading.Text = State.Copy.Text(id: "spectator.title");
        heading.ThemeTypeVariation = "Heading";
        heading.AddThemeFontSizeOverride(name: "font_size", fontSize: 32);
        _respawn = AddButton(parent: _card, name: "Respawn", text: State.Copy.Text(id: "spectator.respawn"),
                action: Request, at: new Rect2(x: 14, y: 54, width: 176, height: 46));
        _cover.Lead(card: _card, first: _respawn);
        _status = Text(parent: _card, name: "RespawnStatus", at: new Rect2(x: 204, y: 54, width: 180, height: 46));
        _previous = AddButton(parent: _card, name: "PreviousTeammate", text: State.Copy.Text(id: "spectator.previous"),
                action: () => Cycle(previous: true), at: new Rect2(x: 14, y: 108, width: 176, height: 36));
        _next = AddButton(parent: _card, name: "NextTeammate", text: State.Copy.Text(id: "spectator.next"),
                action: () => Cycle(previous: false), at: new Rect2(x: 204, y: 108, width: 180, height: 36));
        _following = Text(parent: _card, name: "FollowStatus",
                at: new Rect2(x: 14, y: 147, width: 370, height: 58));
        var choices = new VBoxContainer
        {
            Name = "Teammates",
            Position = new Vector2(x: 14, y: 205),
            Size = new Vector2(x: 370, y: 92),
            MouseFilter = Control.MouseFilterEnum.Pass
        };
        _card.AddChild(node: choices);
        _transfer = Text(parent: _root, name: "ControlTransferred",
                at: new Rect2(x: 424, y: 141, width: 432, height: 42));
        _transfer.Theme = _art.Theme;
        _transfer.ZIndex = 53;
        _transfer.HorizontalAlignment = HorizontalAlignment.Center;
        _transfer.AddThemeStyleboxOverride(name: "normal", stylebox: new StyleBoxEmpty
        {
            ContentMarginLeft = MessageMargin,
            ContentMarginRight = MessageMargin,
        });
        Back(decor: decor, control: _transfer);
        Arrange(card: _card, heading: heading, respawn: _respawn, status: _status, previous: _previous, next: _next,
                following: _following, choices: choices);
        _waiting.Attach(card: _card, replaced: [_respawn, _status], below: [_previous, _next, _following, choices]);
        _choices = new SpectatorRows(list: choices, gateway: _gateway, build: BuildRow);
    }

    /// <summary>
    /// Godot draws a button at least at its themed minimum size, so the follow row is laid out from the buttons' real
    /// widths and heights (Run 3: a 176 px Previous teammate grew to 235 px under Next teammate). The card widens to
    /// fit both buttons side by side, and Respawn with its state beside it. The follow text and the teammate list
    /// start under the row. The list holds up to three teammates: each row is as tall as the follow row, so the third
    /// row stays inside the card and the screen (36 px, unless the theme makes a button taller), apart by the list's
    /// own separation. The card keeps its 24 px bottom margin, also when the height of the window changes.
    /// </summary>
    private void Arrange(Panel card, Label heading, Button respawn, Label status, Button previous,
            Button next, Label following, VBoxContainer choices)
    {
        _gateway.RequireThread();
        const float Top = 108;
        const float FollowHeight = 58;
        float again = Math.Max(val1: 176, val2: respawn.GetCombinedMinimumSize().X);
        Vector2 back = previous.GetCombinedMinimumSize();
        Vector2 forward = next.GetCombinedMinimumSize();
        float row = Math.Max(val1: 36, val2: Math.Max(val1: back.Y, val2: forward.Y));
        _choiceHeight = row;
        float choicesHeight = MaximumTeammates * row
                + (MaximumTeammates - 1) * choices.GetThemeConstant(name: "separation");
        Place(control: previous, at: new Rect2(x: 14, y: Top, width: Math.Max(val1: 176, val2: back.X), height: row));
        Place(control: next, at: new Rect2(x: previous.Position.X + previous.Size.X + 8, y: Top,
                width: Math.Max(val1: 180, val2: forward.X), height: row));
        Place(control: respawn, at: new Rect2(x: 14, y: 54, width: again, height: 46));
        float width = Math.Max(val1: 400, val2: Math.Max(val1: next.Position.X + next.Size.X + 16, val2: again + 224));
        float followTop = Top + row + 4;
        float height = followTop + FollowHeight + choicesHeight + 8;
        card.Size = new Vector2(x: width, y: height);
        heading.Size = new Vector2(x: width - 30, y: 0);
        heading.UpdateMinimumSize();
        heading.Size = new Vector2(x: width - 30, y: 40);
        Place(control: status, at: new Rect2(x: again + 28, y: 54, width: width - again - 44, height: 46));
        Place(control: following, at: new Rect2(x: 14, y: followTop, width: width - 30, height: FollowHeight));
        Place(control: choices, at: new Rect2(x: 14, y: followTop + FollowHeight, width: width - 30,
                height: choicesHeight));
    }

    /// <summary>
    /// Draws the card and gives it the focus when nobody has it. The control from before a cover comes first, then
    /// <see cref="FoundationSpectator.FirstChoice"/>. While the player waits for its first survivor, Respawn is away
    /// and the first arrow key goes to Previous teammate.
    /// </summary>
    private void Draw()
    {
        _gateway.RequireThread();
        if (_card is null || _respawn is null || _previous is null || _next is null || _status is null
                || _following is null || _choices is null || _transfer is null)
        {
            return;
        }

        if (_waiting.Show(waiting: State.Waiting))
        {
            _cover.Lead(card: _card, first: State.Waiting ? _previous : _respawn);
        }

        PlaceCard(card: _card);
        _cover.Reveal(card: _card, spectating: State.Visible, covered: Covered);
        _respawn.Disabled = !State.CanRespawn;
        _respawn.ThemeTypeVariation = State.CanRespawn ? "AccentButton" : "";
        _status.Text = State.Status;
        _previous.Disabled = State.Teammates.IsEmpty;
        _next.Disabled = State.Teammates.IsEmpty;
        _following.Text = FollowingText();
        _transfer.Text = State.TransferNotice;
        PlaceTransfer(notice: _transfer);
        _transfer.Visible = State.TransferNotice.Length > 0;
        _choices.Show(teammates: State.Teammates, followed: State.Followed);
        if (SpectatorFocus.Takes(shown: _card.Visible, held: _root.GetViewport().GuiGetFocusOwner() is not null))
        {
            Control first = State.FirstChoice switch
            {
                SpectatorChoice.Previous => _previous,
                SpectatorChoice.Next => _next,
                _ => _card,
            };
            (_cover.TakeLast() ?? first).GrabFocus();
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

    /// <summary>
    /// Lays the message about the control under the hint, whose box can grow with its text, or in its place when the
    /// hint gave way. The message grows down with a second line and goes back to one line with the next text.
    /// </summary>
    private void PlaceTransfer(Label notice)
    {
        _gateway.RequireThread();
        Label shown = _root.GetNode<Label>(path: "Hint");
        Rect2 hint = !State.Visible ? shown.GetRect()
                : HudPaneVitals.HintFrame(top: (int)shown.Position.Y);
        Place(control: notice, at: new Rect2(x: notice.Position.X, y: ViewPlaces.BelowHint(top: hint.Position.Y,
                bottom: hint.End.Y, gone: HintGone), width: 432, height: ViewPlaces.MessageHeight(
                        lines: notice.GetLineCount(), line: notice.GetLineHeight(),
                        gap: notice.GetThemeConstant(name: "line_spacing"))));
    }

    private string FollowingText()
    {
        string? empty = State.Teammates.IsEmpty ? State.Copy.Text(id: "spectator.none") : null;
        if (State.FollowNotice.Length > 0)
        {
            return empty is null ? State.FollowNotice : State.FollowNotice + "\n" + empty;
        }

        return empty ?? (State.Followed is { } followed ? State.Copy.Format(id: "spectator.following", arguments:
                CampCopyArgument.Label(name: "name", value: NameOf(player: followed)))
                : State.Copy.Text(id: "spectator.choose"));
    }

    private Button BuildRow(SpectatorTeammate player)
    {
        _gateway.RequireThread();
        var row = new Button
        {
            Name = "Teammate_" + player.Slot.ToString(provider: CultureInfo.InvariantCulture),
            Text = NameOf(player: player),
            TooltipText = NameOf(player: player),
            CustomMinimumSize = new Vector2(x: 0, y: _choiceHeight),
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
        };
        row.Pressed += () => Follow(player: player);
        return row;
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
        var button = new Button { Name = name, Text = text };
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
            TextDirection = Control.TextDirection.Ltr,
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

    private string NameOf(SpectatorTeammate player)
    {
        return State.Copy.Format(id: "hud.player", arguments:
        [
            CampCopyArgument.Integer(name: "number", value: player.Slot),
            CampCopyArgument.Label(name: "name", value: player.Label),
        ]);
    }
}

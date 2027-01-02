using System;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>Routes native gameplay input after the focused controls and current workspace take their turn.</summary>
internal sealed class FoundationWorldInput : IDisposable
{
    public void Dispose()
    {
        DetachWorld();
    }

    /// <summary>
    /// Makes the input of the world. <paramref name="strike"/> gets the last strike of the right hand (true) or the
    /// left hand from the private status of the survivor, and <paramref name="free"/> the end of its stagger or fall.
    /// </summary>
    internal FoundationWorldInput(Control root, MainThreadGateway gateway, FoundationInput input,
            Func<FoundationCoordinator?> coordinator, Func<IInputWorkspace?> workspace,
            Func<(bool control, bool map, bool card)> view,
            Func<bool, (decimal at, decimal ready)?>? strike = null,
            Func<decimal?>? free = null)
    {
        _hands = new FoundationHandsInput(strike: strike, free: free);
        _root = root;
        _gateway = gateway;
        _input = input;
        _coordinator = coordinator;
        _workspace = workspace;
        _view = view;
        _nearby = new FoundationNearbyInput(coordinator: coordinator);
    }

    internal (decimal x, decimal y)? LastAttackAim { get; private set; }

    /// <summary>Gets the running bow draw of the local survivor as of the last frame, for its path preview.</summary>
    internal LocalDraw? Draw { get; private set; }

    /// <summary>
    /// Gets how many steps, jumps, strikes, shoves and draws the player asked for. Each of them ends an opening of
    /// the bag.
    /// </summary>
    internal long Deeds { get; private set; }

    /// <summary>Gets the controlled survivor in the last frame, or null.</summary>
    internal EquipmentProjectionSubject? Actor => _frame?.Actors.FirstOrDefault(predicate: subject =>
            StringComparer.Ordinal.Equals(x: subject.Id, y: _identity?.id));

    internal void AttachWorld(Node2D world)
    {
        _gateway.RequireThread();
        _world = world;
        _surface = new Control
        {
            Name = "WorldInput",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _root.AddChild(node: _surface);
        _root.MoveChild(childNode: _surface, toIndex: 2);
        _surface.SetAnchorsAndOffsetsPreset(preset: Control.LayoutPreset.FullRect);
        _surface.GuiInput += Click;
        _crosshair = new FoundationCrosshair(surface: _surface, world: world, gateway: _gateway);
        _input.Clear();
    }

    internal void DetachWorld()
    {
        _gateway.RequireThread();
        _crosshair?.Dispose();
        if (_surface is not null)
        {
            _surface.GuiInput -= Click;
            _root.RemoveChild(node: _surface);
            _surface.QueueFree();
        }

        _world = null;
        _surface = null;
        _crosshair = null;
        _nearby.Readback = null;
        _frame = null;
        _identity = null;
        Forget();
        _input.SetContext(gameplay: false);
    }

    internal void GainFocus()
    {
        _gateway.RequireThread();
        _focused = true;
        foreach (int button in ControlButton.Mouse)
        {
            if (!ControlInput.Down(code: button))
            {
                _input.Mouse(pressed: false, button: button);
            }
        }
    }

    internal void LoseFocus()
    {
        _gateway.RequireThread();
        _focused = false;
        _input.Clear();
        _input.SetContext(gameplay: false);
        _crosshair?.Show(visible: false);
        Move();
    }

    internal void Refresh(bool popup)
    {
        _gateway.RequireThread();
        FoundationCoordinator? coordinator = _coordinator();
        (string id, long epoch)? identity = _view().control && coordinator is { Ready: true, WaitingForHost: false }
                && coordinator.LocalRunControl is { generation: > 0 } control
                ? ((string id, long epoch)?)(control.survivorId, control.generation) : null;
        if (_identity != identity)
        {
            _identity = identity;
            Forget();
            _input.Clear();
        }

        bool focus = _root.GetViewport().GuiGetFocusOwner() is { } owner && owner.IsVisibleInTree();
        bool panel = _workspace()?.CapturesWorld == true;
        _input.SetScreen(open: panel);
        bool gameplay = _world is not null && FoundationInput.WorldAllowed(alive: identity.HasValue,
                focused: _focused, popup: popup, panel: panel, guiFocused: focus);
        _input.SetContext(gameplay: gameplay);
        if (_surface is not null)
        {
            bool watching = identity is null && _focused && !popup && !panel;
            _surface.MouseFilter = gameplay || watching ? Control.MouseFilterEnum.Stop
                    : Control.MouseFilterEnum.Ignore;
        }
        if (!gameplay)
        {
            _crosshair?.Show(visible: false);
        }
    }

    /// <summary>
    /// Lets go of everything the player holds, as an opening window does: the survivor stops and lets its bow down. A
    /// key that is still down works again after a new press. Returns the deeds so far.
    /// </summary>
    internal long Halt()
    {
        _gateway.RequireThread();
        Send(request: _hands.Cancel());
        _input.Clear();
        Move();
        return Deeds;
    }

    /// <summary>
    /// Sends what the held keys, the buttons of the two hands and the pointer ask for now, each only when it changed.
    /// Without the world input the survivor stops and lets its bow down.
    /// </summary>
    internal void Move()
    {
        _gateway.RequireThread();
        if (_identity is null)
        {
            return;
        }

        EquipmentProjectionSubject? actor = Actor;
        (decimal x, decimal y)? aim = _input.Gameplay ? Aim() : null;
        long now = (long)Time.GetTicksMsec();
        Send(request: _hands.Hear(now: now, status: sequence => _coordinator()?.Requests.RecentReceipts.LastOrDefault(
                predicate: receipt => receipt.sequence == sequence).status));
        foreach (bool right in new[] { true, false })
        {
            Send(request: _input.Gameplay ? _hands.Hold(right: right, held: _input.Held(action: right
                    ? ControlAction.RightHand : ControlAction.LeftHand), aim: aim, actor: actor,
                    elapsed: _frame?.Elapsed ?? 0, now: now) : _hands.Cancel());
        }

        bool jump = _input.TakeJump();
        bool fighting = _hands.Fighting(now: now) || actor is { StrikeAt: not null } or { DrawAt: not null };
        if (_motion.Next(held: (_input.Direction, _input.Held(action: ControlAction.Sprint), jump),
                offset: (double?)aim?.x - actor?.At.x, fighting: fighting) is { } motion)
        {
            Deeds += motion.direction != 0 || jump ? 1 : 0;
            _ = _coordinator()?.SubmitRunMotion(direction: motion.direction, sprint: motion.sprint, jump: jump,
                    look: motion.look);
        }
    }

    /// <summary>Notices the first pointer event of the game; a game without one keeps no look.</summary>
    internal void Notice(InputEvent input)
    {
        _gateway.RequireThread();
        _motion.PointerSeen |= input is InputEventMouse;
    }

    /// <summary>
    /// Does what the key's action does. Escape is fixed and goes by the key's label, every other key by its place on
    /// the keyboard. A key that works inside menus is left to the open screen, see <see cref="FoundationInput.Owner"/>.
    /// Returns whether the key is used up.
    /// </summary>
    internal bool HandleKey(InputEventKey key)
    {
        _gateway.RequireThread();
        if (_world is null || !_focused)
        {
            return false;
        }

        bool fresh = key.Pressed && !key.Echo && _input.FreshPress;
        if (key.Keycode is Key.Escape)
        {
            return HandleWorkspace(command: InputWorkspaceCommand.Escape, fresh: fresh);
        }

        (_, bool map, bool card) = _view();
        KeyOwner owner = _input.Owner(key: ((int)key.Keycode, (int)key.PhysicalKeycode),
                screen: _workspace()?.CapturesWorld == true, map: map, card: card);
        if (owner is not KeyOwner.World)
        {
            return owner is KeyOwner.Nobody;
        }

        ControlAction? action = _input.Controls.Current.InWorld(code: (int)key.PhysicalKeycode);
        if (CommandOf(action: action) is { } command)
        {
            return HandleWorkspace(command: command, fresh: fresh);
        }

        if (!_input.Gameplay || action is not { } world)
        {
            return false;
        }

        if (fresh)
        {
            Act(action: world, aim: Aim());
        }

        return true;
    }

    internal (double x, double y)? Point(FoundationRunReadback? readback,
            EquipmentProjectionFrame? frame)
    {
        _gateway.RequireThread();
        _nearby.Readback = readback;
        _frame = frame;
        EquipmentProjectionSubject? actor = Actor;
        bool armed = _input.Gameplay && actor is not null && FoundationEquipmentProjection.HasBow(subject: actor);
        (double x, double y)? aim = armed && Aim() is { } point ? ((double)point.x, (double)point.y) : null;
        Draw = LocalDraw.Read(actor: actor, elapsed: frame?.Elapsed ?? 0, pointer: aim);
        _crosshair?.Show(visible: aim.HasValue && !OutcomeCard.Covers(root: _root,
                point: _root.GetViewport().GetMousePosition()), draw: Draw, frame: frame);
        return aim;
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInput _input;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly Func<IInputWorkspace?> _workspace;

    /// <summary>
    /// Gets whether the player has a survivor under control, whether the large map is open, and whether the
    /// spectator card gets the keys of a menu.
    /// </summary>
    private readonly Func<(bool control, bool map, bool card)> _view;
    private readonly FoundationMotionInput _motion = new();
    private readonly FoundationHandsInput _hands;
    private readonly FoundationNearbyInput _nearby;
    private Control? _surface;
    private Node2D? _world;
    private FoundationCrosshair? _crosshair;
    private EquipmentProjectionFrame? _frame;
    private (string id, long epoch)? _identity;
    private bool _focused = true;

    /// <summary>
    /// Drops what the last survivor held. The host has already ended it with the control, or was told to by
    /// <see cref="FoundationRunRequests.LetGo"/> when it fell silent.
    /// </summary>
    private void Forget()
    {
        _motion.Reset();
        _ = _hands.Cancel();
        LastAttackAim = null;
        Draw = null;
    }

    /// <summary>
    /// Sends a request of the hands to the host: a draw of the bow, a strike or a heavy blow of one hand, or a shove.
    /// </summary>
    private void Send((string kind, string? hand, (decimal x, decimal y)? aim)? request)
    {
        Deeds += request?.aim is null ? 0 : 1;
        if (request?.aim is { } target && Actor is { } actor)
        {
            _motion.Follow(offset: (double)target.x - actor.At.x);
        }

        if (request is ("draw", _, var drawn))
        {
            _ = _coordinator()?.SubmitDraw(aim: drawn);
        }
        else if (request is (var asked, var hand, { } point))
        {
            (string kind, JsonElement body) = HandRequest.Of(kind: asked, hand: hand, aim: point);
            (long sequence, string status)? sent = _coordinator()?.SubmitRunAction(kind: kind, request: body);
            if (kind is "shove")
            {
                _hands.Sent(sequence: sent?.sequence ?? 0);
            }
            else
            {
                LastAttackAim = point;
            }
        }
    }

    /// <summary>
    /// Does what a fresh press asks for in the world. Walking and sprinting only follow the held buttons, and the
    /// button of the heavy blow only changes what a press of a hand asks for.
    /// </summary>
    private void Act(ControlAction action, (decimal x, decimal y)? aim)
    {
        _gateway.RequireThread();
        switch (action)
        {
            case ControlAction.Jump:
                _input.QueueJump();
                break;
            case ControlAction.RightHand or ControlAction.LeftHand when aim is { } point:
                Send(request: _hands.Press(right: action is ControlAction.RightHand, aim: point, actor: Actor,
                        now: (long)Time.GetTicksMsec(), heavy: _input.Held(action: ControlAction.HeavyBlow)));
                break;
            case ControlAction.Shove when aim is { } point:
                Send(request: _hands.Shove(aim: point, now: (long)Time.GetTicksMsec()));
                break;
            case ControlAction.CancelShot:
                Send(request: _hands.LetDown(actor: Actor));
                break;
            case ControlAction.Interact or ControlAction.Inventory or ControlAction.Map:
                _ = CommandOf(action: action) is { } command && Command(command: command);
                break;
            case >= ControlAction.Food1 and <= ControlAction.Food4:
                _nearby.UseFood(epoch: _identity?.epoch, slot: 1 + (action - ControlAction.Food1));
                break;
            default:
                break;
        }
    }

    /// <summary>Gets what an action asks of the panels, or null for an action of the world alone.</summary>
    private static InputWorkspaceCommand? CommandOf(ControlAction? action)
    {
        return action switch
        {
            ControlAction.Interact => InputWorkspaceCommand.Interact,
            ControlAction.Inventory => InputWorkspaceCommand.Inventory,
            ControlAction.Map => InputWorkspaceCommand.Map,
            _ => null,
        };
    }

    private bool HandleWorkspace(InputWorkspaceCommand command, bool fresh)
    {
        _gateway.RequireThread();
        if (_root.GetViewport().GuiGetFocusOwner() is TextEdit
                || _root.GetViewport().GuiGetFocusOwner() is LineEdit edit && edit.IsEditing())
        {
            return false;
        }

        if (fresh && (_identity.HasValue || _workspace()?.CapturesWorld == true || command is InputWorkspaceCommand.Map)
                && Command(command: command))
        {
            return true;
        }

        return _workspace()?.CapturesWorld == true || _input.Gameplay
                && command is not InputWorkspaceCommand.Escape;
    }

    /// <summary>Gives a command to the panels. An interaction that no panel takes selects the target nearby.</summary>
    private bool Command(InputWorkspaceCommand command)
    {
        _gateway.RequireThread();
        if (_workspace()?.Handle(command: command) == true)
        {
            Refresh(popup: false);
            Move();
            return true;
        }

        if (_input.Gameplay && command is InputWorkspaceCommand.Interact)
        {
            _nearby.Select(epoch: _identity?.epoch);
        }

        return false;
    }

    /// <summary>
    /// Takes a mouse press that lands on the world and not on the HUD. Open panels cover the world, so a mouse button
    /// works in the world alone. A player without a survivor can only open the map, as with a key.
    /// </summary>
    private void Click(InputEvent inputEvent)
    {
        _gateway.RequireThread();
        if (inputEvent is InputEventMouseButton { Pressed: true } mouse
                && _input.TakeAction(world: _workspace()?.CapturesWorld != true,
                        button: ControlInput.Code(mouse: mouse)) is { } action)
        {
            Act(action: action, aim: Aim(viewport: mouse.GlobalPosition));
        }
    }

    private (decimal x, decimal y)? Aim(Vector2? viewport = null)
    {
        _gateway.RequireThread();
        if (_world is null || _frame is null)
        {
            return null;
        }

        Vector2 point = _world.GetGlobalTransformWithCanvas().AffineInverse()
                * (viewport ?? _root.GetViewport().GetMousePosition());
        return FoundationInput.Aim(localX: point.X, localY: point.Y, origin: _frame.Origin, ground: _frame.Ground);
    }
}

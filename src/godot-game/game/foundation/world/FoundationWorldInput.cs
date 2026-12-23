using System;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Campaign.Surfaces;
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

    internal FoundationWorldInput(Control root, MainThreadGateway gateway, FoundationInput input,
            Func<FoundationCoordinator?> coordinator, Func<IInputWorkspace?> workspace,
            Func<bool> controlVisible)
    {
        _root = root;
        _gateway = gateway;
        _input = input;
        _coordinator = coordinator;
        _workspace = workspace;
        _controlVisible = controlVisible;
    }

    internal (decimal x, decimal y)? LastAttackAim { get; private set; }

    /// <summary>Gets the running bow draw of the local survivor as of the last frame, for its path preview.</summary>
    internal LocalDraw? Draw { get; private set; }

    /// <summary>
    /// Gets how many steps, jumps, strikes and draws the player asked for. Each of them ends an opening of the bag.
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
        _readback = null;
        _frame = null;
        _identity = null;
        Forget();
        _input.SetContext(gameplay: false);
    }

    internal void GainFocus()
    {
        _gateway.RequireThread();
        _focused = true;
        if (!Input.IsMouseButtonPressed(button: MouseButton.Left))
        {
            _input.Mouse(pressed: false);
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
        (string id, long epoch)? identity = _controlVisible() && coordinator is { Ready: true, WaitingForHost: false }
                && coordinator.LocalRunControl is { generation: > 0 } control
                ? ((string id, long epoch)?)(control.survivorId, control.generation) : null;
        if (_identity != identity)
        {
            _identity = identity;
            Forget();
            _input.Clear();
        }

        bool focus = _root.GetViewport().GuiGetFocusOwner() is { } owner && owner.IsVisibleInTree();
        bool gameplay = _world is not null && FoundationInput.WorldAllowed(alive: identity.HasValue,
                focused: _focused, popup: popup, panel: _workspace()?.CapturesWorld == true, guiFocused: focus);
        _input.SetContext(gameplay: gameplay);
        if (_surface is not null)
        {
            _surface.MouseFilter = gameplay ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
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
        Send(request: _attack.Cancel());
        _input.Clear();
        Move();
        return Deeds;
    }

    /// <summary>
    /// Sends what the held keys, the attack button and the pointer ask for now, each only when it changed. Without
    /// the world input the survivor stops and lets its bow down.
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
        Send(request: _input.Gameplay ? _attack.Hold(held: _input.MouseHeld, aim: aim, actor: actor,
                elapsed: _frame?.Elapsed ?? 0, now: now) : _attack.Cancel());
        bool jump = _input.TakeJump();
        bool fighting = _attack.Fighting(now: now) || actor is { StrikeAt: not null } or { DrawAt: not null };
        if (_motion.Next(held: (_input.Direction, _input.Held(key: (int)Key.Shift), jump),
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

    internal bool HandleKey(InputEventKey key)
    {
        _gateway.RequireThread();
        if (_world is null || !_focused)
        {
            return false;
        }

        if (key.Keycode is Key.Escape || key.PhysicalKeycode is Key.E or Key.I or Key.M)
        {
            return HandleWorkspace(key: key);
        }
        if (!_input.Gameplay || key.PhysicalKeycode is not
                (Key.A or Key.D or Key.Left or Key.Right or Key.Shift or Key.Space or Key.Key1 or Key.Key2
                        or Key.Key3 or Key.Key4))
        {
            return false;
        }

        if (key.Pressed && !key.Echo && _input.FreshPress)
        {
            if (key.PhysicalKeycode is Key.Space)
            {
                _input.QueueJump();
            }
            else if (key.PhysicalKeycode is >= Key.Key1 and <= Key.Key4)
            {
                UseFood(slot: 1 + (int)(key.PhysicalKeycode - Key.Key1));
            }
        }

        return true;
    }

    internal (double x, double y)? Point(FoundationRunReadback? readback,
            EquipmentProjectionFrame? frame)
    {
        _gateway.RequireThread();
        _readback = readback;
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
    private readonly Func<bool> _controlVisible;
    private readonly FoundationMotionInput _motion = new();
    private readonly FoundationAttackInput _attack = new();
    private Control? _surface;
    private Node2D? _world;
    private FoundationCrosshair? _crosshair;
    private FoundationRunReadback? _readback;
    private EquipmentProjectionFrame? _frame;
    private (string id, long epoch)? _identity;
    private bool _focused = true;

    /// <summary>Drops what the last survivor held; the host has already ended it with the control.</summary>
    private void Forget()
    {
        _motion.Reset();
        _ = _attack.Cancel();
        LastAttackAim = null;
        Draw = null;
    }

    private void Send((string kind, (decimal x, decimal y)? aim)? request)
    {
        Deeds += request?.aim is null ? 0 : 1;
        if (request?.aim is { } target && Actor is { } actor)
        {
            _motion.Follow(offset: (double)target.x - actor.At.x);
        }

        if (request is ("draw", var drawn))
        {
            _ = _coordinator()?.SubmitDraw(aim: drawn);
        }
        else if (request is (_, { } point))
        {
            _ = _coordinator()?.SubmitRunAction(kind: "attack", request:
                    JsonSerializer.SerializeToElement(value: new { AimX = point.x, AimY = point.y }));
            LastAttackAim = point;
        }
    }

    private bool HandleWorkspace(InputEventKey key)
    {
        _gateway.RequireThread();
        if (_root.GetViewport().GuiGetFocusOwner() is TextEdit
                || _root.GetViewport().GuiGetFocusOwner() is LineEdit edit && edit.IsEditing())
        {
            return false;
        }

        IInputWorkspace? workspace = _workspace();
        InputWorkspaceCommand command = key.Keycode is Key.Escape
                ? InputWorkspaceCommand.Escape : key.PhysicalKeycode is Key.E
                        ? InputWorkspaceCommand.Interact : key.PhysicalKeycode is Key.M
                                ? InputWorkspaceCommand.Map : InputWorkspaceCommand.Inventory;
        if ((_identity.HasValue || workspace?.CapturesWorld == true || command is InputWorkspaceCommand.Map)
                && key.Pressed && !key.Echo && _input.FreshPress)
        {
            if (workspace?.Handle(command: command) == true)
            {
                Refresh(popup: false);
                Move();
                return true;
            }
            if (_input.Gameplay && command is InputWorkspaceCommand.Interact)
            {
                SelectNearby();
            }
        }

        return workspace?.CapturesWorld == true || _input.Gameplay
                && command is not InputWorkspaceCommand.Escape;
    }

    private void Click(InputEvent inputEvent)
    {
        _gateway.RequireThread();
        if (inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mouse
                && _input.TakeClick(world: _workspace()?.CapturesWorld != true)
                && Aim(viewport: mouse.GlobalPosition) is { } point)
        {
            Send(request: _attack.Press(aim: point, actor: Actor, now: (long)Time.GetTicksMsec()));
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

    private FoundationRunView? Own()
    {
        return _readback?.Views.TryGetValue(key: "own", value: out FoundationRunView? view) == true
                && view.Epoch == _identity?.epoch ? view : null;
    }

    private void SelectNearby()
    {
        if (_readback?.Views.TryGetValue(key: "nearby", value: out FoundationRunView? view) != true
                || view is null || view.Epoch != _identity?.epoch || view.Rows.Length != 1
                || view.Header.GetProperty(propertyName: "Count").GetInt32() != 1)
        {
            return;
        }

        JsonElement target = view.Rows[0];
        _ = _coordinator()?.SubmitRunAction(kind: "select", request: JsonSerializer.SerializeToElement(value: new
        {
            TargetKind = target.GetProperty(propertyName: "Kind").GetString(),
            TargetId = target.GetProperty(propertyName: "Id").GetString(),
        }));
    }

    private void UseFood(int slot)
    {
        if (Own() is not { } own)
        {
            return;
        }

        foreach (JsonElement row in own.Header.GetProperty(propertyName: "Quick").EnumerateArray())
        {
            if (row.GetProperty(propertyName: "Slot").GetInt32() != slot
                    || row.GetProperty(propertyName: "Stamp").GetString() is not { } stamp)
            {
                continue;
            }

            _ = _coordinator()?.SubmitRunAction(kind: "food", request: JsonSerializer.SerializeToElement(value: new
            {
                Item = new { Id = row.GetProperty(propertyName: "ItemId").GetInt64(), Stamp = stamp },
                QuickSlot = slot,
            }));
            return;
        }

        _coordinator()?.MissingQuickFood();
    }
}

using System;
using Godot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Composes the ordinary native menu, identified local session and read-only smoke observation.</summary>
public sealed partial class FoundationRoot : Control
{
    /// <summary>Initializes native callbacks on the captured startup thread.</summary>
    public FoundationRoot()
    {
        _gateway.RequireThread();
        PresentationSettings.Use(settings: RootClientFiles.Presentation(gateway: _gateway));
        FoundationCampCopy copy = CampCopyLoader.Load(gateway: _gateway);
        _scene = new RootScene(root: this, gateway: _gateway, input: _input, copy: copy,
                coordinator: () => _flow?.Coordinator, workspace: () => WorkspaceInput,
                act: action => _flow?.Act(action: action) != false, facts: () => _flow?.Facts()
                        ?? throw new InvalidOperationException(message: "RUN_NOT_READY"));
        WorkspaceInput = _scene.Workspace;
    }

    /// <summary>Connects guarded callbacks and starts in the ordinary menu.</summary>
    public override void _Ready()
    {
        _gateway.RequireThread();
        Label title = GetNode<Label>(path: "Menu/Title");
        var headingFont = new FontVariation
        {
            BaseFont = title.GetThemeFont(name: "font"),
            VariationEmbolden = 0.8f,
        };
        title.AddThemeFontOverride(name: "font", font: headingFont);
        string profileDirectory = RootPlaces.ProfileDirectory();
        _scene.Settings.Restore(directory: profileDirectory);
        _services = new FoundationServices(identity: new LocalProfileService(directory: profileDirectory,
                copy: _scene.Copy),
                discovery: new LanDiscoveryService(), connection: () => new EnetConnectionService(gateway: _gateway))
        {
            Own = RootPlaces.OwnVersion(),
        };
        _flow = new RunFlow(tools: new RunTools
        {
            Root = this,
            Gateway = _gateway,
            Input = _input,
            Scene = _scene,
            Runtime = _runtime,
            Diagnostics = _diagnostics,
        }, services: _services, saves: Saves());
        _flow.Home.Attach();
        GetNode<Button>(path: "Browser/JoinAddress").Pressed += _flow.Join.Address;
        _flow.Menu.Attach();
        _diagnostics.Attach(root: this, gateway: _gateway);
        GetWindow().FocusExited += LoseFocus;
        GetWindow().FocusEntered += _scene.GainFocus;
        _flow.ReturnToMenu();
        GetTree().AutoAcceptQuit = false;
    }

    /// <summary>
    /// Takes the request to close the window. The engine no longer ends the game by itself, so a run is saved and the
    /// others get their goodbye first.
    /// </summary>
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            _gateway.RequireThread();
            _flow?.Leave(target: ExitTarget.Quit);
        }
    }

    /// <summary>
    /// Records every delivered key before routing, including keys the inventory workspace consumes, then consumes
    /// native key events through the same route used by player controls. Escape ends the typing in a field first,
    /// except on the LAN screen: it opens with its address field ready for letters, so Escape leaves it at once.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        _gateway.RequireThread();
        if (@event is InputEventKey received)
        {
            _inputEvents++;
            _diagnostics.RecordInput(key: (int)received.PhysicalKeycode, pressed: received.Pressed,
                    echo: received.Echo);
        }

        bool handled = _flow is { } flow && Holds(flow: flow, input: @event)
                || _flow?.Screens.Route(input: @event) == true || _scene.Route(input: @event);
        if (handled)
        {
            GetViewport().SetInputAsHandled();
        }
        bool popup = _flow?.Menu.PopupOpen() == true;
        _scene.Refresh(popup: popup);
        if (@event is InputEventMouseButton mouse)
        {
            _input.Mouse(pressed: mouse.Pressed && !OutcomeCard.Covers(root: this, point: mouse.Position),
                    button: ControlInput.Code(mouse: mouse));
            return;
        }
        if (handled || popup || @event is not InputEventKey key)
        {
            return;
        }

        if (!key.Echo)
        {
            _input.Set(key: (int)key.PhysicalKeycode, pressed: key.Pressed);
        }
        if (_scene.HandleKey(key: key))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (key.Keycode == Key.Escape && _input.FreshPress && !key.Echo
                && GetViewport().GuiGetFocusOwner() is not TextEdit
                && (GetNode<Control>(path: "Browser").Visible
                        || !(GetViewport().GuiGetFocusOwner() is LineEdit edit && edit.IsEditing())))
        {
            if (!_scene.OpenMenu())
            {
                _flow?.Menu.Escape();
            }

            GetViewport().SetInputAsHandled();
            return;
        }
        PressFocused(key: key);
    }

    /// <summary>Converts elapsed time with a carried remainder and submits one identified command.</summary>
    public override void _Process(double delta)
    {
        _gateway.RequireThread();
        _runtime.NowMilliseconds = checked((long)Time.GetTicksMsec());
        _scene.Fight.Settle();
#if DEBUG
        FoundationAutomation.Tick(root: this, gateway: _gateway, coordinator: _flow?.Coordinator);
#endif
        _scene.Refresh(popup: _flow?.Menu.PopupOpen() == true);
        _input.Release(down: key => Input.IsPhysicalKeyPressed(keycode: (Key)key));
        double exact = delta * 1000 + _runtime.Remainder;
        long elapsed = checked((long)exact);
        _runtime.Remainder = exact - elapsed;
#if DEBUG
        elapsed = FoundationAutomation.Elapsed(milliseconds: elapsed);
#endif
        _scene.Move();
        _flow?.Step(elapsed: elapsed);
        _scene.Listen(root: this, delta: delta, now: _runtime.NowMilliseconds);
        _flow?.Menu.Tick(nowMilliseconds: _runtime.NowMilliseconds);

        _lastDirection = _input.Direction;
        _scene.Report(diagnostics: _diagnostics, coordinator: _flow?.Coordinator, inputEvents: _inputEvents,
                direction: _lastDirection, nativeActors: GetTree().GetNodesInGroup(group: "foundation-actor").Count,
                polledRight: Input.IsPhysicalKeyPressed(keycode: Key.D), feedback: _runtime.End.Name,
                nowMilliseconds: _runtime.NowMilliseconds, services: _services);
        Observe();
        _scene.Fight.Shake(world: GetNodeOrNull<Node2D>(path: "World"), now: _runtime.NowMilliseconds);
    }

    /// <summary>
    /// Closes the lifetime before native teardown removes scene nodes. It ends with a blocking collection that waits
    /// for the finalizers, so every texture the game left to the garbage collector is released here and not while
    /// the engine shuts down (the hub exit texture leak in docs/workflow/engine-defects.md).
    /// </summary>
    public override void _ExitTree()
    {
        _gateway.RequireThread();
        _scene.Dispose();
        _flow?.Close();
        _diagnostics.Detach();
        _input.Clear();
        if (_flow is not null)
        {
            _flow.Home.Detach();
            GetNode<Button>(path: "Browser/JoinAddress").Pressed -= _flow.Join.Address;
            _flow.Menu.Detach();
        }

        GetWindow().FocusExited -= LoseFocus;
        GetWindow().FocusEntered -= _scene.GainFocus;
        if (_capture is not null)
        {
            RenderingServer.FramePostDraw -= Capture;
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    internal IInputWorkspace? WorkspaceInput { get; set; }

    /// <summary>
    /// Gets the scene of the running game. Only the observer of the tests reads it, and it changes nothing.
    /// </summary>
    internal RootScene Scene => _scene;

    private readonly MainThreadGateway _gateway = new();
    private readonly FoundationInput _input = new();
    private readonly RootScene _scene;
    private readonly FoundationRuntimeState _runtime = new();
    private readonly FoundationDiagnostics _diagnostics = new();
    private FoundationServices? _services;
    private RunFlow? _flow;
    private int _lastDirection = int.MinValue;
    private long _inputEvents;
    private string? _capture;

    /// <summary>Makes the one worker of all saves. Only a debug build lets a test stop it in the middle.</summary>
    private static SaveService Saves()
    {
        Action<string>? hold = null;
#if DEBUG
        hold = SaveHold.Open();
#endif
        return new SaveService(store: new SaveStore(directory: RootPlaces.SaveDirectory(), hold: hold,
                modified: RootPlaces.Modified), release: RootPlaces.Release(),
                unixSeconds: () => (long)Time.GetUnixTimeFromSystem(),
                log: text => GD.Print(what: "Saves: " + text));
    }

    /// <summary>
    /// Gets whether an input is lost, because the player is on the way out of a run or because it is the second press
    /// of a double click whose first one belonged to another screen, see <see cref="ScreenClick"/>.
    /// </summary>
    private static bool Holds(RunFlow flow, InputEvent input)
    {
        return flow.HoldsInput && input is not InputEventMouseMotion
                || input is InputEventMouseButton { Pressed: true } press
                        && flow.IsOldClick(second: press.DoubleClick);
    }

    /// <summary>Presses the button with the focus for a key that no part of a run took.</summary>
    private void PressFocused(InputEventKey key)
    {
        _gateway.RequireThread();
        if (_flow?.Coordinator?.Ready != true && key.Keycode is Key.Enter or Key.Space or Key.KpEnter
                && GetViewport().GuiGetFocusOwner() is Button and not OptionButton)
        {
            if (!key.Echo && _input.FreshPress)
            {
                ActivateFocused();
            }

            GetViewport().SetInputAsHandled();
        }
    }

    private void ActivateFocused()
    {
        _gateway.RequireThread();
        if (GetViewport().GuiGetFocusOwner() is Button button && button is not OptionButton)
        {
            _flow?.Menu.Activate(button: button);
        }
    }

    private void LoseFocus()
    {
        _gateway.RequireThread();
        _diagnostics.LostFocus();
        _scene.LoseFocus();
    }

    private void Observe()
    {
        _gateway.RequireThread();
        string? checkpoint = RootObservation.Request(coordinator: _flow?.Coordinator, capturing: _capture is not null);
        if (checkpoint is null)
        {
            return;
        }

        _capture = checkpoint;
        RenderingServer.FramePostDraw += Capture;
    }

    private void Capture()
    {
        _gateway.RequireThread();
        RenderingServer.FramePostDraw -= Capture;
        string checkpoint = _capture ?? throw new InvalidOperationException(message: "OBSERVATION_CAPTURE");
        RootObservation.Write(root: this, gateway: _gateway, checkpoint: checkpoint,
                coordinator: _flow?.Coordinator, inputEvents: _inputEvents, direction: _input.Direction);
        _capture = null;
    }
}

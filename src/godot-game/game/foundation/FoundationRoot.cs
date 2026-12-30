using System;
using System.Collections.Generic;
using Godot;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Composes the ordinary native menu, identified local session and read-only smoke observation.</summary>
public sealed partial class FoundationRoot : Control
{
    /// <summary>Initializes native callbacks on the captured startup thread.</summary>
    public FoundationRoot()
    {
        _gateway.RequireThread();
        _scene = new RootScene(root: this, gateway: _gateway, input: _input, coordinator: () => _coordinator,
                workspace: () => WorkspaceInput, leave: ReturnToMenu, quit: Quit);
        WorkspaceInput = _scene.Workspace;
        _choice = new OutcomeChoice(leave: ReturnToMenu, start: Enter);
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
        GetNode<Button>(path: "Menu/Start").Pressed += Start;
        GetNode<Button>(path: "Menu/Quit").Pressed += Quit;
        GetNode<Button>(path: "Menu/Host").Pressed += Host;
        GetNode<Button>(path: "Menu/Join").Pressed += Browse;
        GetNode<Button>(path: "Menu/Sound").Pressed += _scene.OpenSound;
        GetNode<Button>(path: "Menu/Picture").Pressed += _scene.OpenPicture;
        GetNode<Button>(path: "Menu/Controls").Pressed += _scene.OpenControls;
        GetNode<Button>(path: "Browser/JoinAddress").Pressed += JoinAddress;
        string profileDirectory = RootPlaces.ProfileDirectory();
        _scene.Settings.Restore(directory: profileDirectory);
        _services = new FoundationServices(identity: new LocalProfileService(directory: profileDirectory),
                discovery: new LanDiscoveryService(), connection: () => new EnetConnectionService(gateway: _gateway));
        _menu = new FoundationMenu(root: this, gateway: _gateway, services: _services, join: JoinAddress,
                back: ReturnToMenu, coordinator: () => _coordinator, replace: value =>
                {
                    _runtime.Retire(current: ref _coordinator, closing: ref _closing);
                    _coordinator = value;
                },
                input: _input, runtime: _runtime);
        _menu.Attach();
        _diagnostics.Attach(root: this, gateway: _gateway);
        GetWindow().FocusExited += LoseFocus;
        GetWindow().FocusEntered += _scene.GainFocus;
        ReturnToMenu();
    }

    /// <summary>
    /// Records every delivered key before routing, including keys the inventory workspace consumes, then consumes
    /// native key events through the same route used by player controls.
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

        bool handled = _choice.Waits && @event is not InputEventMouseMotion || _scene.Route(input: @event);
        if (handled)
        {
            GetViewport().SetInputAsHandled();
        }
        bool popup = _menu?.PopupOpen() == true;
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
                && !(GetViewport().GuiGetFocusOwner() is LineEdit edit && edit.IsEditing()))
        {
            if (!_scene.OpenMenu())
            {
                _menu?.Escape();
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
        FoundationAutomation.Tick(root: this, gateway: _gateway, coordinator: _coordinator);
#endif
        _scene.Refresh(popup: _menu?.PopupOpen() == true);
        _input.Release(down: key => Input.IsPhysicalKeyPressed(keycode: (Key)key));
        double exact = delta * 1000 + _remainder;
        long elapsed = checked((long)exact);
        _remainder = exact - elapsed;
        _scene.Move();
        _coordinator?.Update(elapsedMilliseconds: elapsed);
        _closing?.Update(elapsedMilliseconds: 0);
        _runtime.TickRetired();
        _choice.Step(request: _scene.TakeRequest(), hosting: _runtime.Hosting, closed: _closing?.Closed != false,
                busy: _coordinator is not null || GetNode<Control>(path: "Browser").Visible);
        if (_coordinator?.Finished == true)
        {
            string reason = _coordinator.Error;
            if (GetNode<Control>(path: "Browser").Visible)
            {
                _menu?.CancelAttempt();
                _menu?.Recover(message: reason);
            }
            else
            {
                ReturnToMenu();
                GetNode<Label>(path: "Menu/Error").Text = OutcomeState.Farewell(reason: reason,
                        defeatDay: _menu?.DefeatDay, copy: _scene.Copy);
                GetNode<Control>(path: "Menu/Error").Visible = true;
            }

            _runtime.Feedback = reason;
        }
        if (_coordinator?.Ready == true)
        {
            ShowWorld();
        }

        _scene.Listen(root: this, delta: delta, now: _runtime.NowMilliseconds);
        _menu?.Tick(nowMilliseconds: _runtime.NowMilliseconds);

        _lastDirection = _input.Direction;
        _scene.Report(diagnostics: _diagnostics, coordinator: _coordinator, inputEvents: _inputEvents,
                direction: _lastDirection, nativeActors: GetTree().GetNodesInGroup(group: "foundation-actor").Count,
                polledRight: Input.IsPhysicalKeyPressed(keycode: Key.D), feedback: _runtime.Feedback,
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
        _coordinator?.Close();
        _closing?.Close();
        _runtime.CloseRetired();
        _diagnostics.Detach();
        _coordinator = null;
        _input.Clear();
        GetNode<Button>(path: "Menu/Start").Pressed -= Start;
        GetNode<Button>(path: "Menu/Quit").Pressed -= Quit;
        GetNode<Button>(path: "Menu/Host").Pressed -= Host;
        GetNode<Button>(path: "Menu/Join").Pressed -= Browse;
        GetNode<Button>(path: "Menu/Sound").Pressed -= _scene.OpenSound;
        GetNode<Button>(path: "Menu/Picture").Pressed -= _scene.OpenPicture;
        GetNode<Button>(path: "Menu/Controls").Pressed -= _scene.OpenControls;
        GetNode<Button>(path: "Browser/JoinAddress").Pressed -= JoinAddress;
        _menu?.Detach();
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
    private readonly OutcomeChoice _choice;
    private FoundationCoordinator? _coordinator;
    private FoundationCoordinator? _closing;
    private readonly FoundationRuntimeState _runtime = new();
    private readonly FoundationDiagnostics _diagnostics = new();
    private FoundationServices? _services;
    private FoundationMenu? _menu;
    private int _lastDirection = int.MinValue;
    private long _generation;
    private long _inputEvents;
    private double _remainder;
    private string? _capture;

    private void Start()
    {
        _gateway.RequireThread();
        Enter(host: false);
    }

    private void Host()
    {
        _gateway.RequireThread();
        Enter(host: true);
    }

    /// <summary>
    /// Enters a new session. A host first closes its last one, which may wait for a silent guest and hold the port.
    /// </summary>
    private void Enter(bool host)
    {
        _gateway.RequireThread();
        if (_coordinator is not null || _menu?.CommitName() != true)
        {
            return;
        }
        _input.Clear();
        try
        {
            _runtime.NowMilliseconds = checked((long)Time.GetTicksMsec());
            _runtime.Feedback = "";
            _generation = checked(_generation + 1);
            _runtime.Hosting = host;
            if (host)
            {
                _closing?.Close();
                _runtime.CloseRetired();
            }

            _coordinator = (_services ?? throw new InvalidOperationException(message: "SERVICES_NOT_READY"))
                    .Create(connected: host, nowMilliseconds: () => _runtime.NowMilliseconds);
            bool observeWorld = !host && FoundationCoordinator.UseObservedWorld(generation: _generation)
                    && DisplayServer.GetName() is "headless";
            Dictionary<string, byte[]?> resources = RootResources.Load(gateway: _gateway);

            string? fixture = null;
#if DEBUG
            fixture = FoundationAutomation.TakeFixture(host: host);
#endif
            _coordinator.Start(host: host, port: RootPlaces.Port(), observeWorld: observeWorld,
                    read: (path, _) => resources.GetValueOrDefault(key: path), fixture: fixture);
#if DEBUG
            if (FoundationCoordinator.ShouldFailEntry(generation: _generation))
            {
                throw new InvalidOperationException(message: "Scoped one-shot scene construction fixture");
            }
#endif

            _remainder = 0;
            ShowWorld();
        }
        catch (Exception error)
        {
            ReturnToMenu();
            GetNode<Label>(path: "Menu/Error").Text = host
                    ? "Could not host a session. Check your network and try Host session again."
                    : "Could not start the scene. Try Start again.";
            GetNode<Control>(path: "Menu/Error").Visible = true;
            GD.Print(what: "Recoverable scene entry: " + error.Message);
        }
    }

    private void Browse()
    {
        _gateway.RequireThread();
        if (_coordinator is not null || _menu?.CommitName() != true)
        {
            return;
        }

        _input.Clear();
        GetNode<Control>(path: "Menu").Visible = false;
        GetNode<Control>(path: "Browser").Visible = true;
        _menu.Browse();
    }

    private void JoinAddress()
    {
        _gateway.RequireThread();
        if (_coordinator is not null)
        {
            return;
        }

        string address = _menu?.RequestedAddress ?? GetNode<LineEdit>(path: "Browser/Address").Text;
        if (!FoundationEndpoint.TryParse(value: address.Trim(), address: out string host, port: out int port))
        {
            GetNode<Label>(path: "Browser/Feedback").Text = "Enter a valid host address, then choose Join address.";
            GetNode<LineEdit>(path: "Browser/Address").GrabFocus();
            return;
        }

        try
        {
            _runtime.NowMilliseconds = checked((long)Time.GetTicksMsec());
            _runtime.Feedback = "";
            _input.Clear();
            _runtime.Hosting = false;
            _coordinator = (_services ?? throw new InvalidOperationException(message: "SERVICES_NOT_READY"))
                    .Create(connected: true, nowMilliseconds: () => _runtime.NowMilliseconds);
            _coordinator.Join(address: host, port: port, expectedSessionId: _menu?.RequestedSessionId ?? "");
            GetNode<Label>(path: "Browser/Feedback").Text = "Connecting to " + host + "…";
            _menu?.Attempt(origin: GetViewport().GuiGetFocusOwner()?.GetPath().ToString()
                    .EndsWith(value: "JoinSession", comparisonType: StringComparison.Ordinal) == true
                    ? "Browser/Footer/JoinSession" : "Browser/JoinAddress");
        }
        catch (Exception error)
        {
            _menu?.CancelAttempt();
            _menu?.Recover(message: "LAN connection is unavailable. Try again after checking your network.");
            GD.Print(what: "Recoverable join: " + error.Message);
        }
    }

    /// <summary>
    /// Projects the world, the panels and the HUD. A guest that waits for its first world keeps the join screen, so the
    /// first picture of the world has its characters. The world cue overlay follows the appearance projection (UIC-11),
    /// then the committed work sounds and the camp window's interface requests play through the one camp player
    /// (A-15). Bars and markers need the local living survivor; interruption cues also show to spectators.
    /// </summary>
    private void ShowWorld()
    {
        _gateway.RequireThread();
        if (_coordinator?.Snapshot is not FoundationSnapshot snapshot || !_coordinator.Ready)
        {
            return;
        }

        FoundationRunReadback? readback = _coordinator.ReadRunRender();
        Node2D? world = GetNodeOrNull<Node2D>(path: "World");
        if (world is null)
        {
            if (readback?.World is null)
            {
                return;
            }

            using PackedScene fixture = GD.Load<PackedScene>(path: "res://foundation/FoundationWorld.tscn");
            world = fixture.Instantiate<Node2D>();
            world.Name = "World";
            AddChild(node: world);
            MoveChild(childNode: world, toIndex: 1);
            _scene.AttachWorld(world: world);
        }

        if (_menu is not null)
        {
            _menu.DefeatDay = OutcomeState.DefeatDay(readback: readback, before: _menu.DefeatDay);
        }

        (string survivorId, long generation, long deathGeneration)? control = _coordinator.LocalRunControl;
        _scene.ProjectWorld(world: world, coordinator: _coordinator, snapshot: snapshot, readback: readback,
                control: control, now: _runtime.NowMilliseconds);
        GetNode<Control>(path: "Menu/Error").Visible = false;
        GetNode<Control>(path: "Menu").Visible = false;
        GetNode<Control>(path: "Browser").Visible = false;
        _scene.ProjectCues(root: this, world: world, coordinator: _coordinator, snapshot: snapshot,
                readback: readback, control: control, hosting: _runtime.Hosting,
                viewportWidth: GetViewportRect().Size.X, now: _runtime.NowMilliseconds);
        Label hint = GetNode<Label>(path: "Hint");
        hint.Text = _coordinator.WorldHint(instructions: hint.Text, reach: _scene.ReachHint);
        hint.Visible = _scene.CanDrive && WorkspaceInput?.CapturesWorld != true;
        _coordinator.ObserveWorldHint(hint: hint.Text, visible: hint.IsVisibleInTree());
    }

    /// <summary>Presses the button with the focus for a key that no part of a run took.</summary>
    private void PressFocused(InputEventKey key)
    {
        _gateway.RequireThread();
        if (_coordinator?.Ready != true && key.Keycode is Key.Enter or Key.Space or Key.KpEnter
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
            _menu?.Activate(button: button);
        }
    }

    private void ReturnToMenu()
    {
        _gateway.RequireThread();
        _scene.Reset();
        _runtime.Retire(current: ref _coordinator, closing: ref _closing);
        _services?.Discovery.Advertise(advertisement: null);
        _input.Clear();
        _input.SetContext(gameplay: false);
        _remainder = 0;
        Node2D? world = GetNodeOrNull<Node2D>(path: "World");
        if (world is not null)
        {
            RemoveChild(node: world);
            world.QueueFree();
        }
        GetNode<Control>(path: "Browser").Visible = false;
        GetNode<Control>(path: "Hint").Visible = false;
        GetNode<Control>(path: "Roster").Visible = false;
        GetNode<Control>(path: "Menu").Visible = true;
        GetNode<Button>(path: "Menu/Start").Disabled = false;
        GetNode<Button>(path: "Menu/Quit").Disabled = false;
        GetNode<Button>(path: "Menu/Start").GrabFocus();
    }

    private void Quit()
    {
        _gateway.RequireThread();
        _coordinator?.Close();
        _coordinator = null;
        _input.Clear();
        _diagnostics.Quitting();
        GetTree().Quit();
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
        string? checkpoint = RootObservation.Request(coordinator: _coordinator, capturing: _capture is not null);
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
        RootObservation.Write(root: this, gateway: _gateway, checkpoint: checkpoint, coordinator: _coordinator,
                inputEvents: _inputEvents, direction: _input.Direction);
        _capture = null;
    }
}

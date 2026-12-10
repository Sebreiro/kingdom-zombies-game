using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Camp.Tabs;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Composes the ordinary native menu, identified local session and read-only smoke observation.</summary>
public sealed partial class FoundationRoot : Control
{
    /// <summary>Initializes native callbacks on the captured startup thread.</summary>
    public FoundationRoot()
    {
        _gateway.RequireThread();
        _spectator = new FoundationSpectatorPanel(root: this, gateway: _gateway, authority: () => _coordinator);
        _worldInput = new FoundationWorldInput(root: this, gateway: _gateway, input: _input,
                coordinator: () => _coordinator, workspace: () => WorkspaceInput,
                controlVisible: () => _spectator.State.CanDrive);
        _inventory = new FoundationInventoryWorkspace(root: this, gateway: _gateway, coordinator: () => _coordinator);
        _campCopy = FoundationCampCopy.Load(gateway: _gateway);
        _camp = new FoundationCampWindow(root: this, gateway: _gateway, coordinator: () => _coordinator,
                inventory: _inventory, copy: _campCopy);
        _campAudio = FoundationCampAudio.Load(gateway: _gateway);
        _campCues = new FoundationCampCues(root: this, gateway: _gateway, copy: _campCopy);
        _hud = new FoundationHud(root: this, gateway: _gateway, copy: _campCopy, open: () =>
        {
            if (_camp.Handle(command: FoundationInput.WorkspaceCommand.Inventory))
            {
                _worldInput.Refresh(popup: false);
                _worldInput.Move();
            }
        });
        WorkspaceInput = _camp;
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
        GetNode<Button>(path: "Browser/JoinAddress").Pressed += JoinAddress;
        string profileDirectory = Path.Combine(path1: OS.GetUserDataDir(), path2: "profiles");
#if DEBUG
        profileDirectory = System.Environment.GetEnvironmentVariable(variable: "PHASE3_PROFILE_ROOT")
                ?? profileDirectory;
#endif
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
        GetWindow().FocusEntered += _worldInput.GainFocus;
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

        bool handled = _camp.Input(input: @event);
        if (handled)
        {
            GetViewport().SetInputAsHandled();
        }
        bool popup = _menu?.PopupOpen() == true;
        _worldInput.Refresh(popup: popup);
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse)
        {
            _input.Mouse(pressed: mouse.Pressed);
            return;
        }
        if (handled || @event is not InputEventKey key)
        {
            return;
        }

        if (popup)
        {
            return;
        }

        if (!key.Echo)
        {
            _input.Set(key: (int)key.PhysicalKeycode, pressed: key.Pressed);
        }
        if (_worldInput.HandleKey(key: key))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (key.Keycode == Key.Escape && _input.FreshPress && !key.Echo
                && GetViewport().GuiGetFocusOwner() is not TextEdit
                && !(GetViewport().GuiGetFocusOwner() is LineEdit edit && edit.IsEditing()))
        {
            _menu?.Escape();
            GetViewport().SetInputAsHandled();
            return;
        }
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

    /// <summary>Converts elapsed time with a carried remainder and submits one identified command.</summary>
    public override void _Process(double delta)
    {
        _gateway.RequireThread();
        _runtime.NowMilliseconds = checked((long)Time.GetTicksMsec());
#if DEBUG
        FoundationAutomation.Tick(root: this, gateway: _gateway, coordinator: _coordinator);
#endif
        _worldInput.Refresh(popup: _menu?.PopupOpen() == true);
        PollKeys();
        double exact = delta * 1000 + _remainder;
        long elapsed = checked((long)exact);
        _remainder = exact - elapsed;
        _worldInput.Move();
        _coordinator?.Update(elapsedMilliseconds: elapsed);
        _closing?.Update(elapsedMilliseconds: 0);
        _runtime.TickRetired();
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
                GetNode<Label>(path: "Menu/Error").Text = FoundationCopy.Error(reason: reason);
                GetNode<Control>(path: "Menu/Error").Visible = true;
            }

            _runtime.Feedback = reason;
        }
        if (_coordinator?.Ready == true)
        {
            ShowWorld();
        }

        _menu?.Tick(nowMilliseconds: _runtime.NowMilliseconds);

        _lastDirection = _input.Direction;
        _diagnostics.Observe(coordinator: _coordinator, inputEvents: _inputEvents, direction: _lastDirection,
                nativeActors: GetTree().GetNodesInGroup(group: "foundation-actor").Count,
                polledRight: Input.IsPhysicalKeyPressed(keycode: Key.D), feedback: _runtime.Feedback,
                nowMilliseconds: _runtime.NowMilliseconds, services: _services, appearance: _appearance?.Frame,
                attackAim: _worldInput.LastAttackAim, inventoryOpen: _inventory.CapturesWorld,
                inventorySlots: _inventory.VisibleSlotCount,
                nearby: (_inventory.ExternalKind, _inventory.ExternalPage),
                inventoryDetails: _inventory.FocusDetailsVisible, hud: _hud.Current, spectator: _spectator.State,
                itemPress: _inventory.LastPress, clock: _hud.Clock, cues: _campAudio.Played,
                camp: _camp.Observation, worldCues: _campCues.Visible, cueShown: _campCues.Shown,
                campArt: _appearance?.CampArt);
        Observe();
    }

    /// <summary>Closes the lifetime before native teardown removes scene nodes.</summary>
    public override void _ExitTree()
    {
        _gateway.RequireThread();
        _camp.Dispose();
        _inventory.Dispose();
        _hud.Dispose();
        _campAudio.Dispose();
        _campCues.Dispose();
        _spectator.Dispose();
        _worldInput.Dispose();
        _appearance?.Dispose();
        _appearance = null;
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
        GetNode<Button>(path: "Browser/JoinAddress").Pressed -= JoinAddress;
        _menu?.Detach();
        GetWindow().FocusExited -= LoseFocus;
        GetWindow().FocusEntered -= _worldInput.GainFocus;
        if (_capture is not null)
        {
            RenderingServer.FramePostDraw -= Capture;
        }
    }

    internal FoundationInput.IWorkspace? WorkspaceInput { get; set; }

    private readonly MainThreadGateway _gateway = new();
    private readonly FoundationInput _input = new();
    private readonly FoundationWorldInput _worldInput;
    private readonly FoundationInventoryWorkspace _inventory;
    private readonly FoundationCampWindow _camp;
    private readonly FoundationCampCopy _campCopy;
    private readonly FoundationCampAudio _campAudio;
    private readonly FoundationCampCues _campCues;
    private readonly FoundationHud _hud;
    private readonly FoundationSpectatorPanel _spectator;
    private FoundationCoordinator? _coordinator;
    private FoundationCoordinator? _closing;
    private readonly FoundationRuntimeState _runtime = new();
    private readonly FoundationDiagnostics _diagnostics = new();
    private FoundationServices? _services;
    private FoundationMenu? _menu;
    private FoundationAppearance? _appearance;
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
            _coordinator = (_services ?? throw new InvalidOperationException(message: "SERVICES_NOT_READY"))
                    .Create(connected: host, nowMilliseconds: () => _runtime.NowMilliseconds);
            bool observeWorld = !host && FoundationCoordinator.UseObservedWorld(generation: _generation)
                    && DisplayServer.GetName() is "headless";
            var resources = new Dictionary<string, byte[]?>(comparer: StringComparer.Ordinal);
            (ImmutableArray<string> paths, int limit) = FoundationSession.RequiredRunResources;
            foreach (string path in paths)
            {
                using var file = Godot.FileAccess.Open(path: "res://" + path,
                        flags: Godot.FileAccess.ModeFlags.Read);
                ulong length = file?.GetLength() ?? 0;
                if (file is null || length is 0 || length > (ulong)limit)
                {
                    continue;
                }

                int expected = checked((int)length);
                byte[] bytes = file.GetBuffer(length: expected);
                resources.Add(key: path, value: bytes.Length == expected
                        && file.GetError() is Error.Ok or Error.FileEof ? bytes : null);
            }

            string? fixture = null;
#if DEBUG
            fixture = FoundationAutomation.TakeFixture(host: host);
#endif
            _coordinator.Start(host: host, port: Port(), observeWorld: observeWorld,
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
    /// Projects the world, the panels and the HUD. The world cue overlay follows the appearance projection (UIC-11),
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

        Node2D? world = GetNodeOrNull<Node2D>(path: "World");
        if (world is null)
        {
            using PackedScene fixture = GD.Load<PackedScene>(path: "res://foundation/FoundationWorld.tscn");
            world = fixture.Instantiate<Node2D>();
            world.Name = "World";
            AddChild(node: world);
            MoveChild(childNode: world, toIndex: 1);
            _worldInput.AttachWorld(world: world);
        }

        FoundationRunReadback? readback = _coordinator.ReadRunRender();
        (string survivorId, long generation, long deathGeneration)? control = _coordinator.LocalRunControl;
        _spectator.Observe(world: world, readback: readback, coordinator: _coordinator, now: _runtime.NowMilliseconds);
        _inventory.Observe(readback: readback, owner: control?.survivorId, epoch: control?.generation ?? 0,
                connected: _spectator.State.CanDrive && !_coordinator.WaitingForHost);
        _camp.Observe(readback: readback, epoch: control?.generation ?? 0,
                connected: _spectator.State.CanDrive && !_coordinator.WaitingForHost, now: _runtime.NowMilliseconds);
        _inventory.UpdateTargetMarker(world: world);
        (double x, double y)? aim = _worldInput.Point(readback: readback, frame: _appearance?.Frame);
        if (readback is not null && (readback.World.HasValue || _appearance is not null))
        {
            if (_appearance is null)
            {
                _appearance = new FoundationAppearance(world: world, gateway: _gateway);
            }
            else
            {
                _appearance.RetiredLocal = _spectator.State.RetiredSurvivor;
                _appearance.Project(readback: readback, local: _coordinator.LocalRunControl?.survivorId, aim: aim);
            }
        }
        FoundationView.ProjectRoster(world: world, snapshot: snapshot, bindingId: _coordinator.BindingId,
                gateway: _gateway, camera: _spectator.State.Camera, ownLiving: _spectator.State.CanDrive);
        _spectator.Remember(world: world);
        GetNode<Control>(path: "Menu/Error").Visible = false;
        GetNode<Control>(path: "Menu").Visible = false;
        GetNode<Control>(path: "Browser").Visible = false;
        FoundationHud.Project(root: this, snapshot: snapshot, bindingId: _coordinator.BindingId,
                hosting: _runtime.Hosting, waitingForHost: _coordinator.WaitingForHost, gateway: _gateway);
        string? local = _spectator.State.CanDrive ? control?.survivorId : null;
        _campCues.Observe(readback: readback, world: world, local: local, art: _appearance?.Art,
                viewportWidth: GetViewportRect().Size.X);
        _campAudio.ObserveWork(readback: readback, local: local, parent: this);
        _campAudio.Interface(keys: _camp.Sounds.Take(), parent: this);
        _hud.Observe(readback: readback, coordinator: _coordinator, browsing: WorkspaceInput?.CapturesWorld == true,
                now: _runtime.NowMilliseconds, visible: _spectator.State.CanDrive, capture: _camp.CaptureReason);
        _campAudio.Observe(readback: readback, parent: this);
        Label hint = GetNode<Label>(path: "Hint");
        hint.Text = _coordinator.WorldHint(instructions: hint.Text, reach: _camp.ReachHint);
        hint.Visible = _spectator.State.CanDrive && WorkspaceInput?.CapturesWorld != true;
        _coordinator.ObserveWorldHint(hint: hint.Text, visible: hint.IsVisibleInTree());
    }

    private void PollKeys()
    {
        _gateway.RequireThread();
        foreach (Key physical in new[] { Key.A, Key.D, Key.Left, Key.Right, Key.Escape,
            Key.Enter, Key.Space, Key.KpEnter, Key.Shift, Key.E, Key.I, Key.Key1, Key.Key2, Key.Key3, Key.Key4 })
        {
            if (!Input.IsPhysicalKeyPressed(keycode: physical))
            {
                _input.Set(key: (int)physical, pressed: false);
            }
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

    private static int Port()
    {
#if DEBUG
        return FoundationAutomation.Port(fallback: 47778);
#else
        return 47778;
#endif
    }

    private void ReturnToMenu()
    {
        _gateway.RequireThread();
        _camp.Release();
        _inventory.Release();
        _hud.Hide();
        _campAudio.Reset();
        _campCues.Hide();
        _campCues.Reset();
        _spectator.Reset();
        _worldInput.DetachWorld();
        _appearance?.Dispose();
        _appearance = null;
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
        _inventory.LoseFocus();
        _worldInput.LoseFocus();
    }

    private void Observe()
    {
        _gateway.RequireThread();
        string? nonce = System.Environment.GetEnvironmentVariable(variable: "PHASE2_NONCE");
        string? output = System.Environment.GetEnvironmentVariable(variable: "PHASE2_OUTPUT");
        if (nonce is null || output is null || _capture is not null)
        {
            return;
        }

        string request = Path.Combine(path1: output, path2: "observe.request");
        if (!File.Exists(path: request))
        {
            return;
        }

        string[] parts;
        try
        {
            parts = File.ReadAllText(path: request).Trim().Split(separator: '@');
        }
        catch (IOException)
        {
            return;
        }
        string checkpoint = parts[0];
        if (parts.Length == 2 && _coordinator?.LocalActor is FoundationActorState observed
                && observed.ElapsedMilliseconds < long.Parse(s: parts[1], provider: CultureInfo.InvariantCulture))
        {
            return;
        }
        File.Delete(path: request);
        if (!FoundationObservationScope.ValidCheckpoint(value: checkpoint, maximumLength: 48))
        {
            throw new InvalidOperationException(message: "OBSERVATION_CHECKPOINT");
        }

        _capture = checkpoint;
        RenderingServer.FramePostDraw += Capture;
    }

    private void Capture()
    {
        _gateway.RequireThread();
        RenderingServer.FramePostDraw -= Capture;
        string checkpoint = _capture ?? throw new InvalidOperationException(message: "OBSERVATION_CAPTURE");
        string output = System.Environment.GetEnvironmentVariable(variable: "PHASE2_OUTPUT")
                ?? throw new InvalidOperationException(message: "OBSERVATION_OUTPUT");
        using Image image = GetViewport().GetTexture().GetImage();
        Error result = image.SavePng(path: Path.Combine(path1: output, path2: checkpoint + ".png"));
        if (result != Error.Ok)
        {
            throw new InvalidOperationException(message: "OBSERVATION_IMAGE: " + result);
        }

        string observation = Path.Combine(path1: output, path2: checkpoint + ".json");
        File.WriteAllText(path: observation + ".tmp", contents:
                JsonSerializer.Serialize(value: new
                {
                    nonce = System.Environment.GetEnvironmentVariable(variable: "PHASE2_NONCE"),
                    checkpoint,
                    actors = GetTree().GetNodesInGroup(group: "foundation-actor").Count,
                    actor = _coordinator?.LocalActor,
                    inputEvents = _inputEvents,
                    direction = _input.Direction,
                    startFocused = GetNode<Button>(path: "Menu/Start").HasFocus(),
                    quitFocused = GetNode<Button>(path: "Menu/Quit").HasFocus(),
                    focusedControl = GetViewport().GuiGetFocusOwner()?.Name.ToString(),
                    startX = GetNode<Button>(path: "Menu/Start").GetGlobalRect().GetCenter().X,
                    startY = GetNode<Button>(path: "Menu/Start").GetGlobalRect().GetCenter().Y,
                    quitX = GetNode<Button>(path: "Menu/Quit").GetGlobalRect().GetCenter().X,
                    quitY = GetNode<Button>(path: "Menu/Quit").GetGlobalRect().GetCenter().Y,
                    errorVisible = GetNode<Control>(path: "Menu/Error").Visible,
                    menuVisible = GetNode<Control>(path: "Menu").Visible,
                    cameraX = _coordinator?.LocalActor is null ? 0 : 640 - GetNode<Node2D>(path: "World").Position.X,
                    focused = GetWindow().HasFocus(),
                    width = image.GetWidth(),
                    height = image.GetHeight(),
                }));
        File.Move(sourceFileName: observation + ".tmp", destFileName: observation);
        _capture = null;
    }
}

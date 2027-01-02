using System;
using Godot;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Foundation.Camp.Tabs;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Foundation.Ground;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Sound.Players;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Owns the panels, the world input and the appearance of the scene root and projects each frame.</summary>
internal sealed class RootScene : IDisposable
{
    public void Dispose()
    {
        _runMenu.Dispose();
        _campaign.Dispose();
        _camp.Dispose();
        _inventory.Dispose();
        _hud.Dispose();
        _campAudio.Dispose();
        Settings.Sound.EffectsChanged = null;
        _sound.Dispose();
        _campCues.Dispose();
        _spectator.Dispose();
        _worldInput.Dispose();
        _appearance?.Dispose();
        _appearance = null;
        Fight.Dispose();
    }

    internal RootScene(Control root, MainThreadGateway gateway, FoundationInput input, FoundationCampCopy copy,
            Func<FoundationCoordinator?> coordinator, Func<IInputWorkspace?> workspace,
            Func<RunMenuAction, bool> act, Func<RunMenuFacts> facts)
    {
        _gateway = gateway;
        Fight = new FightEffects(gateway: gateway);
        Settings = new RootSettings(gateway: gateway, controls: input.Controls, fight: Fight);
        _workspace = workspace;
        _names = new ControlNames(gateway: gateway, settings: input.Controls, copy: copy);
        _spectator = new FoundationSpectatorPanel(root: root, gateway: gateway, copy: copy, authority: coordinator);
        _worldInput = new FoundationWorldInput(root: root, gateway: gateway, input: input,
                coordinator: coordinator, workspace: workspace, view: () => (_spectator.State.CanDrive,
                _campaign?.Workspace.MapOpen == true, _spectator.Focused),
                strike: right => right ? _hud?.Current?.RightStrike : _hud?.Current?.LeftStrike,
                free: () => _hud?.Current?.Fight.HeldUntil);
        _inventory = new FoundationInventoryWorkspace(root: root, gateway: gateway, coordinator: coordinator,
                controls: input.Controls, names: _names, copy: copy);
        _camp = new FoundationCampWindow(root: root, gateway: gateway, coordinator: coordinator,
                inventory: _inventory, copy: copy, names: _names);
        _campAudio = CampAudioPlayer.Load(gateway: gateway);
        _sound = GameSound.Load(gateway: gateway);
        Settings.Sound.EffectsChanged = _sound.PlaySample;
        _campCues = new FoundationCampCues(root: root, gateway: gateway, copy: copy);
        _bag = new FoundationBagWorkspace(panels: _camp, halt: _worldInput.Halt,
                submit: open => _ = coordinator()?.SubmitBag(open: open));
        _campaign = new RootCampaign(root: root, gateway: gateway, copy: copy, sounds: _camp.Sounds,
                coordinator: coordinator, workspace: new CampaignWorkspace(panels: _bag, interrupt: _bag.Stop),
                names: _names, changed: TakeInput);
        _hud = new FoundationHud(root: root, gateway: gateway, copy: copy, names: _names, open: () =>
        {
            if (_campaign.Workspace.Handle(command: InputWorkspaceCommand.Inventory))
            {
                TakeInput();
            }
        });
        _runMenu = new FoundationRunMenu(root: root, gateway: gateway, input: input, settings: Settings, names: _names,
                panels: _campaign.Workspace, coordinator: coordinator, act: act, facts: facts);
    }

    internal bool CanDrive => _spectator.State.CanDrive;

    /// <summary>Gets whether the hint shows: in play, and while no surface needs its place.</summary>
    internal bool HintShows => CanDrive && !Workspace.CapturesWorld && !_campaign.HintGivesWay;

    internal string? ReachHint => _names.InText(text: _camp.ReachHint);

    /// <summary>Gets what the player of the chosen profile set.</summary>
    internal RootSettings Settings { get; }

    /// <summary>Gets what hits do to the picture. The settings switch parts of it off.</summary>
    internal FightEffects Fight { get; }

    internal IInputWorkspace Workspace => _runMenu;

    /// <summary>Gets or sets whether a file is written now, so the buttons of the defeat screen must wait.</summary>
    internal bool Held
    {
        get => _campaign.Workspace.Held;
        set => _campaign.Workspace.Held = value;
    }

    /// <summary>Gets the texts of the camp and the campaign.</summary>
    internal FoundationCampCopy Copy => _campaign.Copy;

    /// <summary>Gets the shown page of the run menu, or null while it is closed.</summary>
    internal RunMenuPage? MenuPage => _runMenu.Page;

    /// <summary>Gets the first lines of the world hint, which name the keys.</summary>
    internal string WorldHint => _names.WorldHint;

    /// <summary>Gets the open notices of the run.</summary>
    internal NoticeLedger Notices => _campaign.Notices.Ledger;

    /// <summary>Gives a new world its ground and lets the player act in it.</summary>
    internal void AttachWorld(Node2D world)
    {
        GroundView.Build(world: world, map: GroundLoader.Load(gateway: _gateway), gateway: _gateway);
        _worldInput.AttachWorld(world: world);
    }

    internal void GainFocus()
    {
        _worldInput.GainFocus();
    }

    internal bool HandleKey(InputEventKey key)
    {
        return _worldInput.HandleKey(key: key);
    }

    /// <summary>
    /// Keeps the sound page and the notices current and moves the music and every character sound on; it runs in every
    /// frame, in the start menu too, and after everything else that draws. The page of an exit save takes the place of
    /// the sentence about a new control.
    /// </summary>
    internal void Listen(Control root, double delta, long now)
    {
        _runMenu.Observe(now: now);
        bool exits = _runMenu.Page is RunMenuPage.Saving or RunMenuPage.ExitFailed;
        _spectator.State.NoticeHeld = exits;
        if (exits)
        {
            _spectator.Entry?.Hide();
        }

        _campaign.Notices.Observe(now: now, entry: _spectator.Entry);
        _sound.Advance(parent: root, delta: delta, taken: _campAudio.Playing);
    }

    internal void LoseFocus()
    {
        _runMenu.LoseFocus();
        _campaign.Notices.LoseFocus();
        _inventory.LoseFocus();
        _worldInput.LoseFocus();
    }

    internal void Move()
    {
        _worldInput.Move();
    }

    internal bool OpenMenu()
    {
        return _runMenu.TryOpen();
    }

    internal void OpenSettings()
    {
        _runMenu.OpenAlone(page: RunMenuPage.Settings);
    }

    internal void ProjectCues(Control root, Node2D world, FoundationCoordinator coordinator,
            FoundationSnapshot snapshot, FoundationRunReadback? readback,
            (string survivorId, long generation, long deathGeneration)? control, bool hosting, float viewportWidth,
            long now)
    {
        FoundationHud.Project(root: root, snapshot: snapshot, bindingId: coordinator.BindingId,
                limit: (coordinator.Rules ?? RunDocuments.Embedded).Session.ParticipantLimit, hosting: hosting,
                copy: Copy, gateway: _gateway, panel: _campaign.Workspace.MapOpen
                        || root.GetNodeOrNull<Control>(path: "SitePanel") is { Visible: true });
        string? local = _spectator.State.CanDrive ? control?.survivorId : null;
        _campCues.Observe(readback: readback, world: world, local: local, art: _appearance?.Art,
                viewportWidth: viewportWidth);
        _campAudio.ObserveWork(readback: readback, local: local, parent: root);
        _campAudio.Interface(keys: _camp.Sounds.Take(), parent: root);
        _hud.Observe(readback: readback, coordinator: coordinator,
                browsing: _bag.Opening || _workspace()?.CapturesWorld == true, now: now,
                visible: _spectator.State.CanDrive,
                capture: _names.InClosingText(text: _campaign.CaptureReason ?? _camp.CaptureReason));
        _campAudio.Observe(readback: readback, parent: root);
        if (_appearance?.Drawn is { } frame)
        {
            _sound.Blood = Fight.Blood;
            _sound.Hear(frame: frame, beats: _appearance.Beats.Take(), world: readback?.World, local: local,
                    camera: frame.Origin + WorldCamera.At(worldOffsetX: world.Position.X,
                            viewportWidth: viewportWidth) * 1_000 / FoundationSpectator.PixelsPerUnit);
        }
    }

    internal void ProjectWorld(Node2D world, FoundationCoordinator coordinator, FoundationSnapshot snapshot,
            FoundationRunReadback? readback, (string survivorId, long generation, long deathGeneration)? control,
            long now)
    {
        _spectator.Covered = _campaign.Workspace.Covers;
        _spectator.HintGone = _campaign.HintGivesWay;
        _spectator.Observe(world: world, readback: readback, coordinator: coordinator, now: now);
        CampaignViewFrame view = _campaign.Before(coordinator: coordinator, readback: readback, control: control,
                spectator: _spectator.State.Visible, now: now);
        _campaign.Judge(frame: view);
        bool connected = _campaign.Workspace.PanelsConnected(canDrive: _spectator.State.CanDrive,
                waitingForHost: coordinator.WaitingForHost);
        _inventory.Observe(readback: readback, owner: control?.survivorId, epoch: control?.generation ?? 0,
                connected: connected);
        _camp.Observe(readback: readback, epoch: control?.generation ?? 0, connected: connected, now: now);
        _inventory.UpdateTargetMarker(world: world);
        (double x, double y)? aim = _worldInput.Point(readback: readback, frame: _appearance?.Frame);
        if (_bag.Observe(control: (control?.generation ?? 0, connected), actor: _worldInput.Actor,
                elapsed: _appearance?.Frame?.Elapsed ?? 0, deeds: _worldInput.Deeds, now: now))
        {
            TakeInput();
        }

        FoundationView.ProjectCamera(world: world, snapshot: snapshot, bindingId: coordinator.BindingId,
                gateway: _gateway, camera: _spectator.State.Camera);
        if (readback is not null && (readback.World.HasValue || _appearance is not null))
        {
            if (_appearance is null)
            {
                _appearance = new FoundationAppearance(world: world, gateway: _gateway, fight: Fight);
                _sound.FallClip = _appearance.FallClip;
            }

            _appearance.Project(readback: readback, local: control?.survivorId, aim: aim);
        }

        if (_appearance?.Drawn is { } drawn)
        {
            Fight.Advance(world: world, elapsed: drawn.Elapsed, now: now);
        }

        _campaign.Observe(frame: view with
        {
            Equipment = _appearance?.Drawn,
            PanelOpen = _runMenu.Open || _bag.CapturesWorld,
        }, world: world);
        if (_runMenu.Open && _campaign.Workspace.Defeated)
        {
            _runMenu.Reset();
        }

        FoundationView.ProjectRoster(world: world, snapshot: snapshot, bindingId: coordinator.BindingId,
                copy: _spectator.State.Copy, gateway: _gateway, camera: _spectator.State.Camera,
                ownLiving: _spectator.State.CanDrive, cameraPlaced: true, drawn: _appearance?.Drawn);
        _spectator.Remember(world: world);
    }

    internal void Refresh(bool popup)
    {
        _worldInput.Refresh(popup: popup);
    }

    internal void Report(FoundationDiagnostics diagnostics, FoundationCoordinator? coordinator, long inputEvents,
            int direction, int nativeActors, bool polledRight, string feedback, long nowMilliseconds,
            FoundationServices? services)
    {
        diagnostics.Faults = () => services is null ? default : (
                FoundationServices.Explain(failure: services.Identity.FailureReason, copy: Copy),
                FoundationServices.Explain(failure: services.Discovery.FailureReason, copy: Copy));
        diagnostics.Campaign = _campaign.Describe(crowd: _appearance?.Crowd);
        diagnostics.Observe(coordinator: coordinator, inputEvents: inputEvents, direction: direction,
                nativeActors: nativeActors, polledRight: polledRight, feedback: feedback,
                nowMilliseconds: nowMilliseconds, services: services, appearance: _appearance?.Frame,
                attackAim: _worldInput.LastAttackAim, inventoryOpen: _inventory.CapturesWorld,
                inventorySlots: _inventory.VisibleSlotCount,
                nearby: (_inventory.ExternalKind, _inventory.ExternalPage),
                inventoryDetails: _inventory.FocusDetailsVisible, hud: _hud.Current, spectator: _spectator.State,
                itemPress: _inventory.LastPress, itemClick: _inventory.LastClick, clock: _hud.Clock,
                cues: _campAudio.Played, camp: _camp.Observation, worldCues: _campCues.Visible,
                cueShown: _campCues.Shown, campArt: _appearance?.CampArt, runMenu: _runMenu.Describe,
                sounds: _sound.Observe);
    }

    internal void Reset()
    {
        _runMenu.Reset();
        _bag.Reset();
        _campaign.Reset();
        _camp.Release();
        _inventory.Release();
        _hud.Hide();
        _campAudio.Reset();
        _sound.Reset();
        _campCues.Hide();
        _campCues.Reset();
        _spectator.Reset();
        _worldInput.DetachWorld();
        Fight.Reset();
        _sound.FallClip = _ => null;
        _appearance?.Dispose();
        _appearance = null;
    }

    /// <summary>
    /// Offers a raw event to the menu and the panels. A press on the Dismiss button of a notice goes to none of them,
    /// so the button gets it as a normal control.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        _worldInput.Notice(input: input);
        return !_campaign.Notices.Takes(input: input) && (_runMenu.Route(input: input) || !_runMenu.Open
                && (_campaign.Route(input: input) || _camp.Input(input: input)));
    }

    /// <summary>
    /// Takes what a campaign screen asked for in the last frames. Leaving a run that goes on asks first; the menu then
    /// leaves by itself.
    /// </summary>
    internal CampaignRequest TakeRequest()
    {
        CampaignRequest request = _campaign.Workspace.TakeRequest();
        if (!OutcomeChoice.AsksFirst(request: request, defeated: _campaign.Workspace.Defeated))
        {
            return request;
        }

        _runMenu.OpenAlone(page: RunMenuPage.Leave);
        return CampaignRequest.None;
    }

    private readonly MainThreadGateway _gateway;
    private readonly Func<IInputWorkspace?> _workspace;
    private readonly ControlNames _names;
    private readonly FoundationWorldInput _worldInput;
    private readonly FoundationInventoryWorkspace _inventory;
    private readonly FoundationCampWindow _camp;
    private readonly FoundationBagWorkspace _bag;
    private readonly RootCampaign _campaign;
    private readonly CampAudioPlayer _campAudio;
    private readonly GameSound _sound;
    private readonly FoundationCampCues _campCues;
    private readonly FoundationHud _hud;
    private readonly FoundationSpectatorPanel _spectator;
    private readonly FoundationRunMenu _runMenu;
    private FoundationAppearance? _appearance;

    /// <summary>
    /// Settles who owns the input after a window opened or closed: held keys end, and the survivor stops or can move
    /// again with a new press.
    /// </summary>
    private void TakeInput()
    {
        _worldInput.Refresh(popup: false);
        _worldInput.Move();
    }
}

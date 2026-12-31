using System;
using System.Linq;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>
/// Creates every campaign view, shows it the state of each frame, collects its report and frees it. The views come in
/// the order in which they lie over each other, from the sky to the defeat screen.
/// </summary>
internal sealed class RootCampaign : IDisposable
{
    public void Dispose()
    {
        _defeat.Dispose();
        _notices.Dispose();
        _targets.Dispose();
        _outcome.Dispose();
        _map.Dispose();
        _rally.Dispose();
        _strip.Dispose();
        _banner.Dispose();
        _splash.Dispose();
        _portal.Dispose();
        _backdrop.Dispose();
        _context.Art.Dispose();
    }

    /// <summary>Loads the pictures and creates the views over the given panels.</summary>
    internal RootCampaign(Control root, MainThreadGateway gateway, FoundationCampCopy copy, CampAudioRequests sounds,
            Func<FoundationCoordinator?> coordinator, CampaignWorkspace workspace, ControlNames names,
            Action changed)
    {
        gateway.RequireThread();
        Workspace = workspace;
        _context = new SurfaceContext(root: root, gateway: gateway, art: new CampaignArt(gateway: gateway), copy: copy,
                coordinator: coordinator, workspace: workspace, sounds: sounds, names: names);
        _backdrop = new BackdropView(context: _context);
        _portal = new PortalView(context: _context);
        _splash = new SplashView(context: _context);
        _banner = new RallyBanner(context: _context);
        _strip = new MapStrip(context: _context);
        _rally = new RallyPanel(context: _context);
        _map = new MapWindow(context: _context);
        _outcome = new OutcomeCard(context: _context);
        _targets = new TargetPanel(context: _context, rally: _rally);
        _notices = new NoticePanel(context: _context);
        _defeat = new DefeatScreen(context: _context);
        workspace.Changed = () =>
        {
            if (!workspace.MapOpen)
            {
                _map.Hide();
            }

            changed();
        };
    }

    internal CampaignWorkspace Workspace { get; }

    /// <summary>Gets the texts of the camp and the campaign.</summary>
    internal FoundationCampCopy Copy => _context.Copy;

    /// <summary>Gets whether the prompt of a rally or the victory card needs the place of the hint.</summary>
    internal bool HintGivesWay => _rally.Hint.Taken || _outcome.Hint.Taken;

    /// <summary>Gets the notices, which show in every frame and not only with a new state of the world.</summary>
    internal NoticePanel Notices => _notices;

    /// <summary>Gets why the inventory cannot open while the map is open, or null.</summary>
    internal string? CaptureReason => Workspace.CaptureId is { } id ? _context.Copy.Text(id: id) : null;

    /// <summary>
    /// Judges the state before the panels see it: a lost run closes them in the same frame, and the map closes when
    /// its player lost the control.
    /// </summary>
    internal void Judge(CampaignViewFrame frame)
    {
        Workspace.Observe(frame: frame);
    }

    /// <summary>Collects what is known before the camera and the characters move.</summary>
    internal CampaignViewFrame Before(FoundationCoordinator coordinator, FoundationRunReadback? readback,
            (string survivorId, long generation, long deathGeneration)? control, bool spectator,
            long now)
    {
        bool living = control is { generation: > 0 };
        return new CampaignViewFrame
        {
            World = Workspace.Known(world: CampaignWorld.Read(readback: readback,
                    binding: coordinator.BindingId)),
            Readback = readback,
            Survivor = living ? control?.survivorId : null,
            Generation = living ? control?.generation ?? 0 : 0,
            Slot = readback?.Roster.Participants.FirstOrDefault(predicate: participant => StringComparer.Ordinal
                    .Equals(x: participant.BindingId, y: coordinator.BindingId))?.Slot ?? 0,
            Hosting = coordinator.IsHost,
            Lan = coordinator.Link.Connection is not null,
            Spectator = spectator,
            Connected = coordinator is { WaitingForHost: false },
            Now = now,
        };
    }

    /// <summary>Draws every view after the camera and the characters moved.</summary>
    internal void Observe(CampaignViewFrame frame, Node2D world)
    {
        _context.Gateway.RequireThread();
        Vector2 size = world.GetViewportRect().Size;
        float width = size.X;
        CampaignViewFrame shown = frame with
        {
            Elapsed = frame.Equipment?.Elapsed ?? frame.World.Elapsed,
            Camera = frame.World.Origin + WorldCamera.At(worldOffsetX: world.Position.X, viewportWidth: width)
                    * 1_000 / FoundationSpectator.PixelsPerUnit,
            ViewportWidth = width,
            View = ((int)size.X, (int)size.Y),
            MapOpen = Workspace.MapOpen,
            Targets = TargetChoice.Find(readback: frame.Readback, epoch: frame.Generation, survivor: frame.Survivor),
        };
        _backdrop.Observe(frame: shown);
        _portal.Observe(frame: shown);
        _splash.Observe(frame: shown);
        _banner.Observe(frame: shown);
        _strip.Observe(frame: shown);
        _rally.Observe(frame: shown);
        _map.Observe(frame: shown);
        _outcome.Observe(frame: shown);
        _targets.Observe(frame: shown);
        _defeat.Observe(frame: shown);
    }

    /// <summary>Collects the reports of the views and the counts of the figures for the frame record.</summary>
    internal CampaignObservation Describe(CrowdReport? crowd)
    {
        return new CampaignObservation
        {
            Map = _map.Report,
            Rally = _rally.Report,
            Targets = _targets.Report,
            Outcome = _outcome.Report,
            Sky = _backdrop.Report,
            Portal = _portal.Report,
            Effect = _splash.Report,
            Crowd = crowd ?? new CrowdReport(),
        };
    }

    /// <summary>Offers a raw event to the campaign screens before the panels get it; the first that takes it ends it.
    /// </summary>
    internal bool Route(InputEvent input)
    {
        return _defeat.Route(input: input) || _targets.Route(input: input) || _map.Route(input: input)
                || _outcome.Route(input: input);
    }

    internal void Reset()
    {
        Workspace.Reset();
        _defeat.Reset();
        _notices.Reset();
        _targets.Reset();
        _outcome.Reset();
        _map.Reset();
        _rally.Reset();
        _strip.Reset();
        _banner.Reset();
        _splash.Reset();
        _portal.Reset();
        _backdrop.Reset();
    }

    private readonly SurfaceContext _context;
    private readonly BackdropView _backdrop;
    private readonly PortalView _portal;
    private readonly SplashView _splash;
    private readonly RallyBanner _banner;
    private readonly MapStrip _strip;
    private readonly RallyPanel _rally;
    private readonly MapWindow _map;
    private readonly OutcomeCard _outcome;
    private readonly TargetPanel _targets;
    private readonly NoticePanel _notices;
    private readonly DefeatScreen _defeat;
}

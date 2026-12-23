using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Creates every campaign view, shows it the state of each frame, collects its report and frees it.</summary>
internal sealed class RootCampaign : IDisposable
{
    public void Dispose()
    {
        _map.Dispose();
    }

    /// <summary>Creates the views behind the given panels.</summary>
    internal RootCampaign(Control root, MainThreadGateway gateway, FoundationCampCopy copy, CampAudioRequests sounds,
            Func<FoundationCoordinator?> coordinator, CampaignWorkspace workspace, Action changed)
    {
        gateway.RequireThread();
        Workspace = workspace;
        _gateway = gateway;
        _copy = copy;
        var context = new SurfaceContext(root: root, gateway: gateway, copy: copy, coordinator: coordinator,
                workspace: workspace, sounds: sounds);
        _map = new MapWindow(context: context);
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

    /// <summary>Gets why the inventory cannot open while the map is open, or null.</summary>
    internal string? CaptureReason => Workspace.CaptureId is { } id ? _copy.Text(id: id) : null;

    internal CampaignObservation Observation => new() { Map = _map.Report };

    /// <summary>
    /// Judges the state before the panels see it: a lost run closes them in the same frame, and the map closes when
    /// its player lost the control.
    /// </summary>
    internal void Judge(CampaignViewFrame frame)
    {
        Workspace.Observe(frame: frame);
    }

    /// <summary>Draws every view after the camera and the characters moved.</summary>
    internal void Observe(CampaignViewFrame frame, Node2D world)
    {
        _gateway.RequireThread();
        float width = world.GetViewportRect().Size.X;
        CampaignViewFrame shown = frame with
        {
            Elapsed = frame.Equipment?.Elapsed ?? frame.World.Elapsed,
            Camera = frame.World.Origin + WorldCamera.At(worldOffsetX: world.Position.X, viewportWidth: width)
                    * 1_000 / FoundationSpectator.PixelsPerUnit,
            ViewportWidth = width,
            MapOpen = Workspace.MapOpen,
        };
        _map.Observe(frame: shown);
    }

    /// <summary>Offers a raw event to the campaign screens before the panels get it.</summary>
    internal bool Route(InputEvent input)
    {
        return _map.Route(input: input);
    }

    internal void Reset()
    {
        Workspace.Reset();
        _map.Reset();
    }

    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampCopy _copy;
    private readonly MapWindow _map;
}

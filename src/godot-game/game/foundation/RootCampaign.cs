using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Campaign.Surfaces;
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

    internal void Observe(CampaignViewFrame frame)
    {
        CampaignViewFrame shown = frame with { MapOpen = Workspace.MapOpen };
        _map.Observe(frame: shown);
    }

    internal void Reset()
    {
        Workspace.Reset();
        _map.Reset();
    }

    private readonly FoundationCampCopy _copy;
    private readonly MapWindow _map;
}

using System;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Campaign.Surfaces;

/// <summary>Gives every campaign view the same tools in one argument.</summary>
internal sealed class SurfaceContext
{
    internal SurfaceContext(Control root, MainThreadGateway gateway, CampaignArt art, FoundationCampCopy copy,
            Func<FoundationCoordinator?> coordinator, CampaignWorkspace workspace, CampAudioRequests sounds,
            ControlNames names)
    {
        Root = root;
        Gateway = gateway;
        Art = art;
        Copy = copy;
        Coordinator = coordinator;
        Workspace = workspace;
        Sounds = sounds;
        Names = names;
    }

    internal Control Root { get; }
    internal MainThreadGateway Gateway { get; }
    internal CampaignArt Art { get; }
    internal FoundationCampCopy Copy { get; }
    internal Func<FoundationCoordinator?> Coordinator { get; }
    internal CampaignWorkspace Workspace { get; }

    /// <summary>Gets the interface sounds that wait for the next frame, shared with the camp window.</summary>
    internal CampAudioRequests Sounds { get; }

    /// <summary>Gets the names of the buttons in use, for a text that names one.</summary>
    internal ControlNames Names { get; }

    /// <summary>Gets the node of the running world, or null in the menu.</summary>
    internal Node2D? World()
    {
        Gateway.RequireThread();
        return Root.GetNodeOrNull<Node2D>(path: "World");
    }

    /// <summary>
    /// Moves a visible surface behind the last panel in the child order. Godot gives the mouse to the last child,
    /// whatever its z is, and a panel is created later than the surface. Above every surface come the in-run menu, the
    /// notices and the defeat screen, in this order.
    /// </summary>
    internal void KeepInFront(Control surface)
    {
        Gateway.RequireThread();
        int last = Root.GetChildCount() - 1;
        while (last > surface.GetIndex() && Rank(node: Root.GetChild(idx: last)) > Rank(node: surface))
        {
            last--;
        }

        if (last > surface.GetIndex())
        {
            Root.MoveChild(childNode: surface, toIndex: last);
        }
    }

    private int Rank(Node node)
    {
        Gateway.RequireThread();
        return (string)node.Name switch
        {
            "RunMenu" => 1,
            "Notices" => 2,
            "DefeatScreen" => 3,
            _ => 0,
        };
    }
}

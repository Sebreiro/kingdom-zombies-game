using Godot;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Setup;

/// <summary>Shows the world of a run in the scene root and takes it away again.</summary>
internal sealed class RunStage
{
    internal RunStage(RunTools tools)
    {
        _tools = tools;
    }

    /// <summary>
    /// Projects the world, the panels and the HUD. A guest that waits for its first world and its survivor keeps the
    /// loading screen, so the first picture of the world is complete. Before there is a world the rule files of the run
    /// begin to count,
    /// so nothing of it is drawn with the files of the game. The world cue overlay follows the appearance projection
    /// (UIC-11), then the committed work sounds and the camp window's interface requests play through the one camp
    /// player (A-15). Bars and markers need the local living survivor; interruption cues also show to spectators.
    /// </summary>
    internal void Show(FoundationCoordinator coordinator)
    {
        _tools.Gateway.RequireThread();
        if (coordinator.Snapshot is not FoundationSnapshot snapshot || !coordinator.Ready
                || coordinator.Stage is not JoinStage.None)
        {
            return;
        }

        FoundationRunReadback? readback = coordinator.ReadRunRender();
        Node2D? world = _tools.Root.GetNodeOrNull<Node2D>(path: "World");
        if (world is null)
        {
            if (readback?.World is null)
            {
                return;
            }

            if (coordinator.Rules is { } rules)
            {
                RootResources.Rules.Use(documents: rules);
            }

            world = Raise();
        }

        _tools.Runtime.DefeatDay = OutcomeState.DefeatDay(readback: readback, before: _tools.Runtime.DefeatDay);
        (string survivorId, long generation, long deathGeneration)? control = coordinator.LocalRunControl;
        _tools.Scene.ProjectWorld(world: world, coordinator: coordinator, snapshot: snapshot, readback: readback,
                control: control, now: _tools.Runtime.NowMilliseconds);
        _tools.Root.GetNode<Control>(path: "Menu/Error").Visible = false;
        _tools.Root.GetNode<Control>(path: "Menu").Visible = false;
        _tools.Root.GetNode<Control>(path: "Browser").Visible = false;
        _tools.Scene.ProjectCues(root: _tools.Root, world: world, coordinator: coordinator, snapshot: snapshot,
                readback: readback, control: control, hosting: _tools.Runtime.Hosting,
                viewportWidth: _tools.Root.GetViewportRect().Size.X, now: _tools.Runtime.NowMilliseconds);
        Label hint = _tools.Root.GetNode<Label>(path: "Hint");
        hint.Text = HudCopy.World(place: coordinator.LocalWorld, copy: _tools.Scene.Copy,
                instructions: _tools.Scene.WorldHint, reach: _tools.Scene.ReachHint);
        hint.Visible = _tools.Scene.CanDrive && !_tools.Scene.Workspace.CapturesWorld;
        coordinator.ObserveWorldHint(hint: hint.Text, visible: hint.IsVisibleInTree());
    }

    /// <summary>
    /// Removes the world and hides everything that belongs to a run or to the join screen. After that the files of the
    /// game count again.
    /// </summary>
    internal void Clear()
    {
        _tools.Gateway.RequireThread();
        Node2D? world = _tools.Root.GetNodeOrNull<Node2D>(path: "World");
        if (world is not null)
        {
            _tools.Root.RemoveChild(node: world);
            world.QueueFree();
        }

        _tools.Root.GetNode<Control>(path: "Browser").Visible = false;
        _tools.Root.GetNode<Control>(path: "Hint").Visible = false;
        _tools.Root.GetNode<Control>(path: "Roster").Visible = false;
        RootResources.Rules.Drop();
    }

    private readonly RunTools _tools;

    /// <summary>Puts a new world behind the panels.</summary>
    private Node2D Raise()
    {
        using PackedScene fixture = GD.Load<PackedScene>(path: "res://foundation/FoundationWorld.tscn");
        Node2D world = fixture.Instantiate<Node2D>();
        world.Name = "World";
        _tools.Root.AddChild(node: world);
        _tools.Root.MoveChild(childNode: world, toIndex: 1);
        _tools.Scene.AttachWorld(world: world);
        return world;
    }
}

using System;
using Godot;
using KingdomZombies.Foundation.Camp.Cues;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// The work tool of one actor: the work-special pose sample of the camp art and the hammer or axe sprite at the hand.
/// </summary>
internal sealed class ActorArtTool : IDisposable
{
    public void Dispose()
    {
        Tool(key: null, angle: 0, facing: 1);
    }

    internal ActorArtTool(Node2D root, MainThreadGateway gateway, FoundationAppearanceAssets assets)
    {
        _root = root;
        _gateway = gateway;
        _assets = assets;
    }

    internal string? Work { get; set; }

    /// <summary>Gets the work-special sample at the age since the current action started, or null when idle.</summary>
    internal (string Pose, double Angle, string? Tool)? WorkSample(long elapsed, bool working)
    {
        if (!working || Work is not { } action)
        {
            _workAction = null;
            return null;
        }

        if (!StringComparer.Ordinal.Equals(x: action, y: _workAction))
        {
            _workAction = action;
            _workStart = elapsed;
        }

        return CampArt().WorkPose(action: action, seconds: Math.Max(val1: 0, val2: elapsed - _workStart) / 1000.0);
    }

    /// <summary>Shows the hammer or axe component at the hand (mirrors the hub's WorkTool), or removes it.</summary>
    internal void Tool(string? key, double angle, int facing)
    {
        _gateway.RequireThread();
        if (key is null)
        {
            _tool?.QueueFree();
            _tool = null;
            _toolKey = null;
            return;
        }

        if (_tool is null || !StringComparer.Ordinal.Equals(x: key, y: _toolKey))
        {
            _tool?.QueueFree();
            (int x, int y) pivot = CampArt().Pivot(component: key);
            _tool = new Sprite2D
            {
                Name = "WorkTool",
                Texture = _assets.Part(pack: CampArtCatalog.Work, key: key),
                Centered = false,
                Offset = new Vector2(x: -pivot.x, y: -pivot.y),
                ZIndex = 35,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            };
            _root.AddChild(node: _tool);
            _toolKey = key;
        }

        _tool.Position = new Vector2(x: facing == 1 ? HandX : 48 - HandX, y: HandY);
        _tool.Scale = new Vector2(x: facing, y: 1);
        _tool.Rotation = (float)(facing * angle);
    }

    private const int HandX = 34;
    private const int HandY = 26;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationAppearanceAssets _assets;
    private CampArtCatalog? _campArt;
    private string? _workAction;
    private long _workStart;
    private Sprite2D? _tool;
    private string? _toolKey;

    private CampArtCatalog CampArt()
    {
        return _campArt ??= _assets.CampArt();
    }
}
